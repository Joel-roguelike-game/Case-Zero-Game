using System.Collections;
using UnityEngine;

/*
 * PlayerPotions
 *
 * Pociones curativas del jugador (Q):
 * - Beber tarda drinkTime. Mientras tanto va más lento y no puede atacar, hacer parry ni
 *   usar su habilidad. Recibir daño no lo interrumpe, pero puede morir.
 * - Al terminar cura healAmount poco a poco, durante healTime.
 * - Las recarga el doctor de las salas de descanso (Doctor), y se empieza la run con todas.
 *
 * La crea PlayerStats, que también la limpia al cambiar de clase y al morir.
 */
public class PlayerPotions : MonoBehaviour
{
    public int maxPotions = 3;
    public float healAmount = 100f;
    public float drinkTime = 1.5f;
    public float healTime = 3f;
    [Range(0f, 1f)] public float moveSlow = 0.66f;

    private static readonly Color BarColor = new Color(0.9f, 0.2f, 0.3f);
    private static readonly Color BarBackground = new Color(0f, 0f, 0f, 0.8f);
    private static readonly Vector2 BarSize = new Vector2(1.3f, 0.16f);
    private const float BarBorder = 0.04f;
    private const float BarHeight = 0.9f;

    public int Count { get; private set; }
    public bool IsDrinking { get; private set; }
    public bool IsFull => Count >= maxPotions;

    private PlayerStats stats;
    private PlayerHealth health;
    private PlayerInputController input;
    private SpriteRenderer background;
    private SpriteRenderer bar;

    private void Awake()
    {
        stats = GetComponent<PlayerStats>();
        health = GetComponent<PlayerHealth>();
        input = GetComponent<PlayerInputController>();
    }

    private void Update()
    {
        if (input.PotionPressed)
            TryDrink();
    }

    public void Refill()
    {
        Count = maxPotions;
    }

    /*
     * Empieza a beber. Devuelve false si no puede: sin pociones, con la vida llena o a
     * mitad de un parry o de la Represalia de Caela.
     */
    public bool TryDrink()
    {
        if (IsDrinking || Count <= 0 || health.IsDead || health.IsParrying || stats.currentHp >= stats.maxHP.Current)
            return false;

        Count--;
        CombatEvents.OnPotion?.Invoke(stats);
        StartCoroutine(DrinkRoutine());
        return true;
    }

    private IEnumerator DrinkRoutine()
    {
        IsDrinking = true;
        stats.moveSpeed.SetPercent(this, -moveSlow);
        stats.Effects.Add(this, StatType.MoveSpeed, drinkTime, false);

        for (float elapsed = 0f; elapsed < drinkTime; elapsed += Time.deltaTime)
        {
            ShowBar(elapsed / drinkTime);
            yield return null;
        }

        StopDrinking();
        StartCoroutine(HealRoutine());
    }

    // Cura una parte en cada frame, hasta gastar justo healAmount
    private IEnumerator HealRoutine()
    {
        float left = healAmount;

        while (left > 0f)
        {
            float amount = Mathf.Min(left, healAmount / healTime * Time.deltaTime);
            health.Heal(amount);
            left -= amount;
            yield return null;
        }
    }

    private void StopDrinking()
    {
        IsDrinking = false;
        stats.moveSpeed.RemoveModifiers(this);

        // Al destruir al jugador puede haberse destruido antes
        if (stats.Effects != null)
            stats.Effects.Remove(this);

        if (bar == null)
            return;

        bar.enabled = false;
        background.enabled = false;
    }

    /*
     * Corta la bebida y la curación en marcha: al cambiar de clase y al morir.
     */
    public void Cancel()
    {
        StopAllCoroutines();
        StopDrinking();
    }

    // Barra sobre el jugador que se llena mientras bebe
    private void ShowBar(float progress)
    {
        if (bar == null)
        {
            background = AttackVisuals.CreateBox(transform);
            background.color = BarBackground;
            bar = AttackVisuals.CreateBox(transform);
            bar.color = BarColor;
            bar.sortingOrder = background.sortingOrder + 1;
        }

        bar.enabled = true;
        background.enabled = true;

        // El dibujo se coloca por su centro: así crece desde la izquierda
        Vector2 center = (Vector2)transform.position + (Vector2.up * BarHeight);
        Vector2 left = center + (Vector2.left * (BarSize.x / 2f));
        AttackVisuals.Place(background, center, BarSize + (Vector2.one * (BarBorder * 2f)), 0f);
        AttackVisuals.Place(bar, left + (Vector2.right * (BarSize.x * progress / 2f)), new Vector2(BarSize.x * progress, BarSize.y), 0f);
    }
}
