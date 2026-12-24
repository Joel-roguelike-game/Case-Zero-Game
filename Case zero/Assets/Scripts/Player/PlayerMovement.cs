using UnityEngine;
using System.Collections;

/*
 * PlayerMovement
 * 
 * Controla el movimiento del jugador:
 * - Movimiento básico
 * - Dash
 * - Parry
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

    [Header("Dash Settings")]
    public float dashMultiplier = 3f;
    public float dashDuration = 0.15f;
    public float dashCooldown = 1f;
    [Header("Parry Settings")]
    [SerializeField] public float parryCooldown = 2.85f;
    [SerializeField] public float parryStaminaCost = 30f;
    [Tooltip("Segundos en los que se bloquean ataques desde que se pulsa.")]
    public float parryInvulnerability = 0.35f;
    

    private Vector2 minBounds;
    private Vector2 maxBounds;
    private bool canDash = true;
    public bool isDashing = false;

    // Dash de la Katana
    public bool IsLunging { get; private set; }
    private Vector2 dashDirection;

    private WeaponHandler weaponHandler;

    public bool isParrying;
    public bool canParry = true;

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
     * Inicializa límites de la sala y callbacks de input.
     */
    private void Start()
    {
        if (roomCollider != null)
        {
            minBounds = roomCollider.bounds.min;
            maxBounds = roomCollider.bounds.max;
        }

        input.inputActions.Gameplay.Dodge.performed += ctx => OnDodge();
        input.inputActions.Gameplay.Parry.performed += ctx => OnParry();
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
        rb.linearVelocity = input.MoveInput * stats.moveSpeed.Current;
    }

    /*
     * Evita que el jugador salga de los límites de la sala.
     */
    private void ClampToRoomBounds()
    {
        if (roomCollider == null) return;

        float halfW = playerCollider.bounds.extents.x;
        float halfH = playerCollider.bounds.extents.y;

        float clampedX = Mathf.Clamp(rb.position.x, minBounds.x + halfW, maxBounds.x - halfW);
        float clampedY = Mathf.Clamp(rb.position.y, minBounds.y + halfH, maxBounds.y - halfH);

        rb.position = new Vector2(clampedX, clampedY);
    }

    /*
     * Inicia el dash si se cumplen las condiciones.
     */
    private void OnDodge()
    {
        if (!canDash || isDashing || isParrying || input.MoveInput == Vector2.zero)
            return;
        //intenta consumir stamina
        if (!stats.ConsumeStamina(20f))
            return;

        //Debug.Log("DODGED!");
        CombatEvents.OnDash?.Invoke(stats);
        dashDirection = input.MoveInput.normalized;
        StartCoroutine(DashRoutine());
    }

    /*
     * Rutina completa del dash.
     */
    private IEnumerator DashRoutine()
    {
        canDash = false;
        isDashing = true;
        
        GetComponent<PlayerHealth>().StartDashInvulnerability(0.4f);

        float elapsed = 0f;

        while (elapsed < dashDuration)
        {
            rb.linearVelocity = dashMultiplier * stats.moveSpeed.Current * dashDirection;
            elapsed += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        isDashing = false;
        rb.linearVelocity = Vector2.zero;

        float effectiveCooldown = dashCooldown / stats.dodgeSpeed.Current;
        yield return new WaitForSeconds(effectiveCooldown);
        canDash = true;

    }

    /*
     * Desplazamiento corto de un ataque. No gasta la esquiva ni lanza OnDash.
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
     * Inicia el parry si está disponible.
     */
    private void OnParry()
    {
        if (!canParry || isDashing || isParrying)
            return;

        if (!stats.ConsumeStamina(parryStaminaCost))
            return;
        
        CombatEvents.OnParry?.Invoke(stats);
        StartCoroutine(ParryRoutine());
    }

    /*
     * Rutina completa del parry.
     */
    private IEnumerator ParryRoutine()
    {
        Debug.Log("PARRY ACTIVADO");

        canParry = false;
        isParrying = true;

        // === SLOW DEL 80% (queda al 20%) ===
        stats.moveSpeed.SetPercent(this, -0.8f);
        GetComponent<PlayerHealth>().StartParryInvulnerability(parryInvulnerability);

        yield return new WaitForSeconds(0.15f);

        // === QUITAMOS SOLO EL SLOW DEL PARRY ===
        stats.moveSpeed.RemoveModifiers(this);
        isParrying = false;

        yield return new WaitForSeconds(parryCooldown);
        canParry = true;
    }

}
