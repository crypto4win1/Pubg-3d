using System;
using System.Collections.Generic;
using UnityEngine;

namespace IronFront.Core
{
    /// <summary>
    /// Minimal decoupled event bus. Gameplay code publishes facts
    /// (damage, death, loot, zone phase) and UI subscribes — no hard references.
    /// </summary>
    public static class EventBus
    {
        static readonly Dictionary<string, Delegate> _handlers = new Dictionary<string, Delegate>();

        public static void Subscribe<T>(Action<T> handler)
        {
            string key = typeof(T).Name;
            if (_handlers.TryGetValue(key, out Delegate existing))
                _handlers[key] = Delegate.Combine(existing, handler);
            else
                _handlers[key] = handler;
        }

        public static void Unsubscribe<T>(Action<T> handler)
        {
            string key = typeof(T).Name;
            if (_handlers.TryGetValue(key, out Delegate existing))
            {
                Delegate result = Delegate.Remove(existing, handler);
                if (result == null) _handlers.Remove(key);
                else _handlers[key] = result;
            }
        }

        public static void Publish<T>(T evt)
        {
            string key = typeof(T).Name;
            if (_handlers.TryGetValue(key, out Delegate d))
            {
                try { ((Action<T>)d)?.Invoke(evt); }
                catch (Exception e) { Debug.LogError("[EventBus] handler error for " + key + ": " + e.Message); }
            }
        }

        public static void Clear() => _handlers.Clear();
    }

    // ---- Event payloads -------------------------------------------------
    public struct DamageEvent { public GameObject Victim; public GameObject Attacker; public float Amount; public bool IsHeadshot; public Vector3 HitPoint; }
    public struct DeathEvent { public GameObject Victim; public GameObject Killer; public string Cause; }
    public struct LootEvent { public string ItemId; public int Count; public bool PickedUp; }
    public struct ZonePhaseEvent { public int Phase; public float Radius; public Vector3 Center; }
    public struct MatchEndEvent { public bool PlayerWon; public int Placement; public int Kills; }
    public struct HealthChangedEvent { public float Current; public float Max; }
    public struct AmmoChangedEvent { public int Mag; public int Reserve; }
    public struct VehicleEvent { public bool Entered; public GameObject Vehicle; }
}
