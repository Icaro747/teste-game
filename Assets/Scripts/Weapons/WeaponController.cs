using System.Collections;
using UnityEngine;

public class WeaponController : MonoBehaviour
{
    [SerializeField] private WeaponLoadoutSO loadout;
    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private LayerMask targetLayerMask = ~0;

    private WeaponStats _stats;
    private float _nextFireTime;
    private float _currentHeat;
    private int _currentAmmo;
    private bool _isReloading;
    private float _spoolingSpeed;
    private float _chargeAccum;
    private bool _chargeFired;
    private Coroutine _reloadCoroutine;
    private Coroutine _burstCoroutine;
    private Vector3? _aimPoint;

    private float _currentSpread;
    private float _recoilAccum;
    private bool  _isAiming;
    private bool  _isMoving;
    private Camera _cam;

    private void Start()
    {
        _cam = Camera.main;
        InitializeFromLoadout();
    }

    public void InitializeFromLoadout()
    {
        if (loadout == null)
        {
            Debug.LogError("[WeaponController] Nenhum loadout atribuído! Arraste um WeaponLoadoutSO para o campo 'Loadout' no Inspector.", this);
            return;
        }
        _stats = loadout.ComputeFinalStats();
        _currentAmmo = _stats.magazineSize;
        _currentHeat = 0f;
        _isReloading = false;
        _spoolingSpeed = 0.5f;   // rampa: 50% → 200% da cadência base
        _chargeAccum = 0f;
        _chargeFired = false;
        _currentSpread = 0f;
        _recoilAccum = 0f;

        foreach (var part in loadout.GetAllEquippedParts())
            part.ApplySpecialEffect(this);

        Debug.Log($"[WeaponController] Chassis={loadout.chassis} " +
                  $"| Dano={_stats.damage:F2} | Alcance={_stats.range:F0} " +
                  $"| Cad={_stats.fireRate:F2}/s | Mag={_stats.magazineSize} " +
                  $"| Calor={_stats.heatCapacity:F0}");
    }

    private void Update()
    {
        RecoverSpread();
        RecoverRecoil();
    }

    // ── API pública ───────────────────────────────────────────

    public void SetAimPoint(Vector3 worldPoint) => _aimPoint = worldPoint;
    public void ClearAimPoint() => _aimPoint = null;
    public void SetAiming(bool isAiming) => _isAiming = isAiming;
    public void SetMoving(bool isMoving) => _isMoving = isMoving;

    /// <param name="fireHeld">Botão de disparo mantido pressionado.</param>
    /// <param name="firePressed">Botão pressionado neste frame (edge).</param>
    public void TryFire(bool fireHeld, bool firePressed)
    {
        if (_isReloading) return;

        if (loadout.chassis == ChassisType.Beam)
        {
            if (fireHeld) FireBeam();
            else CoolBeam();
            return;
        }

        var mode = loadout.trigger != null
            ? loadout.trigger.mode
            : TriggerPartSO.TriggerMode.FullAuto;

        HandleProjectileFire(mode, fireHeld, firePressed);
    }

    // ── Lógica de disparo ────────────────────────────────────

    private void HandleProjectileFire(TriggerPartSO.TriggerMode mode, bool held, bool pressed)
    {
        switch (mode)
        {
            case TriggerPartSO.TriggerMode.FullAuto:
                if (held) TryFireProjectile();
                break;

            case TriggerPartSO.TriggerMode.SemiAuto:
                if (pressed) TryFireProjectile();
                break;

            case TriggerPartSO.TriggerMode.Burst2:
            case TriggerPartSO.TriggerMode.Burst3:
                if (pressed && _burstCoroutine == null)
                    _burstCoroutine = StartCoroutine(BurstFire(mode == TriggerPartSO.TriggerMode.Burst2 ? 2 : 3));
                break;

            case TriggerPartSO.TriggerMode.Spooling:
                if (held)
                {
                    _spoolingSpeed = Mathf.MoveTowards(_spoolingSpeed, 2f, Time.deltaTime * 2f);
                    if (Time.time >= _nextFireTime)
                    {
                        _nextFireTime = Time.time + 1f / (_stats.fireRate * _spoolingSpeed);
                        ConsumeAndFire();
                    }
                }
                else
                {
                    _spoolingSpeed = Mathf.MoveTowards(_spoolingSpeed, 0.5f, Time.deltaTime * 8f);
                }
                break;

            case TriggerPartSO.TriggerMode.Charged:
                HandleCharged(held, pressed);
                break;

            case TriggerPartSO.TriggerMode.Salvo:
                if (held)
                {
                    _chargeAccum += Time.deltaTime;
                }
                else if (_chargeAccum > 0f && !_chargeFired)
                {
                    _chargeFired = true;
                    int shots = Mathf.Max(1, _currentAmmo);
                    if (_burstCoroutine == null)
                        _burstCoroutine = StartCoroutine(BurstFire(shots, salvoSpread: true));
                    _chargeAccum = 0f;
                }
                if (!held) { _chargeFired = false; }
                break;
        }
    }

    private void HandleCharged(bool held, bool pressed)
    {
        float chargeTimePerBullet = (loadout.trigger != null && loadout.trigger.chargeTimePerBullet > 0f)
            ? loadout.trigger.chargeTimePerBullet
            : 0.2f;  // 0.2s por bala por padrão

        if (held)
        {
            _chargeAccum += Time.deltaTime;
            _chargeFired = false;
        }
        else if (_chargeAccum > 0f && !_chargeFired)
        {
            _chargeFired = true;

            // Quantas balas foram carregadas? Limitado pelo carregador atual
            int bulletsLoaded = Mathf.Clamp(
                Mathf.FloorToInt(_chargeAccum / chargeTimePerBullet),
                1, _currentAmmo);

            // Dispara N projéteis simultâneos
            for (int i = 0; i < bulletsLoaded; i++)
            {
                if (_currentAmmo <= 0) break;
                ConsumeAndFire();
            }
            _chargeAccum = 0f;
        }

        if (!held && _chargeAccum <= 0f) _chargeFired = false;
    }

    private void TryFireProjectile(float damageMultiplier = 1f)
    {
        if (Time.time < _nextFireTime) return;
        if (_currentAmmo <= 0) { TryReload(); return; }

        _nextFireTime = _stats.fireRate > 0f
            ? Time.time + 1f / _stats.fireRate
            : Time.time;
        ConsumeAndFire(damageMultiplier);
    }

    private IEnumerator BurstFire(int count, bool salvoSpread = false)
    {
        float intraBurstDelay = 0.08f;
        for (int i = 0; i < count; i++)
        {
            if (_currentAmmo <= 0) break;
            ConsumeAndFire(spreadOverride: salvoSpread ? i * 5f : 0f);
            yield return new WaitForSeconds(intraBurstDelay);
        }
        _burstCoroutine = null;
    }

    private void ConsumeAndFire(float damageMultiplier = 1f, float spreadOverride = 0f)
    {
        _currentAmmo--;
        AccumulateBloom();
        ApplyRecoil();
        SpawnProjectile(damageMultiplier, spreadOverride);
        Debug.Log($"Disparo! Ammo: {_currentAmmo}/{_stats.magazineSize}");

        if (_currentAmmo <= 0) TryReload();
    }

    private void SpawnProjectile(float damageMultiplier = 1f, float spreadDeg = 0f)
    {
        if (projectilePrefab == null || firePoint == null) return;

        bool isScatter = loadout.barrel != null && loadout.barrel.projectileCount > 1;
        int count = isScatter ? loadout.barrel.projectileCount : 1;

        float totalDamage   = _stats.damage * damageMultiplier;
        float damagePerProj = totalDamage / count;

        var efficientZone = loadout.barrel?.efficientZone ?? BarrelPartSO.RangeZone.Medium;

        for (int i = 0; i < count; i++)
        {
            Quaternion rot = GetFireRotation(spreadDeg);
            var go   = Instantiate(projectilePrefab, firePoint.position, rot);
            var proj = go.GetComponent<Projectile>();
            proj?.Initialize(
                _stats, loadout.payload, loadout.chassis,
                damageOverride:  damagePerProj,
                hull:            loadout.hull,
                detonator:       loadout.detonator,
                dispersion:      loadout.dispersion,
                efficientZone:   efficientZone,
                fireOrigin:      firePoint.position);
        }
    }

    // ── Spread / Bloom ────────────────────────────────────────

    private Quaternion GetFireRotation(float extraSpread = 0f)
    {
        Quaternion baseRot = firePoint.rotation;

        if (_aimPoint.HasValue)
        {
            Vector3 dir = (_aimPoint.Value - firePoint.position).normalized;
            if (dir.sqrMagnitude > 0.001f)
                baseRot = Quaternion.LookRotation(dir, Vector3.up);
        }

        float baseSpread  = _isAiming ? _stats.adsSpread : _stats.hipSpread;
        float movePenalty = _isMoving ? _stats.moveSpreadPenalty : 0f;
        float totalSpread = baseSpread + movePenalty + _currentSpread + extraSpread;

        if (totalSpread > 0f)
        {
            baseRot *= Quaternion.Euler(
                Random.Range(-totalSpread, totalSpread),
                Random.Range(-totalSpread, totalSpread),
                0f);
        }

        return baseRot;
    }

    private void AccumulateBloom()
    {
        float baseSpread = _isAiming ? _stats.adsSpread : _stats.hipSpread;
        float cap = (baseSpread + _stats.moveSpreadPenalty) * 2f;
        _currentSpread = Mathf.Min(_currentSpread + _stats.spreadPerShot, cap);
    }

    private void RecoverSpread()
    {
        if (_currentSpread > 0f)
            _currentSpread = Mathf.Max(0f, _currentSpread - _stats.spreadRecovery * Time.deltaTime);
    }

    // ── Recuo ─────────────────────────────────────────────────

    private void ApplyRecoil()
    {
        if (_cam == null) return;
        float kick = _stats.recoilStrength * (1f - _stats.recoilControl * 0.5f);
        _recoilAccum += kick;
        _cam.transform.Rotate(-kick, 0f, 0f);
    }

    private void RecoverRecoil()
    {
        if (_recoilAccum <= 0f || _cam == null) return;
        float step = Mathf.Min(_stats.recoilRecovery * Time.deltaTime, _recoilAccum);
        _recoilAccum -= step;
        _cam.transform.Rotate(step, 0f, 0f);
    }

    // ── Beam ─────────────────────────────────────────────────

    private void FireBeam()
    {
        if (_currentHeat >= _stats.heatCapacity) return;

        _currentHeat += Time.deltaTime * _stats.fireRate;

        if (firePoint == null) return;

        Vector3 aimDir = _aimPoint.HasValue
            ? (_aimPoint.Value - firePoint.position).normalized
            : firePoint.forward;

        if (Physics.Raycast(firePoint.position, aimDir, out RaycastHit hit, _stats.range, targetLayerMask, QueryTriggerInteraction.Ignore))
        {
            var dmgable = hit.collider.GetComponent<IDamageable>();
            dmgable?.TakeDamage(_stats.damage * Time.deltaTime, loadout.payload);
        }
    }

    private void CoolBeam()
    {
        float rate = (loadout.cooling != null && loadout.cooling.cooldownRateBonus > 0f)
            ? loadout.cooling.cooldownRateBonus
            : 10f;
        _currentHeat = Mathf.Max(0f, _currentHeat - rate * Time.deltaTime);
    }

    // ── Recarga ──────────────────────────────────────────────

    public void TryReload()
    {
        if (_isReloading || loadout.chassis == ChassisType.Beam) return;
        if (_currentAmmo >= _stats.magazineSize) return;

        if (_reloadCoroutine != null) StopCoroutine(_reloadCoroutine);
        _reloadCoroutine = StartCoroutine(ReloadCoroutine());
    }

    private IEnumerator ReloadCoroutine()
    {
        _isReloading = true;
        Debug.Log($"Recarregando… {_stats.reloadTime:F2}s");
        yield return new WaitForSeconds(_stats.reloadTime);
        _currentAmmo = _stats.magazineSize;
        _nextFireTime = 0f;
        _isReloading = false;
        _reloadCoroutine = null;
        Debug.Log("Recarga concluída.");
    }

    // ── Propriedades públicas ────────────────────────────────

    public WeaponStats Stats     => _stats;
    public WeaponLoadoutSO Loadout => loadout;
    public bool  IsReloading    => _isReloading;
    public float HeatRatio      => _stats.heatCapacity > 0f ? _currentHeat / _stats.heatCapacity : 0f;
    public float AmmoRatio      => _stats.magazineSize > 0 ? (float)_currentAmmo / _stats.magazineSize : 0f;
    public int   CurrentAmmo    => _currentAmmo;
    public float SpreadRatio    => _currentSpread;
}
