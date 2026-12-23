using UnityEngine;
using UnityEngine.InputSystem;

/*
 * WeaponHandler
 *
 * Gestiona el uso de armas del jugador:
 * - Input
 * - Cadencia real
 * - Spawneo de ataques
 * - Precisión: se pierde al disparar seguido y se recupera al parar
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

    private const int ShotgunPellets = 5;

    // Margen tras la cadencia del arma antes de empezar a recuperar precisión
    private const float SpreadRecoveryDelay = 0.15f;

    // 0 = precisión máxima, 1 = apertura máxima
    private float accuracyLoss;
    private float recoverAccuracyAt;
    private SOWeapon lastRangedWeapon;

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
        RecoverAccuracy();

        if (Time.time < nextAttackTime)
            return;

        bool meleeHeld =
            inputController.inputActions.Gameplay.MeleeAttack.ReadValue<float>() > 0.1f;

        bool rangedHeld =
            inputController.inputActions.Gameplay.RangedAttack.ReadValue<float>() > 0.1f;

        if (meleeHeld && stats.weaponMelee != null)
        {
            if (!stats.ConsumeStamina(10f))
                return;

            UseMelee();
            nextAttackTime = Time.time + GetMeleeCooldown();
            isAttacking = true;
            return;
        }

        if (rangedHeld && stats.weaponRanged != null)
        {
            UseRanged();
            nextAttackTime = Time.time + GetRangedCooldown();
            isAttacking = true;
        }
    }

    private float GetMeleeCooldown()
    {
        return 1f / (stats.weaponMelee.attackSpeed * stats.atkSpeedCaC.Current);
    }

    private float GetRangedCooldown()
    {
        return 1f / (stats.weaponRanged.attackSpeed * stats.atkSpeedDist.Current);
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
     * Ataque cuerpo a cuerpo
     */
    private void UseMelee()
    {
        Vector2 dir = GetMouseDirection();
        AttackContext ctx = new AttackContext(
            dir,
            AttackType.Melee,
            stats,
            AttackSource.Player
        );
        CombatEvents.OnPlayerAttack?.Invoke(stats, ctx);
        
        float radius =
            playerCollider.bounds.extents.magnitude * stats.caCRange.Current;

        Vector2 pos =
            (Vector2)playerCollider.bounds.center + dir * radius;

        GameObject slashObj = Instantiate(
            stats.weaponMelee.weaponPrefab,
            pos,
            Quaternion.identity
        );

        MeleeSlash slash = slashObj.GetComponent<MeleeSlash>();
        slash.owner = stats;
        slash.direction = dir;

        Collider2D slashCol = slashObj.GetComponent<Collider2D>();
        if (slashCol != null)
            Physics2D.IgnoreCollision(playerCollider, slashCol);

        //Debug.Log("[WeaponHandler] Melee attack spawned");
    }

    /*
     * Ataque a distancia
     */
    private void UseRanged()
    {
        if (stats.currentAmmo <= 0)
            return;

        Vector2 baseDir = GetMouseDirection();

        SOWeapon weapon = stats.weaponRanged;
        float spread = Mathf.Lerp(weapon.minSpread, weapon.maxSpread, accuracyLoss);
        int pellets = weapon.weaponName == "Escopeta" ? ShotgunPellets : 1;
        float widestAngle = 0f;
        SharedDamage damage = new();

        for (int i = 0; i < pellets; i++)
        {
            Vector2 dir = ApplySpread(baseDir, spread);
            widestAngle = Mathf.Max(widestAngle, Vector2.Angle(baseDir, dir));
            ShootProjectile(dir, damage);
        }

        CombatDebug.PlayerShot(weapon, spread, widestAngle, GetRangedCooldown());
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

        if (weapon != lastRangedWeapon)
        {
            lastRangedWeapon = weapon;
            accuracyLoss = 0f;
        }

        if (weapon == null || Time.time < recoverAccuracyAt)
            return;

        accuracyLoss = Mathf.MoveTowards(accuracyLoss, 0f, Time.deltaTime / Mathf.Max(weapon.spreadRecoveryTime, 0.01f));
    }

    private Vector2 ApplySpread(Vector2 dir, float spread)
    {
        float angle = Random.Range(-spread * 0.5f, spread * 0.5f);
        return Quaternion.Euler(0, 0, angle) * dir;
    }

    private void ShootProjectile(Vector2 direction, SharedDamage damage)
    {
        Vector2 firePoint = GetDynamicFirePoint(direction);

        GameObject projObj = Instantiate(
            stats.weaponRanged.weaponPrefab,
            firePoint,
            Quaternion.identity
        );

        Projectile p = projObj.GetComponent<Projectile>();
        p.direction = direction;
        p.owner = stats;
        p.sharedDamage = damage;

        //Debug.Log("[WeaponHandler] Projectile spawned");
    }
}
