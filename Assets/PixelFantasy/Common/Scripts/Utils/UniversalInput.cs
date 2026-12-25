using UnityEngine;

namespace PixelFantasy.Common.Scripts.Utils
{
    /// <summary>
    /// This class is used to handle both Input Systems, Legacy and New.
    /// </summary>
    public static class UniversalInput
    {
        public static IInputProvider Provider;

        public static Vector3 mousePosition
        {
            get
            {
                if (Provider != null) return Provider.MousePosition;

                #if ENABLE_LEGACY_INPUT_MANAGER

                return Input.mousePosition;

                #else

                return Vector3.zero;

                #endif
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize()
        {
            Provider = null;
        }

        public static bool GetMouseButtonDown(int button)
        {
            if (Provider != null) return Provider.GetMouseButtonDown(button);

            #if ENABLE_LEGACY_INPUT_MANAGER

            return Input.GetMouseButtonDown(button);

            #else

            return false;

            #endif
        }

        public static bool GetMouseButton(int button)
        {
            if (Provider != null) return Provider.GetMouseButton(button);

            #if ENABLE_LEGACY_INPUT_MANAGER

            return Input.GetMouseButton(button);

            #else

            return false;

            #endif
        }

        public static bool GetKeyDown(KeyCode keyCode)
        {
            if (Provider != null) return Provider.GetKeyDown(keyCode);

            #if ENABLE_LEGACY_INPUT_MANAGER

            return Input.GetKeyDown(keyCode);

            #else

            return false;

            #endif
        }

        public static bool GetKey(KeyCode keyCode)
        {
            if (Provider != null) return Provider.GetKey(keyCode);

            #if ENABLE_LEGACY_INPUT_MANAGER

            return Input.GetKey(keyCode);

            #else

            return false;

            #endif
        }

        public static bool GetKeyUp(KeyCode keyCode)
        {
            if (Provider != null) return Provider.GetKeyUp(keyCode);

            #if ENABLE_LEGACY_INPUT_MANAGER

            return Input.GetKeyUp(keyCode);

            #else

            return false;

            #endif
        }

        public interface IInputProvider
        {
            Vector3 MousePosition { get; }

            bool GetMouseButtonDown(int button);
            bool GetMouseButton(int button);
            bool GetKeyDown(KeyCode keyCode);
            bool GetKey(KeyCode keyCode);
            bool GetKeyUp(KeyCode keyCode);
            void InitializeEventSystem(GameObject gameObject);
        }
    }
}