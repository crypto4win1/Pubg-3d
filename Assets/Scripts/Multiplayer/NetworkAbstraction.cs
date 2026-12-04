using UnityEngine;

namespace IronFront.Multiplayer
{
    /// <summary>
    /// Multiplayer-ready abstraction. Gameplay systems talk to this interface,
    /// never to a concrete transport. The shipped build uses
    /// <see cref="OfflineNetwork"/> (bots fill every slot).
    ///
    /// IMPORTANT: online multiplayer is NOT implemented in this build —
    /// there is no server and no tested connection. This file exists so a
    /// future Netcode/Photon/FishNet implementation can plug in without
    /// rewriting gameplay code.
    /// </summary>
    public interface INetworkTransport
    {
        bool IsOnline { get; }
        int LocalPlayerId { get; }
        void SendInput(int playerId, Vector2 move, Vector2 look, bool fire);
        void Disconnect();
    }

    public class OfflineNetwork : MonoBehaviour, INetworkTransport
    {
        public bool IsOnline => false;
        public int LocalPlayerId => 0;
        public void SendInput(int playerId, Vector2 move, Vector2 look, bool fire) { /* offline: input is local */ }
        public void Disconnect() { }
    }
}
