using UnityEngine;
using IronFront.SaveSystem;

namespace IronFront.Core
{
    /// <summary>
    /// Optional first scene (recommended for device builds): creates all
    /// persistent services in dependency order, loads the save, applies the
    /// saved graphics tier, then loads the main menu.
    /// </summary>
    public class Bootstrap : MonoBehaviour
    {
        [Tooltip("Load MainMenu automatically after services are up.")]
        public bool autoLoadMenu = true;

        void Awake()
        {
            Debug.Log("[Bootstrap] IRON FRONT 3D starting...");
            SaveSystem.SaveSystem.Load();

            Create<GameManager>("GameManager");
            Create<IronFrontInput>("Input");
            Create<Audio.AudioManager>("AudioManager");
            Create<QualityManager>("QualityManager");
            Create<PerformanceMonitor>("PerformanceMonitor");
            Create<Combat.ProjectilePool>("ProjectilePool");
            Create<Combat.GrenadePool>("GrenadePool");
            Create<Missions.ChapterManager>("ChapterManager");
            Create<Multiplayer.OfflineNetwork>("Network");

            // Apply saved graphics tier once quality manager exists.
            var qm = Object.FindFirstObjectByType<QualityManager>();
            if (qm != null) qm.Apply((QualityManager.Tier)SaveSystem.SaveSystem.Data.graphicsTier);
        }

        void Start()
        {
            if (!autoLoadMenu) return;
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Bootstrap")
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }

        T Create<T>(string name) where T : Component
        {
            if (Object.FindFirstObjectByType<T>() != null) return Object.FindFirstObjectByType<T>();
            GameObject go = new GameObject(name);
            go.AddComponent<T>();
            return go.GetComponent<T>();
        }
    }
}
