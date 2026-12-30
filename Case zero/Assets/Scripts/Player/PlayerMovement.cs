using UnityEngine;
using System.Collections;

/*
 * PlayerMovement
 * 
 * Controla el movimiento del jugador:
 * - Movimiento básico
 * - Dash
 * - Parry, que comparte cooldown con el dash
 * - Alas rotas, de la Obsesión: durante un tiempo, el dash cuesta más y llega menos lejos
 * - Dash libre: uno sin cooldown durante la cámara lenta de un parry con éxito. Termina con los dos
 * - Restricción a los límites de la sala
 * - Integración con el sistema de input y estadísticas
 */
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    private Rigidbody2D rb;
    private PlayerInputController input;
    private Collider2D playerCollider;
    private PlayerStats stats;

    [Header("Room Bounds")]
    public BoxCollider2D roomCollider; // Asignar en Inspector

    // Lo que dura la postura del parry, en segundos
    public const float ParryDuration = 0.15f;

    [Header("Dash Settings")]
    public float dashMultiplier = 3f;
    public float dashDuration = 0.15f;
    [Tooltip("Segundos sin dash ni parry después de un dash.")]
    public float dashCooldown = 1f;
    [Tooltip("Segundos en los que se ignoran los ataques desde que empieza el dash.")]
    public float dashInvulnerability = 0.5f;
    public float dashStaminaCost = 20f;
    [Header("Parry Settings")]
    [Tooltip("Segundos sin dash ni parry después de un parry.")]
    [SerializeField] public float parryCooldown = 1f;
    [SerializeField] public float parryStaminaCost = 30f;
    [Tooltip("Segundos en los que se bloquean ataques desde que se pulsa.")]
    public float parryInvulnerability = 0.3f;
    

    // Una sola para los dos: usar el dash también bloquea el parry, y al revés
    private bool defenseReady = true;

    // La espera del último parry. Empieza siendo parryCooldown y un éxito puede acortarla
    private float currentParryCooldown;
    public bool isDashing = false;

    // Lo da un parry con éxito, y se pierde al terminar su cámara lenta
    private bool freeDash;
    private bool HasFreeDash => freeDash && SlowMotionController.Instance.IsActive;

    private float wingsBrokenUntil;
    public bool HasBrokenWings => Time.time < wingsBrokenUntil;

    // Dash de la Katana
    public bool IsLunging { get; private set; }
    private Vector2 dashDirection;

    private WeaponHandler weaponHandler;

    public bool isParrying;

    // Lo que anda ahora mismo: atacar lo frena, y al dash no
    public float WalkSpeed => stats.moveSpeed.Current * weaponHandler.MoveMultiplier;

    /*
     * Obtiene todas las referencias necesarias.
     */
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        input = GetComponent<PlayerInputController>();
        playerCollider = GetComponent<Collider2D>();
        stats = GetComponent<PlayerStats>(); 
        weaponHandler = GetComponent<WeaponHandler>();
    }

    /*
     * Controla la regeneración de stamina del jugador.
     */
    private void Update()
    {
        bool canRegenStamina =
            !weaponHandler.isAttacking &&
            !weaponHandler.BlocksStaminaRegen &&
            !isDashing &&
            !isParrying;

        stats.RegenerateStamina(canRegenStamina);
    }
    /*
     * Inicializa los callbacks de input.
     */
    private void Start()
    {
        input.inputActions.Gameplay.Dodge.performed += ctx => TryDash(input.MoveInput);
        input.inputActions.Gameplay.Parry.performed += ctx => TryParry();
    }

    /*
     * Controla el movimiento físico del jugador.
     */
    private void FixedUpdate()
    {
        if (!isDashing)
        {
            MovePlayer();
        }
        ClampToRoomBounds();
    }

    /*
     * Mueve al jugador usando velocidad del Rigidbody.
     */
    private void MovePlayer()
    {
        rb.linearVelocity = input.MoveInput * WalkSpeed;
    }

    /*
     * Evita que el jugador salga de los límites de la sala, que cambian de una a otra.
     */
    private void ClampToRoomBounds()
    {
        if (roomCollider == null) return;

        Vector2 minBounds = roomCollider.bounds.min;
        Vector2 maxBounds = roomCollider.bounds.max;
        float halfW = playerCollider.bounds.extents.x;
        float halfH = playerCollider.bounds.extents.y;

        float clampedX = Mathf.Clamp(rb.position.x, minBounds.x + halfW, maxBounds.x - halfW);
        float clampedY = Mathf.Clamp(rb.position.y, minBounds.y + halfH, maxBounds.y - halfH);

        rb.position = new Vector2(clampedX, clampedY);
    }

    /*
     * Inicia el dash si se cumplen las condiciones. Devuelve si ha empezado.
     * El libre ignora el cooldown, termina con el parry y su cámara lenta, y cuesta la misma energía.
     */
    public bool TryDash(Vector2 direction)
    {
        bool isFree = HasFreeDash;

        if (isDashing || direction == Vector2.zero || (!isFree && (!defenseReady || isParrying)))
            return false;
        //intenta consumir stamina
        if (!stats.ConsumeStamina(dashStaminaCost * (HasBrokenWings ? ObsessionInfo.WingsCost : 1f)))
            return false;

        if (isFree)
        {
            freeDash = false;

            // Sin esto saldría con la lentitud del parry
            EndParryStance();

            // El parry ya no bloquea nada más: por eso solo puede dar un dash
            GetComponent<PlayerHealth>().EndParryInvulnerability();
            SlowMotionController.Instance.Cancel();
        }

        //Debug.Log("DODGED!");
        CombatEvents.OnDash?.Invoke(stats);
        dashDirection = direction.normalized;
        StartCoroutine(DashRoutine(isFree));
        return true;
    }

    // Otro golpe lo renueva
    public void BreakWings(float seconds)
    {
        wingsBrokenUntil = Time.time + seconds;
    }

    // PlayerHealth la llama cuando un parry bloquea un ataque
    public void GrantFreeDash()
    {
        freeDash = true;
    }

    /*
     * Rutina completa del dash. El libre no toca defenseReady: la espera del parry sigue su curso.
     */
    private IEnumerator DashRoutine(bool isFree)
    {
        if (!isFree)
            defenseReady = false;

        isDashing = true;
        
        GetComponent<PlayerHealth>().StartDashInvulnerability(dashInvulnerability);

        // Dura lo mismo: recorre menos porque va más despacio
        float speed = dashMultiplier * (HasBrokenWings ? ObsessionInfo.WingsDistance : 1f);
        float elapsed = 0f;

        while (elapsed < dashDuration)
        {
            rb.linearVelocity = speed * stats.moveSpeed.Current * dashDirection;
            elapsed += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        isDashing = false;
        rb.linearVelocity = Vector2.zero;

        if (isFree)
            yield break;

        float effectiveCooldown = dashCooldown / stats.dodgeSpeed.Current;
        yield return new WaitForSeconds(effectiveCooldown);
        defenseReady = true;
    }

    /*
     * Desplazamiento corto de un ataque, propio o de un jefe que lo atrae. No gasta la esquiva ni lanza OnDash.
     */
    public void Lunge(Vector2 direction, float distance, float duration)
    {
        StartCoroutine(LungeRoutine(direction, distance, duration));
    }

    private IEnumerator LungeRoutine(Vector2 direction, float distance, float duration)
    {
        isDashing = true;
        IsLunging = true;

        int steps = Mathf.Max(1, Mathf.RoundToInt(duration / Time.fixedDeltaTime));
        float speed = distance / (steps * Time.fixedDeltaTime);

        for (int i = 0; i < steps; i++)
        {
            rb.linearVelocity = direction * speed;
            yield return new WaitForFixedUpdate();
        }

        rb.linearVelocity = Vector2.zero;
        isDashing = false;
        IsLunging = false;
    }

    /*
     * Inicia el parry si está disponible. Devuelve si ha empezado.
     */
    public bool TryParry()
    {
        if (!defenseReady || isDashing || isParrying || stats.Potions.IsDrinking)
            return false;

        if (!stats.ConsumeStamina(parryStaminaCost))
            return false;

        CombatEvents.OnParry?.Invoke(stats);
        StartCoroutine(ParryRoutine());
        return true;
    }

    /*
     * Rutina completa del parry.
     */
    private IEnumerator ParryRoutine()
    {
        Debug.Log("PARRY ACTIVADO");

        defenseReady = false;
        isParrying = true;
        currentParryCooldown = parryCooldown;

        // === SLOW DEL 80% (queda al 20%) ===
        stats.moveSpeed.SetPercent(this, -0.8f);
        GetComponent<PlayerHealth>().StartParryInvulnerability(parryInvulnerability);

        yield return new WaitForSeconds(ParryDuration);

        EndParryStance();

        float start = Time.time;

        // Se mira en cada frame: el éxito puede llegar con la espera ya empezada
        while (Time.time < start + currentParryCooldown)
            yield return null;

        defenseReady = true;
    }

    // Quita solo la lentitud del parry
    private void EndParryStance()
    {
        stats.moveSpeed.RemoveModifiers(this);
        isParrying = false;
    }

    // Acorta la espera del parry en marcha. Nunca la alarga
    public void ShortenParryCooldown(float seconds)
    {
        currentParryCooldown = Mathf.Min(currentParryCooldown, seconds);
    }

}
