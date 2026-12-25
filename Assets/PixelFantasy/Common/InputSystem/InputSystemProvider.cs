using PixelFantasy.Common.Scripts.Utils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;

namespace PixelFantasy.Common.InputSystem
{
    public class InputSystemProvider : UniversalInput.IInputProvider
    {
        public Vector3 MousePosition => Mouse.current == null ? Vector3.zero : (Vector3)Mouse.current.position.ReadValue();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            UniversalInput.Provider = new InputSystemProvider();
        }

        public bool GetMouseButtonDown(int button)
        {
            return GetMouseControl(button) is { wasPressedThisFrame: true };
        }

        public bool GetMouseButton(int button)
        {
            return GetMouseControl(button) is { isPressed: true };
        }

        public bool GetKeyDown(KeyCode keyCode)
        {
            var keyboard = Keyboard.current;
            var key = ConvertKeyCodeToInputKey(keyCode);

            return keyboard != null && key != Key.None && keyboard[key].wasPressedThisFrame;
        }

        public bool GetKey(KeyCode keyCode)
        {
            var keyboard = Keyboard.current;
            var key = ConvertKeyCodeToInputKey(keyCode);

            return keyboard != null && key != Key.None && keyboard[key].isPressed;
        }

        public bool GetKeyUp(KeyCode keyCode)
        {
            var keyboard = Keyboard.current;
            var key = ConvertKeyCodeToInputKey(keyCode);

            return keyboard != null && key != Key.None && keyboard[key].wasReleasedThisFrame;
        }

        public void InitializeEventSystem(GameObject gameObject)
        {
            var legacyModule = gameObject.GetComponent<StandaloneInputModule>();

            if (legacyModule) legacyModule.enabled = false;
            if (!gameObject.GetComponent<InputSystemUIInputModule>())
            {
                gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private static ButtonControl GetMouseControl(int button)
        {
            var mouse = Mouse.current;

            if (mouse == null) return null;

            return button switch
            {
                0 => mouse.leftButton,
                1 => mouse.rightButton,
                2 => mouse.middleButton,
                _ => null
            };
        }

        private static Key ConvertKeyCodeToInputKey(KeyCode keyCode)
        {
            if (keyCode is >= KeyCode.A and <= KeyCode.Z)
            {
                if (System.Enum.TryParse(keyCode.ToString(), out Key resultKey)) return resultKey;
            }

            return keyCode switch
            {
                KeyCode.Alpha0 => Key.Digit0,
                KeyCode.Alpha1 => Key.Digit1,
                KeyCode.Alpha2 => Key.Digit2,
                KeyCode.Alpha3 => Key.Digit3,
                KeyCode.Alpha4 => Key.Digit4,
                KeyCode.Alpha5 => Key.Digit5,
                KeyCode.Alpha6 => Key.Digit6,
                KeyCode.Alpha7 => Key.Digit7,
                KeyCode.Alpha8 => Key.Digit8,
                KeyCode.Alpha9 => Key.Digit9,
                KeyCode.LeftArrow => Key.LeftArrow,
                KeyCode.RightArrow => Key.RightArrow,
                KeyCode.UpArrow => Key.UpArrow,
                KeyCode.DownArrow => Key.DownArrow,
                KeyCode.Space => Key.Space,
                KeyCode.Escape => Key.Escape,
                KeyCode.Return => Key.Enter,
                KeyCode.LeftShift => Key.LeftShift,
                KeyCode.RightShift => Key.RightShift,
                KeyCode.LeftControl => Key.LeftCtrl,
                KeyCode.RightControl => Key.RightCtrl,
                KeyCode.LeftAlt => Key.LeftAlt,
                KeyCode.RightAlt => Key.RightAlt,
                _ => Key.None
            };
        }
    }
}