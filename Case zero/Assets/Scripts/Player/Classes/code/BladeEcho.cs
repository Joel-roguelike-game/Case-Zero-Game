using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Eco de Blade
/// Replica ataques del jugador pero:
/// - NO dispara eventos
/// - +25% daño total
/// - NO genera loops
/// - Golpea en 360 grados (MeleeSlashEco)
/// - Dispara con su propio ritmo: fireRateBonus más rápido que el jugador
/// </summary>
public class BladeEcho : MonoBehaviour
{
    public float lifetime = 5f;
    public float echoDamageMultiplier = 1.25f;
    [Tooltip("Cuánto más rápido dispara que el jugador: 0.375 es un 37,5 % más.")]
    public float fireRateBonus = 0.375f;
    [Tooltip("Unidades que se suman al alcance cuerpo a cuerpo. Lo cambia una pista clave.")]
    public float extraReach;

    [Header("Explosión")]
    public float explosionRadius = 3f;
    [Tooltip("Parte del daño cuerpo a cuerpo y del daño a distancia que hace: 2 es un 200 % de cada uno.")]
    public float explosionDamage = 2f;
    [Tooltip("Segundos de rotura de estabilidad de las dos armas que quita de golpe. Con su cadencia base: atacar más rápido no la sube.")]
    public float explosionStability = 1f;

    [Header("Prefabs")]
    public GameObject meleeEchoPrefab;   // Prefab con MeleeSlashEco

    private PlayerStats owner;
    private float spawnTime;

    // Disparos que le quedan por hacer. Puede tener decimales: 8 del jugador son 11 suyos
    private float pendingShots;
    private float nextShotTime;
    private int lastShotFrame = -1;

    // Una por perdigón del último disparo del jugador
    private readonly List<Vector2> shotDirections = new();

    public float RemainingTime =>
        Mathf.Max(0f, lifetime - (Time.time - spawnTime));

    /// <summary>
    /// Inicializa el eco
    /// </summary>
    public void Init(PlayerStats stats)
    {
        owner = stats;
        spawnTime = Time.time;

        // Si luego quieres capa:
        // gameObject.layer = LayerMask.NameToLayer("Echo");
    }

    private void Update()
    {
        if (Time.time >= spawnTime + lifetime)
            Destroy(gameObject);
    }

    /*
     * En LateUpdate ya han avisado todos los perdigones del disparo de este frame.
     */
    private void LateUpdate()
    {
        if (!owner || pendingShots < 1f || Time.time < nextShotTime)
            return;

        pendingShots--;

        // Se cuenta desde cuándo le tocaba, no desde ahora: así no pierde ritmo entre frames
        float interval = owner.GetComponent<WeaponHandler>().GetRangedCooldown() / (1f + fireRateBonus);
        nextShotTime = Mathf.Max(nextShotTime, Time.time - Time.deltaTime) + interval;

        foreach (Vector2 direction in shotDirections)
            SpawnEchoRanged(direction);
    }

    /// <summary>
    /// Replica un ataque del jugador
    /// </summary>
    public void MimicAttack(AttackContext originalCtx)
    {
        if (!owner) return;

        if (originalCtx.type == AttackType.Melee)
            SpawnEchoMelee(originalCtx.direction);
        else
            AddShot(originalCtx.direction);
    }

    /*
     * Cada perdigón avisa por separado: los del mismo frame son un solo disparo.
     */
    private void AddShot(Vector2 direction)
    {
        if (Time.frameCount != lastShotFrame)
        {
            lastShotFrame = Time.frameCount;
            pendingShots += 1f + fireRateBonus;
            shotDirections.Clear();
        }

        shotDirections.Add(direction);
    }

    /// <summary>
    /// Spawnea un melee del eco
    /// </summary>
    private void SpawnEchoMelee(Vector2 direction)
    {
        if (!meleeEchoPrefab) return;

        GameObject obj = Instantiate(
            meleeEchoPrefab,
            transform.position,
            Quaternion.identity
        );

        obj.tag = "EchoMelee";

        MeleeSlashEco eco = obj.GetComponent<MeleeSlashEco>();
        if (!eco) return;

        // 🔥 CLAVE: pasamos el TRANSFORM DEL ECO
        eco.Init(
            owner,
            transform,
            direction,
            echoDamageMultiplier,
            extraReach
        );
    }

    /// <summary>
    /// Spawnea un proyectil eco reutilizando el prefab
    /// </summary>
    private void SpawnEchoRanged(Vector2 direction)
    {
        GameObject proj = Instantiate(
            owner.weaponRanged.weaponPrefab,
            transform.position,
            Quaternion.identity
        );

        Projectile p = proj.GetComponent<Projectile>();
        if (!p) return;

        p.owner = owner;
        p.direction = direction;
        p.isEchoProjectile = true;
        p.echoDamageMultiplier = echoDamageMultiplier;
    }

    public float GetExplosionStability(SOWeapon melee, SOWeapon ranged)
    {
        return (melee.StabilityPerSecond + ranged.StabilityPerSecond) * explosionStability;
    }

    // Devuelve si ha roto la estabilidad de algún enemigo
    public bool Explode()
    {
        bool broken = false;
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, explosionRadius);

        foreach (var col in hits)
        {
            EnemyCombat enemy = col.GetComponent<EnemyCombat>();
            if (!enemy || enemy.health.isDead) continue;

            EnemyStats enemyStats = enemy.GetComponent<EnemyStats>();
            bool wasBroken = enemyStats.stabilityBroken;

            // Con el daño de ambas armas
            PlayerAttack.Hit(
                owner,
                enemy,
                owner.weaponMelee.flatDamage + owner.weaponRanged.flatDamage,
                owner.weaponMelee.damagePercent + owner.weaponRanged.damagePercent,
                (owner.caCDmg.Current + owner.distDmg.Current) * explosionDamage,
                GetExplosionStability(owner.weaponMelee, owner.weaponRanged),
                echoDamageMultiplier
            );

            broken |= !wasBroken && enemyStats.stabilityBroken;
            BladePassive.OnEchoHit(owner, enemy);
        }

        Destroy(gameObject);
        return broken;
    }
}
