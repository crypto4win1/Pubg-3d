using UnityEngine;
using IronFront.Combat;

namespace IronFront.Audio
{
    /// <summary>Central audio: pooled AudioSources + synthesized clips.</summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        AudioSource _shotSource;
        AudioSource _explosionSource;
        AudioSource _uiSource;
        AudioClip _shotClip;
        AudioClip _explosionClip;
        AudioClip _doorOpenClip;
        AudioClip _doorCloseClip;
        AudioClip _clickClip;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            _shotSource = gameObject.AddComponent<AudioSource>();
            _explosionSource = gameObject.AddComponent<AudioSource>();
            _uiSource = gameObject.AddComponent<AudioSource>();

            _shotClip = AudioSynth.Gunshot();
            _explosionClip = AudioSynth.Explosion();
            _doorOpenClip = AudioSynth.DoorCreak(true);
            _doorCloseClip = AudioSynth.DoorCreak(false);
            _clickClip = AudioSynth.UiClick();

            ApplyVolumes();
        }

        void ApplyVolumes()
        {
            var data = SaveSystem.SaveSystem.Data;
            AudioListener.volume = data.masterVolume;
            _shotSource.volume = data.sfxVolume;
            _explosionSource.volume = data.sfxVolume;
            _uiSource.volume = data.sfxVolume;
        }

        public void PlayShot(WeaponData weapon)
        {
            if (weapon != null && weapon.fireSound != null) _shotSource.PlayOneShot(weapon.fireSound);
            else _shotSource.PlayOneShot(_shotClip);
        }

        public void PlayExplosion(Vector3 position)
        {
            _explosionSource.transform.position = position;
            _explosionSource.PlayOneShot(_explosionClip);
        }

        public void PlayDoor(bool opening) => _uiSource.PlayOneShot(opening ? _doorOpenClip : _doorCloseClip);
        public void PlayClick() => _uiSource.PlayOneShot(_clickClip);
    }
}
