using System.Collections.Generic;
using UnityEngine;

/*
 * EnemyDotController
 *
 * Daño con el tiempo de un enemigo: quemadura, sangrado y la herida de Zhex. Se añade solo
 * al recibir el primero.
 */
public class EnemyDotController : MonoBehaviour
{
    private const float MinMarkSize = 0.25f;
    private const float MaxMarkSize = 0.75f;
    private const float PausedAlpha = 0.35f;
    private static readonly Color WoundMarkColor = new Color(0.5f, 0f, 0.05f);

    private readonly List<BaseDotInstance> dots = new();
    private SpriteRenderer woundMark;

    private EnemyCombat enemy;

    private void Awake()
    {
        enemy = GetComponent<EnemyCombat>();
    }

    private void Update()
    {
        for (int i = dots.Count - 1; i >= 0; i--)
        {
            dots[i].Tick(enemy);

            if (dots[i].IsFinished)
                dots.RemoveAt(i);
        }

        // El propio daño de esta vuelta puede haberlo matado
        if (!enemy.health.isDead)
            UpdateWoundMark();
    }

    private static EnemyDotController GetOrAdd(EnemyCombat enemy)
    {
        return enemy.TryGetComponent(out EnemyDotController controller) ? controller : enemy.gameObject.AddComponent<EnemyDotController>();
    }

    /*
     * Aplica una quemadura o un sangrado. Un enemigo solo tiene uno de cada tipo: repetirlo
     * renueva su duración. Uno flojo no sustituye a otro al que le quede más daño: pueden
     * venir de dos sitios, como la Guadaña y un objeto.
     */
    public static void Apply(EnemyCombat enemy, DotType type, PlayerStats owner, float damagePerTick, float duration)
    {
        if (enemy.health.isDead)
            return;

        EnemyDotController controller = GetOrAdd(enemy);
        StatusDot dot = (StatusDot)controller.dots.Find(d => d is StatusDot status && status.type == type);

        if (dot == null)
        {
            dot = new StatusDot(type);
            controller.dots.Add(dot);
        }
        else if (damagePerTick * duration < dot.RemainingDamage)
            return;

        dot.Refresh(owner, damagePerTick, duration);
    }

    // Suma a la herida del enemigo, o se la abre si no tenía
    public static void AddWound(EnemyCombat enemy, PlayerStats owner, ZhexPassive rules, float amount)
    {
        if (enemy.health.isDead || amount <= 0f)
            return;

        WoundDot wound = GetWound(enemy);

        if (wound == null)
        {
            wound = new WoundDot(owner, rules);
            GetOrAdd(enemy).dots.Add(wound);
        }

        wound.Add(amount);
    }

    // null si no tiene. Un enemigo muerto conserva la suya: la lee la plaga de Zhex
    public static WoundDot GetWound(EnemyCombat enemy)
    {
        return enemy.TryGetComponent(out EnemyDotController controller) ? (WoundDot)controller.dots.Find(d => d is WoundDot) : null;
    }

    public static float GetWoundAmount(EnemyCombat enemy)
    {
        WoundDot wound = GetWound(enemy);
        return wound != null ? wound.Amount : 0f;
    }

    // Quita esa parte de la herida, de 0 a 1, y devuelve toda la que había
    public static float ConsumeWound(EnemyCombat enemy, float part = 1f)
    {
        WoundDot wound = GetWound(enemy);

        if (wound == null)
            return 0f;

        float amount = wound.Amount;
        wound.Remove(part);

        if (wound.IsFinished)
            enemy.GetComponent<EnemyDotController>().dots.Remove(wound);

        return amount;
    }

    public static bool HasAny(EnemyCombat enemy)
    {
        return enemy.TryGetComponent(out EnemyDotController controller) && controller.dots.Count > 0;
    }

    // Tiene alguno haciéndole daño ahora: una herida en pausa no cuenta
    public static bool IsSuffering(EnemyCombat enemy)
    {
        return enemy.TryGetComponent(out EnemyDotController controller) && controller.dots.Exists(dot => !dot.IsPaused);
    }

    /*
     * Un punto bajo el enemigo: cuanto mayor es la herida, más grande. En pausa, casi
     * transparente.
     */
    private void UpdateWoundMark()
    {
        WoundDot wound = GetWound(enemy);

        if (wound == null)
        {
            RemoveWoundMark();
            return;
        }

        if (woundMark == null)
            woundMark = AttackVisuals.CreateSector(transform, 360f);

        Bounds body = GetComponent<Collider2D>().bounds;
        float size = Mathf.Lerp(MinMarkSize, MaxMarkSize, wound.Intensity);
        AttackVisuals.Place(woundMark, new Vector2(body.center.x, body.min.y - 0.35f), Vector2.one * size, 0f);
        woundMark.color = WoundMarkColor;
        AttackVisuals.SetAlpha(woundMark, wound.IsPaused ? PausedAlpha : 1f);
    }

    private void RemoveWoundMark()
    {
        if (woundMark != null)
            Destroy(woundMark.gameObject);

        woundMark = null;
    }

    // Al morir
    private void OnDisable()
    {
        RemoveWoundMark();
    }
}
