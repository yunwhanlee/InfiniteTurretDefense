using UnityEngine;

namespace PixelFantasy.Common.Scripts.Utils
{
    public class UniversalEventSystem : MonoBehaviour
    {
        public void Awake()
        {
            if (UniversalInput.Provider != null)
            {
                UniversalInput.Provider.InitializeEventSystem(gameObject);
                return;
            }

            #if ENABLE_LEGACY_INPUT_MANAGER

            if (!gameObject.GetComponent<UnityEngine.EventSystems.StandaloneInputModule>())
            {
                gameObject.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            #endif
        }
    }
}
