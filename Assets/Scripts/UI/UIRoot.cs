using UnityEngine;

namespace IronFront.UI
{
    /// <summary>
    /// Single runtime UI root for the match: creates one overlay canvas and
    /// mounts HUD, touch controls, inventory, map, pause and results into it.
    /// Keeps sorting, scaling and the EventSystem in one place.
    /// </summary>
    public class UIRoot : MonoBehaviour
    {
        public static UIRoot Instance { get; private set; }

        public Canvas Canvas { get; private set; }
        public Canvas MenuCanvas { get; private set; }

        [Tooltip("Menu-only UI (main menu scene).")]
        public bool menuMode;

        void Awake()
        {
            Instance = this;
            UIFactory.EnsureEventSystem();

            if (menuMode)
            {
                MenuCanvas = UIFactory.CreateCanvas("MenuCanvas", 5);
                gameObject.AddComponent<MainMenuUI>();
            }
            else
            {
                Canvas = UIFactory.CreateCanvas("HUD_Canvas", 10);
                gameObject.AddComponent<HUD>();
                gameObject.AddComponent<TouchControls>();
                gameObject.AddComponent<InventoryUI>();
                gameObject.AddComponent<MapUI>();
                gameObject.AddComponent<PauseUI>();
                gameObject.AddComponent<ResultsUI>();
            }
        }
    }
}
