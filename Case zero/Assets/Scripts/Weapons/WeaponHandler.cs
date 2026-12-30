using UnityEngine;
using UnityEngine.InputSystem;

/*
 * WeaponHandler
 *
 * Gestiona el uso de armas del jugador:
 * - Input
 * - Cadencia real
 * - Spawneo de ataques
 * - Lentitud al atacar
 * - Precisión: se pierde al disparar seguido y se recupera al parar
 * - Pasivas de las evoluciones: las crea y las destruye al cambiar de arma
 *
 * NO calcula daño.
 */
public class WeaponHandler : MonoBehaviour
{
    private PlayerStats stats;
    private Collider2D playerCollider;
    private Camera cam;
    private PlayerInputController inputController;

    private float nextAttackTime = 0f;
    public bool isAttacking;

    // Coste de un golpe: esto entre la cadencia del arma. Las lentas gastan más por golpe
    private const float MeleeStaminaPerSecond = 15f;

    // Margen tras la cadencia del arma antes de empezar a recuperar precisión
    private const float SpreadRecoveryDelay = 0.15f;

    [Tooltip("Parte de la velocidad al andar que quita atacar, cuerpo a cuerpo o a distancia.")]
    [Range(0f, 1f)] public float attackMoveSlow = 0.2f;
    [Tooltip("Segundos que dura desde cada ataque. Otro ataque los renueva.")]
    public float attackSlowTime = 0.5f;
    private float slowUntil;

    // 0 = precisión máxima, 1 = apertura máxima
    private float accuracyLoss;
    private float recoverAccuracyAt;

    private SOWeapon equippedMelee;
    private SOWeapon equippedRanged;
    private WeaponPassive meleePassive;
    private WeaponPassive rangedPassive;

    // null si el arma no es una evolución
    public WeaponPassive MeleePassive => meleePassive;
    public WeaponPassive RangedPassive => rangedPassive;

    public bool MeleeHeld => inputController.inputActions.Gameplay.MeleeAttack.ReadValue<float>() > 0.1f;
    private bool RangedHeld => inputController.inputActions.Gameplay.RangedAttack.ReadValue<float>() > 0.1f;
    public bool AttackHeld => MeleeHeld || RangedHeld;

    public Vector2 AimDirection => GetMouseDirection();

    private void Awake()
    {
        stats = GetComponent<PlayerStats>();
        playerCollider = GetComponent<Collider2D>();
        inputController = GetComponent<PlayerInputController>();
        cam = Camera.main;
    }

    private void Update()
    {
        isAttacking = false;
        RefreshPassives();
        RecoverAccuracy();

        if (MeleeHeld)
            TryMelee(AimDirection);
        else if (RangedHeld)
            TryShoot(AimDirection);
    }

    // Al morir se desactiva este script: las pasivas no deben seguir actuando
    private void OnDisable()
    {
        RemovePassive(ref equippedMelee, ref meleePassive);
        RemovePassive(ref equippedRanged, ref rangedPassive);
    }

    private bool CanAttack =>
        Time.time >= nextAttackTime &&
        !stats.Potions.IsDrinking &&
        (meleePassive == null || !meleePassive.BlocksAttacks) &&
        (rangedPassive == null || !rangedPassive.BlocksAttacks);

    public bool BlocksStaminaRegen => meleePassive != null && meleePassive.BlocksStaminaRegen;

    /*
     * Por cuánto se multiplica la velocidad al andar. No es un modificador de moveSpeed: el dash,
     * el panel de estadísticas y las pasivas que miran esa estadística no deben notarlo.
     */
    public float MoveMultiplier => Time.time < slowUntil ? 1f - attackMoveSlow : 1f;

    // =========================
    // PASIVAS DE LAS EVOLUCIONES
    // =========================

    /*
     * Si ha cambiado un arma, destruye la pasiva anterior y crea la nueva.
     */
    public void RefreshPassives()
    {
        if (stats.weaponMelee != equippedMelee)
        {
            RemovePassive(ref equippedMelee, ref meleePassive);
            equippedMelee = stats.weaponMelee;
            meleePassive = CreatePassive(equippedMelee);
        }

        if (stats.weaponRanged != equippedRanged)
        {
            RemovePassive(ref equippedRanged, ref rangedPassive);
            equippedRanged = stats.weaponRanged;
            rangedPassive = CreatePassive(equippedRanged);
            accuracyLoss = 0f;
        }
    }

    private WeaponPassive CreatePassive(SOWeapon weapon)
    {
        if (weapon == null || weapon.evolutionPassivePrefab == null)
            return null;

        WeaponPassive passive = Instantiate(weapon.evolutionPassivePrefab, transform).GetComponent<WeaponPassive>();
        passive.Init(stats, weapon, this);
        return passive;
    }

    private static void RemovePassive(ref SOWeapon weapon, ref WeaponPassive passive)
    {
        if (passive != null)
        {
            // Destroy espera al final del frame: así deja de actuar ya
            passive.gameObject.SetActive(false);
            Destroy(passive.gameObject);
        }

        weapon = null;
        passive = null;
    }

    // =========================
    // CADENCIA Y PUNTERÍA
    // =========================

    private float GetMeleeCooldown()
    {
        return 1f / (stats.weaponMelee.attackSpeed * stats.atkSpeedCaC.Current);
    }

    public float GetRangedCooldown()
    {
        float attackSpeed = rangedPassive != null ? rangedPassive.AttackSpeed : stats.weaponRanged.attackSpeed;
        return 1f / (attackSpeed * stats.atkSpeedDist.Current);
    }

    /*
     * Usa la cadencia del arma, sin los bonus del jugador: atacar más deprisa gasta más
     * stamina por segundo, no menos por golpe.
     */
    private float GetMeleeStaminaCost() => GetMeleeStaminaCost(stats.weaponMelee);

    public static float GetMeleeStaminaCost(SOWeapon weapon) => MeleeStaminaPerSecond / weapon.attackSpeed;

    // La Claymore la vuelve a empezar al soltar el golpe
    public void StartMeleeCooldown()
    {
        nextAttackTime = Time.time + GetMeleeCooldown();
    }

    private Vector2 GetMouseDirection()
    {
        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
        Vector2 mouseWorldPos = cam.ScreenToWorldPoint(mouseScreenPos);
        return (mouseWorldPos - (Vector2)transform.position).normalized;
    }

    private Vector2 GetDynamicFirePoint(Vector2 direction)
    {
        float radius = playerCollider.bounds.extents.magnitude;
        return (Vector2)playerCollider.bounds.center + direction * radius;
    }

    /*
     * Ataque cuerpo a cuerpo. Devuelve false si todavía no se puede atacar o falta stamina.
     */
    public bool TryMelee(Vector2 direction)
    {
        if (stats.weaponMelee == null || !CanAttack || !stats.ConsumeStamina(GetMeleeStaminaCost()))
            return false;

        isAttacking = true;
        StartMeleeCooldown();

        if (meleePassive == null || !meleePassive.StartAttack(direction))
            Strike(direction, CreateMeleeHit());

        return true;
    }

    // Los valores del arma, con los cambios de su pasiva
    public MeleeHit CreateMeleeHit()
    {
        MeleeHit hit = new MeleeHit(stats);

        if (meleePassive != null)
            meleePassive.PrepareHit(hit);

        return hit;
    }

    /*
     * Da el golpe, sin mirar cadencia ni stamina.
     */
    public MeleeSlash Strike(Vector2 direction, MeleeHit hit)
    {
        slowUntil = Time.time + attackSlowTime;
        AttackContext ctx = new AttackContext(direction, AttackType.Melee, stats, AttackSource.Player);
        CombatEvents.OnPlayerAttack?.Invoke(stats, ctx);

        GameObject slashObj = Instantiate(stats.weaponMelee.weaponPrefab, transform.position, Quaternion.identity);
        MeleeSlash slash = slashObj.GetComponent<MeleeSlash>();
        slash.Init(stats, hit, direction, OnMeleeHit);
        return slash;
    }

    private void OnMeleeHit(EnemyCombat enemy)
    {
        if (meleePassive != null)
            meleePassive.OnMeleeHit(enemy);
    }

    /*
     * Ataque a distancia. Devuelve false si todavía no se puede disparar o no hay munición.
     */
    public bool TryShoot(Vector2 baseDir)
    {
        if (stats.weaponRanged == null || stats.currentAmmo <= 0 || !CanAttack)
            return false;

        if (rangedPassive != null && !rangedPassive.CanShoot)
            return false;

        isAttacking = true;
        slowUntil = Time.time + attackSlowTime;
        Shoot(baseDir);

        // Después de disparar: el disparo puede subir la cadencia del Fusil automático
        nextAttackTime = Time.time + GetRangedCooldown();
        return true;
    }

    private void Shoot(Vector2 baseDir)
    {
        SOWeapon weapon = stats.weaponRanged;
        float spread = Mathf.Lerp(weapon.minSpread, weapon.maxSpread, accuracyLoss);
        float widestAngle = 0f;
        Shot shot = new Shot(weapon, spread, rangedPassive);

        if (rangedPassive != null)
            rangedPassive.PrepareShot(shot);

        CombatEvents.OnPlayerShot?.Invoke(stats, shot);

        for (int i = 0; i < weapon.pellets; i++)
        {
            Vector2 dir = ApplySpread(baseDir, shot.spread);
            widestAngle = Mathf.Max(widestAngle, Vector2.Angle(baseDir, dir));
            ShootProjectile(dir, shot);
        }

        CombatDebug.PlayerShot(weapon, shot.spread, widestAngle, GetRangedCooldown());
        LoseAccuracy(weapon);
        stats.currentAmmo--;
    }

    /*
     * Cada disparo abre un poco el siguiente. La recuperación espera a que el arma
     * pudiera haber disparado otra vez: así las lentas también pierden precisión.
     */
    private void LoseAccuracy(SOWeapon weapon)
    {
        accuracyLoss = Mathf.Min(1f, accuracyLoss + (1f / Mathf.Max(weapon.shotsToMaxSpread, 1)));
        recoverAccuracyAt = Time.time + GetRangedCooldown() + SpreadRecoveryDelay;
    }

    private void RecoverAccuracy()
    {
        SOWeapon weapon = stats.weaponRanged;

        if (weapon == null || Time.time < recoverAccuracyAt)
            return;

        accuracyLoss = Mathf.MoveTowards(accuracyLoss, 0f, Time.deltaTime / Mathf.Max(weapon.spreadRecoveryTime, 0.01f));
    }

    private Vector2 ApplySpread(Vector2 dir, float spread)
    {
        float angle = Random.Range(-spread * 0.5f, spread * 0.5f);
        return Quaternion.Euler(0, 0, angle) * dir;
    }

    private void ShootProjectile(Vector2 direction, Shot shot)
    {
        Vector2 firePoint = GetDynamicFirePoint(direction);

        // Pegado a un muro, la punta del arma quedaría al otro lado
        if (RoomMap.Current.Blocks(transform.position, firePoint))
            firePoint = transform.position;

        GameObject projObj = Instantiate(
            stats.weaponRanged.weaponPrefab,
            firePoint,
            Quaternion.identity
        );

        Projectile p = projObj.GetComponent<Projectile>();
        p.direction = direction;
        p.owner = stats;
        p.shot = shot;

        //Debug.Log("[WeaponHandler] Projectile spawned");
    }
}
