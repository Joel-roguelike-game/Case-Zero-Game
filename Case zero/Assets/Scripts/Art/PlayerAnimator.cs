using UnityEngine;

/*
 * PlayerAnimator
 *
 * Anima al jugador con el arte de su clase (SOPlayerClass.art). Una clase sin arte se ve como el
 * cuadrado de siempre. Lo crea PlayerStats.
 *
 * Las evoluciones tienen su propia imagen, distinta en cada clase (SOPlayerClass.weaponArts), con
 * lo que cambia según el arma: atacar, prepararla, apuntar andando y el parry. Lo demás es común.
 */
public class PlayerAnimator : CharacterAnimator
{
    // Filas de la imagen de la clase, después de las comunes
    private const int Dash = 5;
    private const int Parry = 6;
    private const int Shoot = 7;
    private const int ShootWalk = 8;

    // Filas de la imagen de una evolución. Un arma puede no tener alguna
    private const int WeaponAttack = 0;
    private const int WeaponSpecial = 1;
    private const int WeaponPrepare = 2;
    private const int WeaponParry = 3;
    private const int WeaponPrepareWalk = 4;
    private const int WeaponAimWalk = 5;

    // Lo que dura cada dibujo de un ataque
    private const float AttackFrameTime = 0.09f;

    // Sigue apuntando un momento: sin esto, se agarraría el sombrero entre disparo y disparo
    private const float AimTime = 0.4f;
    private const float HurtTime = 0.25f;
    private const float DeathTime = 0.9f;
    private const float FastSpeed = 12f;
    private const float PrepareSpeed = 2.5f;
    private const float MinWalkSpeed = 0.1f;

    private PlayerStats stats;
    private PlayerHealth health;
    private PlayerMovement movement;
    private WeaponHandler weapons;
    private Rigidbody2D rb;

    private Sprite defaultSprite;
    private SOPlayerClass shownClass;
    private bool isDying;

    // El último ataque ha sido un disparo, y hacia dónde
    private bool isShooting;
    private float aimUntil = -1f;
    private float aimSide;
    private bool isAimWalking;

    protected override void Awake()
    {
        base.Awake();
        stats = GetComponent<PlayerStats>();
        health = GetComponent<PlayerHealth>();
        movement = GetComponent<PlayerMovement>();
        weapons = GetComponent<WeaponHandler>();
        rb = GetComponent<Rigidbody2D>();
        defaultSprite = sr.sprite;
    }

    private void OnEnable()
    {
        CombatEvents.OnPlayerAttack += OnAttack;
        CombatEvents.OnPlayerDamaged += OnDamaged;
    }

    private void OnDisable()
    {
        CombatEvents.OnPlayerAttack -= OnAttack;
        CombatEvents.OnPlayerDamaged -= OnDamaged;
    }

    // La clase se cambia desde el menú y desde las pruebas: se mira aquí para no depender de ellos
    private void Update()
    {
        if (stats.pClass == shownClass)
            return;

        shownClass = stats.pClass;
        SetArt(shownClass.art);

        if (art == null)
        {
            sr.sprite = defaultSprite;
            sr.flipX = false;
        }
    }

    // La pantalla de muerte para el tiempo: con el normal no se le vería caer
    protected override float DeltaTime => isDying ? Time.unscaledDeltaTime : Time.deltaTime;

    // =========================
    // QUÉ SE VE
    // =========================

    /*
     * De más a menos importante: morir, defenderse, atacar o recibir daño, apuntar, preparar el arma
     * y andar o estar quieto.
     */
    protected override void Choose()
    {
        if (health.IsDead)
        {
            if (!isDying)
                PlayOnce(Death, DeathTime);

            isDying = true;
            return;
        }

        isDying = false;

        // IsLunging es el avance de un ataque, no un dash
        if (movement.isDashing && !movement.IsLunging)
        {
            Face(rb.linearVelocity.x);
            Loop(Dash, FastSpeed);
            aimUntil = -1f;
            return;
        }

        if (movement.isParrying)
        {
            SOCharacterArt melee = GetWeaponArt(stats.weaponMelee);

            if (HasRow(melee, WeaponParry))
                Loop(WeaponParry, FastSpeed, melee);
            else
                Loop(Parry, FastSpeed);

            aimUntil = -1f;
            return;
        }

        bool isWalking = rb.linearVelocity.magnitude > MinWalkSpeed;

        // Al pararse deja de apuntar: si no, seguiría moviendo las piernas en el sitio
        if (isAimWalking && !isWalking)
            aimUntil = -1f;

        bool isAiming = isShooting && Time.time < aimUntil;
        isAimWalking = isAiming && isWalking;

        if (isAimWalking)
            LoopAimWalk();
        else if (!IsPlayingOnce && !isAiming && !TryPrepare(isWalking))
            LoopNormal(isWalking);
    }

    // Quieto, el disparo se queda en su último dibujo mientras apunta. Andando, mueve las piernas
    private void LoopAimWalk()
    {
        SOCharacterArt ranged = GetWeaponArt(stats.weaponRanged);
        Face(aimSide);

        if (HasRow(ranged, WeaponAimWalk))
            Loop(WeaponAimWalk, WalkSpeed, ranged);
        else
            Loop(ShootWalk, WalkSpeed);
    }

    // Cargar la Claymore o recargar la Magnum. La melee va antes: se carga porque el jugador quiere
    private bool TryPrepare(bool isWalking)
    {
        return TryPrepare(stats.weaponMelee, weapons.MeleePassive, isWalking, true) ||
               TryPrepare(stats.weaponRanged, weapons.RangedPassive, isWalking, false);
    }

    private bool TryPrepare(SOWeapon weapon, WeaponPassive passive, bool isWalking, bool facesAim)
    {
        if (passive == null || !passive.IsPreparing)
            return false;

        SOCharacterArt weaponArt = GetWeaponArt(weapon);
        int row = isWalking ? WeaponPrepareWalk : WeaponPrepare;

        if (!HasRow(weaponArt, row))
            return false;

        FaceNormal(isWalking && !facesAim);
        Loop(row, isWalking ? WalkSpeed : PrepareSpeed, weaponArt);
        return true;
    }

    private void LoopNormal(bool isWalking)
    {
        FaceNormal(isWalking);
        LoopIdleOrWalk(isWalking);
    }

    private void FaceNormal(bool toMovement)
    {
        // Con el juego en pausa no sigue al ratón
        if (toMovement)
            Face(rb.linearVelocity.x);
        else if (Time.timeScale > 0f)
            Face(weapons.AimDirection.x);
    }

    // =========================
    // ATAQUES Y DAÑO
    // =========================

    private void OnAttack(PlayerStats attacker, AttackContext ctx)
    {
        if (attacker != stats || ctx.source != AttackSource.Player || art == null)
            return;

        isShooting = ctx.type == AttackType.Ranged;
        aimSide = ctx.direction.x;
        Face(aimSide);

        if (isShooting)
        {
            aimUntil = Time.time + AimTime;
            PlayAttack(stats.weaponRanged, false, Shoot, weapons.GetRangedCooldown());
        }
        else
        {
            bool isSpecial = weapons.MeleePassive != null && weapons.MeleePassive.IsSpecialAttack;
            PlayAttack(stats.weaponMelee, isSpecial, Attack, float.PositiveInfinity);
        }
    }

    // Un arma sin imagen propia usa la fila de la clase. Nunca dura más que la espera entre disparos
    private void PlayAttack(SOWeapon weapon, bool isSpecial, int classRow, float maxTime)
    {
        SOCharacterArt weaponArt = GetWeaponArt(weapon);
        int row = isSpecial && HasRow(weaponArt, WeaponSpecial) ? WeaponSpecial : WeaponAttack;

        if (!HasRow(weaponArt, row))
        {
            weaponArt = art;
            row = classRow;
        }

        PlayOnce(row, Mathf.Min(weaponArt.frameCounts[row] * AttackFrameTime, maxTime), weaponArt);
    }

    private void OnDamaged(PlayerStats damaged, float damage)
    {
        if (damaged != stats || art == null)
            return;

        isShooting = false;
        PlayOnce(Hurt, HurtTime);
    }

    // La imagen de esta clase con esa arma. null si no tiene, como todas las armas base
    private SOCharacterArt GetWeaponArt(SOWeapon weapon)
    {
        foreach (WeaponArt option in shownClass.weaponArts)
            if (option.weapon == weapon)
                return option.art;

        return null;
    }

    private static bool HasRow(SOCharacterArt weaponArt, int row)
    {
        return weaponArt != null && row < weaponArt.frameCounts.Length && weaponArt.frameCounts[row] > 0;
    }
}
