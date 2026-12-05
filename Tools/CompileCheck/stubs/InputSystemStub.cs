// Minimal API-compatible stand-in for Unity's Input System, used ONLY to
// type-check the game's C# outside Unity. Never shipped - it exists so the
// compiler can verify every call site in IronFrontInput.cs and elsewhere.
using System;
using UnityEngine;

namespace UnityEngine.InputSystem
{
    public enum InputActionType { Value = 0, Button = 1, PassThrough = 2 }

    public class InputAction
    {
        public string name;
        public InputActionType type;
        public string binding;

        public InputAction() { }
        public InputAction(string name = null, InputActionType type = default, string binding = null)
        {
            this.name = name; this.type = type; this.binding = binding;
        }

        public void Enable() { }
        public void Disable() { }
        public void Dispose() { }
        public bool WasPressedThisFrame() => false;
        public bool WasReleasedThisFrame() => false;
        public bool IsPressed() => false;
        public T ReadValue<T>() where T : struct => default;
        public void AddBinding(string path) { }
        public void RemoveAllBindings() { }
        public event Action<InputAction.CallbackContext> started;
        public event Action<InputAction.CallbackContext> performed;
        public event Action<InputAction.CallbackContext> canceled;

        public struct CallbackContext
        {
            public T ReadValue<T>() where T : struct => default;
            public bool performed => false;
        }

        public class Map
        {
            public global::UnityEngine.InputSystem.InputActionAsset asset;
            public void AddAction(InputAction a) { }
            public void Enable() { }
            public void Disable() { }
        }
    }

    public class InputActionAsset : ScriptableObject
    {
        public void Enable() { }
        public void Disable() { }
        public InputAction FindAction(string nameOrId, bool throwIfNotFound = false) => null;
    }
}

namespace UnityEngine.InputSystem.UI
{
    public class InputSystemUIInputModule : MonoBehaviour { }
}
