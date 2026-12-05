using System.Collections;
using UnityEngine;
using IronFront.Core;
using IronFront.Player;

namespace IronFront.Combat
{
    /// <summary>
    /// Firing, ammo, reload, recoil, spread, weapon switching and grenades.
    /// Attach to the player/bot root; the view-model is attached to the camera.
    /// </summary>
    public class WeaponSystem : MonoBehaviour
    {
        [Header("Loadout")]
        public WeaponData primaryWeapon;
        public WeaponData secondaryWeapon;
        public int grenadeCount = 0;

        public WeaponData CurrentWeapon { get; private set; }
        public int MagAmmo { get; private set; }
        public int ReserveAmmo { get; private set; }
        public bool IsReloading { get; private set; }
        public bool HasWeapon => CurrentWeapon != null;

        float _nextFireTime;
        float _recoilHeat;
        Transform _muzzle;
        GameObject _viewModel;
        ProjectilePool _projectiles;
        PlayerController _player;
        PlayerCamera _camera;

        void Awake()
        {
            _player = GetComponent<PlayerController>();
            _camera = GetComponent<PlayerCamera>();
            if (primaryWeapon == null) primaryWeapon = WeaponCatalog.Create(WeaponData.WeaponCategory.AssaultRifle);
            if (secondaryWeapon == null) secondaryWeapon = WeaponCatalog.Create(WeaponData.WeaponCategory.Pistol);
            SwitchWeapon(0);
        }

        void Start()
        {
            // Pools are created by Bootstrap; cache after they exist.
            _projectiles = ProjectilePool.Instance;
        }

        void Update()
        {
            if (!HasWeapon) return;
            _recoilHeat = Mathf.Max(0f, _recoilHeat - CurrentWeapon.recoilRecovery * Time.deltaTime);
            HandleFireInput();
            HandleWeaponSwitch();
        }

        void HandleFireInput()
        {
            var input = IronFrontInput.Instance;
            if (input == null) return;
            bool aiming = input.Aim.IsPressed() || (_player != null && _player.IsAiming);
            if (_player != null) _player.IsAiming = aiming;

            bool trigger = CurrentWeapon.automatic ? input.Fire.IsPressed() : input.Fire.WasPressedThisFrame();
            if (trigger && !IsReloading) TryFire(aiming);
            if (input.Reload.WasPressedThisFrame()) StartReload();
            if (input.Grenade.WasPressedThisFrame()) ThrowGrenade();
        }

        void HandleWeaponSwitch()
        {
            var input = IronFrontInput.Instance;
            if (input == null) return;
            if (input.Weapon1.WasPressedThisFrame()) SwitchWeapon(0);
            if (input.Weapon2.WasPressedThisFrame()) SwitchWeapon(1);
        }

        public void SwitchWeapon(int slot)
        {
            WeaponData next = slot == 0 ? primaryWeapon : secondaryWeapon;
            if (next == null) return;
            CurrentWeapon = next;
            MagAmmo = next.magSize;
            ReserveAmmo = next.magSize * 3;
            IsReloading = false;
            StopAllCoroutines();
            RefreshViewModel();
            EventBus.Publish(new AmmoChangedEvent { Mag = MagAmmo, Reserve = ReserveAmmo });
            Debug.Log("[WeaponSystem] Equipped " + next.displayName);
        }

        public void TryFire(bool aiming)
        {
            if (CurrentWeapon == null) return;
            if (Time.time < _nextFireTime || IsReloading) return;
            if (MagAmmo <= 0) { StartReload(); return; }

            _nextFireTime = Time.time + 1f / CurrentWeapon.fireRate;
            MagAmmo--;
            _recoilHeat = Mathf.Min(1f, _recoilHeat + CurrentWeapon.recoilKick);

            Vector3 origin = GetFireOrigin();
            Vector3 dir = GetFireDirection(aiming);
            Fire(origin, dir);

            if (_camera != null) _camera.AddRecoil(CurrentWeapon.recoilKick * 0.4f);
            Audio.AudioManager.Instance?.PlayShot(CurrentWeapon);
            EventBus.Publish(new AmmoChangedEvent { Mag = MagAmmo, Reserve = ReserveAmmo });
        }

        void Fire(Vector3 origin, Vector3 dir)
        {
            if (CurrentWeapon.hitscan)
            {
                if (Physics.Raycast(origin, dir, out RaycastHit hit, CurrentWeapon.range))
                    ApplyHit(hit, origin);
            }
            else if (_projectiles != null || ProjectilePool.Instance != null)
            {
                _projectiles = _projectiles != null ? _projectiles : ProjectilePool.Instance;
                _projectiles.Spawn(origin, dir, CurrentWeapon);
            }
            else if (Physics.Raycast(origin, dir, out RaycastHit hit, CurrentWeapon.range))
            {
                ApplyHit(hit, origin);
            }
            SpawnMuzzleFlash();
        }

        void ApplyHit(RaycastHit hit, Vector3 origin)
        {
            float dist = Vector3.Distance(origin, hit.point);
            float dmg = CurrentWeapon.DamageAt(dist);
            var health = hit.collider.GetComponentInParent<PlayerHealth>();
            if (health != null && health.gameObject != gameObject)
            {
                // Headshot detection: hit above 75% of the target height.
                float relY = (hit.point.y - health.transform.position.y) / 1.8f;
                var zone = relY > 0.75f ? PlayerHealth.HitZone.Head : PlayerHealth.HitZone.Body;
                health.TakeDamage(dmg, gameObject, zone, hit.point);
            }
            // Impact feedback (dust/sparks) is spawned by ImpactFX via a simple hook:
            ImpactFX.Spawn(hit.point, hit.normal);
        }

        Vector3 GetFireOrigin()
        {
            if (_muzzle != null) return _muzzle.position;
            return transform.position + Vector3.up * 1.5f + transform.forward * 0.5f;
        }

        Vector3 GetFireDirection(bool aiming)
        {
            Vector3 baseDir = transform.forward;
            if (_camera != null)
            {
                Vector3 camDir = _camera.transform.forward;
                if (camDir.sqrMagnitude > 0.1f) baseDir = camDir;
            }
            float moveFactor = _player != null ? Mathf.Clamp01(_player.CurrentSpeed / 6f) : 0f;
            float spread = CurrentWeapon.baseSpread + CurrentWeapon.moveSpread * moveFactor + _recoilHeat * 2f;
            if (aiming) spread *= 0.35f;
            return Quaternion.Euler(
                Random.Range(-spread, spread),
                Random.Range(-spread, spread), 0f) * baseDir;
        }

        /// <summary>Touch SWAP button: toggle between the two equipped weapons.</summary>
        public void NextWeapon()
        {
            int next = CurrentWeapon == primaryWeapon ? 1 : 0;
            SwitchWeapon(next);
        }

        public void StartReload()
        {
            if (CurrentWeapon == null || IsReloading) return;
            if (MagAmmo >= CurrentWeapon.magSize || ReserveAmmo <= 0) return;
            StartCoroutine(ReloadRoutine());
        }

        IEnumerator ReloadRoutine()
        {
            IsReloading = true;
            yield return new WaitForSeconds(CurrentWeapon.reloadTime);
            int need = CurrentWeapon.magSize - MagAmmo;
            int take = Mathf.Min(need, ReserveAmmo);
            MagAmmo += take;
            ReserveAmmo -= take;
            IsReloading = false;
            EventBus.Publish(new AmmoChangedEvent { Mag = MagAmmo, Reserve = ReserveAmmo });
        }

        public void AddAmmo(int amount)
        {
            ReserveAmmo += amount;
            EventBus.Publish(new AmmoChangedEvent { Mag = MagAmmo, Reserve = ReserveAmmo });
        }

        public void ThrowGrenade()
        {
            if (grenadeCount <= 0) return;
            grenadeCount--;
            Vector3 origin = transform.position + Vector3.up * 1.5f;
            Vector3 dir = transform.forward * 12f + Vector3.up * 4f;
            GrenadePool.Instance?.Spawn(origin, dir, gameObject);
            Debug.Log("[WeaponSystem] Grenade thrown. Left: " + grenadeCount);
        }

        public void AddGrenades(int count) => grenadeCount += count;

        void RefreshViewModel()
        {
            if (_viewModel != null) Destroy(_viewModel);
            if (CurrentWeapon.viewModelPrefab == null) return;

            // Bots carry weapons too — only the player gets a first-person
            // view model (and it must never attach to someone else's camera).
            if (GetComponent<PlayerController>() == null) return;

            Camera cam = null;
            var pc = GetComponentInChildren<Player.PlayerCamera>(true);
            if (pc != null) cam = pc.GetComponent<Camera>();
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            _viewModel = Instantiate(CurrentWeapon.viewModelPrefab, cam.transform);
            _viewModel.transform.localPosition = new Vector3(0.25f, -0.22f, 0.5f);
            _viewModel.transform.localRotation = Quaternion.identity;
            _muzzle = _viewModel.transform.Find("Muzzle");
        }

        void SpawnMuzzleFlash()
        {
            if (_muzzle != null) MuzzleFlash.Spawn(_muzzle, CurrentWeapon.muzzleFlashScale);
        }
    }
}
