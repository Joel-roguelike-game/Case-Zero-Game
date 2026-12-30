using UnityEngine;

/*
 * ClaymorePassive
 *
 * Mantener el botón carga el golpe, hasta 3 s, y ralentiza al jugador. Al soltar:
 * - Antes de 0,5 s, da el golpe normal en cono.
 * - Después, da una estocada con más daño y alcance cuanto más se haya cargado.
 *
 * Esquivar, hacer parry o beber una poción cancela la carga: no hay golpe, y la stamina no se devuelve.
 * Para volver a cargar hay que soltar el botón y pulsarlo otra vez.
 */
public class ClaymorePassive : WeaponPassive
{
    private static readonly Color ChargingColor = new Color(1f, 1f, 1f, 0.15f);
    private static readonly Color FullColor = new Color(1f, 0.8f, 0.2f, 0.3f);

    [Tooltip("Carga mínima para que el golpe sea una estocada.")]
    public float minCharge = 0.5f;
    public float maxCharge = 3f;
    [Range(0f, 1f)] public float moveSlow = 0.4f;
    [Tooltip("Daño con la carga completa. Sin carga, el del arma.")]
    public float maxDamagePercent = 850f;
    [Tooltip("Alcance con la carga completa: 2 es el doble.")]
    public float maxReachMultiplier = 2f;
    public float thrustWidth = 1.5f;

    public override string Details =>
        Texts.Get("weaponPassive.Claymore", minCharge, maxCharge, moveSlow * 100f, maxDamagePercent, maxReachMultiplier);

    private bool charging;
    private bool waitingRelease;
    private float chargeStart;
    private SpriteRenderer preview;

    public override bool BlocksAttacks => charging || waitingRelease;

    // Si se recuperara al cargar, 3 s devolverían toda la stamina que cuesta el golpe
    public override bool BlocksStaminaRegen => charging;

    public override bool IsPreparing => charging;
    public override bool IsSpecialAttack => isThrust;
    private bool isThrust;

    private float Charge => Mathf.Min(Time.time - chargeStart, maxCharge);

    // Los eventos solo se lanzan si la acción llega a hacerse
    protected override void OnEquip()
    {
        CombatEvents.OnDash += CancelCharge;
        CombatEvents.OnParry += CancelCharge;
        CombatEvents.OnPotion += CancelCharge;
    }

    public override bool StartAttack(Vector2 direction)
    {
        charging = true;
        chargeStart = Time.time;
        owner.moveSpeed.SetPercent(this, -moveSlow);
        return true;
    }

    private void Update()
    {
        // En pausa los controles están bloqueados, pero no se ha soltado el botón
        if (Time.timeScale == 0f)
            return;

        if (!handler.MeleeHeld)
            waitingRelease = false;

        if (!charging)
            return;

        if (handler.MeleeHeld)
            UpdatePreview();
        else
            Release();
    }

    private void CancelCharge(PlayerStats player)
    {
        if (!charging || player != owner)
            return;

        // Sin esto, con el botón aún pulsado empezaría otra carga en mitad de la esquiva
        waitingRelease = true;
        StopCharging();
    }

    private void Release()
    {
        MeleeHit hit = CreateHit();
        isThrust = hit.shape == MeleeShape.Thrust;
        StopCharging();
        handler.Strike(handler.AimDirection, hit);
        handler.StartMeleeCooldown();
    }

    private MeleeHit CreateHit()
    {
        MeleeHit hit = handler.CreateMeleeHit();

        if (Charge < minCharge)
            return hit;

        float progress = Charge / maxCharge;
        hit.shape = MeleeShape.Thrust;
        hit.width = thrustWidth;
        hit.damagePercent = Mathf.Lerp(hit.damagePercent, maxDamagePercent, progress);
        hit.reach *= Mathf.Lerp(1f, maxReachMultiplier, progress);
        return hit;
    }

    // Enseña hasta dónde llegaría la estocada. Pasa a dorado con la carga completa
    private void UpdatePreview()
    {
        if (Charge < minCharge)
            return;

        if (preview == null)
            preview = AttackVisuals.CreateBox(transform);

        MeleeHit hit = CreateHit();
        Vector2 direction = handler.AimDirection;
        Vector2 center = (Vector2)owner.transform.position + (direction * (hit.reach / 2f));
        float rotation = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        AttackVisuals.Place(preview, center, new Vector2(hit.reach, hit.width), rotation);
        preview.color = Charge >= maxCharge ? FullColor : ChargingColor;
    }

    private void StopCharging()
    {
        charging = false;
        owner.moveSpeed.RemoveModifiers(this);

        if (preview != null)
            Destroy(preview.gameObject);
    }

    // Al morir o cambiar de arma a mitad de la carga
    private void OnDisable()
    {
        CombatEvents.OnDash -= CancelCharge;
        CombatEvents.OnParry -= CancelCharge;
        CombatEvents.OnPotion -= CancelCharge;

        if (charging)
            StopCharging();
    }
}
