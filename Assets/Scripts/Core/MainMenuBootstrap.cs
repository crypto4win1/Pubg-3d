using UnityEngine;
using IronFront.UI;

namespace IronFront.Core
{
    /// <summary>
    /// Self-sufficient entry point for the MainMenu scene: menu camera,
    /// audio, menu canvas and the MainMenuUI. The persistent services
    /// (GameManager, save, input, audio, quality) are created here too, so
    /// the menu scene can be launched directly without Boot.
    /// </summary>
    public class MainMenuBootstrap : MonoBehaviour
    {
        void Awake()
        {
            Time.timeScale = 1f;
            var camGo = new GameObject("Menu Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.08f, 0.09f, 1f);
            camGo.AddComponent<AudioListener>();

            var ui = new GameObject("UI");
            var root = ui.AddComponent<UIRoot>();
            root.menuMode = true;
        }
    }
}
