using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Projectile : MonoBehaviour
{
    [SerializeField] private GameObject fragmentPrefab;

    private WeaponStats      _stats;
    private PayloadPartSO    _payload;
    private ChassisType      _chassis;
    private float            _damageMultiplier;
    private float            _damage;
    private Rigidbody        _rb;
    private bool             _exploded;

    private HullPartSO            _hull;
    private DetonatorPartSO       _detonator;
    private DispersionPartSO      _dispersion;
    private int                   _bounceCount;
    private BarrelPartSO.RangeZone _efficientZone;
    private Vector3               _fireOrigin;
    private float                 _explosionRadius;

    private const float DefaultSpeed = 30f;

    private void Awake() => _rb = GetComponent<Rigidbody>();

    public void Initialize(
        WeaponStats      stats,
        PayloadPartSO    payload,
        ChassisType      chassis,
        float            damageMultiplier  = 1f,
        float            speedOverride     = 0f,
        float            damageOverride    = -1f,
        HullPartSO       hull              = null,
        DetonatorPartSO  detonator         = null,
        DispersionPartSO dispersion        = null,
        BarrelPartSO.RangeZone efficientZone = BarrelPartSO.RangeZone.Medium,
        Vector3          fireOrigin        = default)
    {
        _stats            = stats;
        _payload          = payload;
        _chassis          = chassis;
        _damageMultiplier = damageMultiplier;
        _damage           = damageOverride >= 0f ? damageOverride : stats.damage * damageMultiplier;
        _hull             = hull;
        _detonator        = detonator;
        _dispersion       = dispersion;
        _efficientZone    = efficientZone;
        _fireOrigin       = fireOrigin;
        _explosionRadius  = 3f;

        float speed = speedOverride > 0f ? speedOverride : DefaultSpeed;
        _rb.linearVelocity = transform.forward * speed;

        SetupDetonator();
        Destroy(gameObject, 8f);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (_exploded) return;

        if (_chassis == ChassisType.Launcher)
        {
            HandleLauncherCollision(collision);
        }
        else
        {
            float dist = Vector3.Distance(transform.position, _fireOrigin);
            float finalDamage = ApplyRangeZoneFalloff(_damage, dist);
            ApplyPayload(collision.collider, finalDamage);
            DestroyProjectile();
        }
    }

    // ── Launcher ─────────────────────────────────────────────

    private void HandleLauncherCollision(Collision collision)
    {
        if (_hull == null || _hull.hullType == HullPartSO.HullType.Impact)
        {
            Explode(collision.GetContact(0).point);
            return;
        }

        switch (_hull.hullType)
        {
            case HullPartSO.HullType.Rubber:
                if (_bounceCount < 1)
                {
                    _bounceCount++;
                    BounceOnce(collision);
                }
                else
                    Explode(collision.GetContact(0).point);
                break;

            case HullPartSO.HullType.SuperRubber:
                if (_bounceCount < _hull.maxBounces)
                {
                    _bounceCount++;
                    BounceOnce(collision);
                }
                else
                    Explode(collision.GetContact(0).point);
                break;

            case HullPartSO.HullType.Burr:
                StickTo(collision);
                break;
        }
    }

    private void BounceOnce(Collision collision)
    {
        var contact = collision.GetContact(0);
        Vector3 reflected = Vector3.Reflect(_rb.linearVelocity.normalized, contact.normal);
        _rb.linearVelocity = reflected * _rb.linearVelocity.magnitude;
    }

    private void StickTo(Collision collision)
    {
        _rb.isKinematic = true;
        transform.SetParent(collision.transform);
        // Detonador de Proximidade assume o controle a partir daqui
    }

    // ── Detonadores ──────────────────────────────────────────

    private void SetupDetonator()
    {
        if (_detonator == null) return;

        switch (_detonator.detonatorType)
        {
            case DetonatorPartSO.DetonatorType.Timed:
                float fuse = _detonator.fuseTime > 0f ? _detonator.fuseTime : 5f;
                Invoke(nameof(ForceDetonate), fuse);
                break;

            case DetonatorPartSO.DetonatorType.Proximity:
                StartCoroutine(ProximityWatch());
                break;

            // Contact: tratado em OnCollisionEnter (comportamento padrão)
            // Manual:  aguarda chamada pública TriggerManualDetonate()
        }
    }

    public void TriggerManualDetonate()
    {
        if (!_exploded) ForceDetonate();
    }

    private void ForceDetonate() => Explode(transform.position);

    private IEnumerator ProximityWatch()
    {
        while (!_exploded)
        {
            var hits = Physics.OverlapSphere(transform.position, _detonator.proximityRadius);
            foreach (var h in hits)
            {
                if (h.CompareTag("Enemy"))
                {
                    ForceDetonate();
                    yield break;
                }
            }
            yield return new WaitForSeconds(0.1f);
        }
    }

    // ── Dispersão ─────────────────────────────────────────────

    private void Explode(Vector3 point)
    {
        _exploded = true;

        if (_dispersion == null || _dispersion.dispersionType == DispersionPartSO.DispersionType.Explosive)
        {
            ApplyAreaDamage(point, _explosionRadius);
            DestroyProjectile();
            return;
        }

        switch (_dispersion.dispersionType)
        {
            case DispersionPartSO.DispersionType.Cluster:
            case DispersionPartSO.DispersionType.QuadCluster:
            case DispersionPartSO.DispersionType.ExtraWideCluster:
                SpawnFragments(point, _dispersion.fragmentCount, _dispersion.fragmentRadius);
                DestroyProjectile();
                break;

            case DispersionPartSO.DispersionType.Flak:
                StartCoroutine(FlakArea(point, _dispersion.flakDuration));
                // DestroyProjectile chamado no final da coroutine
                break;
        }
    }

    private void ApplyAreaDamage(Vector3 point, float radius)
    {
        var cols = Physics.OverlapSphere(point, radius);
        foreach (var col in cols)
        {
            var dmgable = col.GetComponent<IDamageable>();
            if (dmgable == null) continue;
            float dist    = Vector3.Distance(col.transform.position, point);
            float falloff = 1f - Mathf.Clamp01(dist / radius);
            dmgable.TakeDamage(_damage * falloff, _payload);
        }
    }

    private void SpawnFragments(Vector3 origin, int count, float radius)
    {
        if (fragmentPrefab == null) return;
        for (int i = 0; i < count; i++)
        {
            Vector3 dir = Random.onUnitSphere;
            dir.y = Mathf.Abs(dir.y);  // fragmentos nunca vão para baixo do solo
            var go   = Instantiate(fragmentPrefab, origin, Quaternion.LookRotation(dir));
            var proj = go.GetComponent<Projectile>();
            proj?.Initialize(_stats, _payload, _chassis, damageMultiplier: 0.5f, fireOrigin: origin);
        }
    }

    private IEnumerator FlakArea(Vector3 center, float duration)
    {
        float elapsed  = 0f;
        float interval = 0.15f;
        while (elapsed < duration)
        {
            Vector3 pos = center + Random.insideUnitSphere * 4f;
            ApplyAreaDamage(pos, 1f);
            elapsed += interval;
            yield return new WaitForSeconds(interval);
        }
        DestroyProjectile();
    }

    // ── Faixas de alcance ────────────────────────────────────

    private float ApplyRangeZoneFalloff(float rawDamage, float hitDistance)
    {
        if (_chassis == ChassisType.Launcher) return rawDamage;

        float ratio = _stats.range > 0f ? Mathf.Clamp01(hitDistance / _stats.range) : 0f;

        BarrelPartSO.RangeZone currentZone =
            ratio < 0.33f ? BarrelPartSO.RangeZone.Short  :
            ratio < 0.67f ? BarrelPartSO.RangeZone.Medium :
                            BarrelPartSO.RangeZone.Long;

        if (currentZone == _efficientZone) return rawDamage;

        int zoneDiff = Mathf.Abs((int)currentZone - (int)_efficientZone);
        float modifier = zoneDiff == 1 ? 0.70f : 0.40f;
        return rawDamage * modifier;
    }

    // ── Payload ──────────────────────────────────────────────

    private void ApplyPayload(Collider target, float damage)
    {
        var dmgable = target.GetComponent<IDamageable>();
        if (dmgable == null) return;

        if (_payload == null || _payload.type == PayloadPartSO.PayloadType.Slug)
        {
            dmgable.TakeDamage(damage, _payload);
            return;
        }

        switch (_payload.type)
        {
            case PayloadPartSO.PayloadType.Tesla:
                dmgable.TakeDamage(damage * 0.85f, _payload);
                // TODO: chain para inimigos dentro de _payload.chainRadius
                break;

            case PayloadPartSO.PayloadType.Health:
                dmgable.TakeDamage(-_payload.healValue * _damageMultiplier, _payload);
                break;

            case PayloadPartSO.PayloadType.Pyro:
                dmgable.TakeDamage(damage * 0.25f, _payload);
                var mono = target.GetComponent<MonoBehaviour>();
                if (mono != null)
                    mono.StartCoroutine(ApplyBurn(dmgable, _payload.dotDamagePerSecond, 3f));
                break;

            case PayloadPartSO.PayloadType.TheJuice:
                // TODO: aplicar buff de dano/velocidade no alvo aliado
                break;
        }
    }

    private static IEnumerator ApplyBurn(IDamageable target, float dps, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float dt = Mathf.Min(Time.deltaTime, duration - elapsed);
            target.TakeDamage(dps * dt);
            elapsed += dt;
            yield return null;
        }
    }

    private void DestroyProjectile() => Destroy(gameObject);
}
