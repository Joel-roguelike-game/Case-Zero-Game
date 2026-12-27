using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * ZhexPassive (El quinto devorador)
 *
 * - Herida: cada disparo que acierta guarda parte de su daño en el enemigo, y WoundDot lo
 *   va haciendo por segundos.
 * - Contagio: un golpe melee a varios enemigos pasa a los demás parte de la herida mayor.
 * - Plaga: si un enemigo muere herido, lo que quedaba pasa al más cercano.
 * - Hambre: la barra sube mientras haya enemigos sufriendo daño con el tiempo. Llena, ya no
 *   baja.
 * - Mordisco: con la barra llena, el siguiente golpe melee devora las heridas de todos los
 *   golpeados, hace su daño de una vez y cura.
 *
 * Las heridas las guarda cada enemigo en EnemyDotController. ZhexRitualZone usa AddWound y
 * GainHunger.
 */
[CreateAssetMenu(menuName = "Classes/Passives/ZhexPassive")]
public class ZhexPassive : SOClassPassive
{
    private static readonly Color HungerColor = new Color(0.55f, 0.03f, 0.15f);
    private static readonly Color HungerTextColor = new Color(0.9f, 0.3f, 0.4f);

    [Header("Herida")]
    [Tooltip("Parte del daño de cada disparo que se guarda.")]
    public float woundPercent = 75f;
    [Tooltip("Parte de la herida que hace cada segundo.")]
    public float tickPercent = 25f;
    [Tooltip("Máximo por segundo, sobre la suma del daño a distancia y cuerpo a cuerpo.")]
    public float maxTickPercent = 150f;
    [Tooltip("Si en un segundo fuera a hacer menos que esto, hace todo lo que queda.")]
    public float minTick = 1f;
    [Tooltip("Segundos sin recibir un disparo hasta que se pausa.")]
    public float pauseTime = 2f;

    [Header("Contagio y plaga")]
    [Tooltip("Parte de la herida mayor que reciben los demás golpeados.")]
    public float spreadPercent = 20f;
    public float plagueRange = 6f;

    [Header("Hambre")]
    public float maxHunger = 100f;
    [Tooltip("Por segundo, con un enemigo sufriendo.")]
    public float hungerPerSecond = 6f;
    public float hungerPerExtraEnemy = 2f;
    public float maxHungerPerSecond = 14f;
    [Tooltip("Segundos sin ningún enemigo sufriendo hasta que baja.")]
    public float hungerLossDelay = 8f;
    public float hungerLossPerSecond = 10f;

    [Header("Mordisco")]
    [Tooltip("Sobre lo que le quedaba a cada herida.")]
    public float bitePercent = 200f;
    [Tooltip("Vida máxima que cura por enemigo devorado, de 0 a 1.")]
    public float healPerEnemy = 0.04f;
    public float maxHeal = 0.2f;

    [Header("Pistas clave, en orden")]
    [Tooltip("1: sustituye a spreadPercent.")]
    public float upgradedSpread = 30f;
    [Tooltip("2: sustituye a woundPercent.")]
    public float upgradedWound = 100f;
    [Tooltip("3: enemigos a los que pasa la herida de uno muerto.")]
    public int upgradedPlagueTargets = 2;
    [Tooltip("3: si llega a varios, máximo con el que queda cada uno, sobre la herida del muerto. 1.4 es un 40 % más.")]
    public float upgradedPlagueLimit = 1.4f;
    [Tooltip("4: parte de la herida que gasta el Mordisco. El daño no cambia.")]
    public float upgradedBiteCost = 0.5f;
    [Tooltip("4: Hambre que queda después del Mordisco.")]
    public float hungerAfterBite = 20f;

    private class State
    {
        public float hunger;
        public float lastSuffering;
    }

    private readonly Dictionary<PlayerStats, State> states = new();

    public override string GetDetails(SOPlayerClass c)
    {
        return $"Cada disparo que acierta guarda en el enemigo un {woundPercent:0.#} % de su daño como herida, sin máximo.\n" +
               $"Cada segundo, la herida hace un {tickPercent:0.#} % de lo que queda y lo gasta. Como mucho hace un {maxTickPercent:0.#} % de la suma de tus dos daños ({(c.caCDmg + c.distDmg) * maxTickPercent / 100f:0.#} a nivel 1). Tras {pauseTime:0.#} s sin que le dispares se pausa, pero no se pierde.\n" +
               $"Si golpeas cuerpo a cuerpo a varios enemigos, los demás reciben un {spreadPercent:0.#} % de la herida mayor, sin pasar de ella, y sus heridas en pausa se reactivan.\n" +
               $"Si un enemigo muere herido, lo que quedaba pasa al más cercano a {plagueRange:0.#} m o menos.\n" +
               $"Tu Hambre sube {hungerPerSecond:0.#} por segundo con un enemigo sufriendo daño con el tiempo y {hungerPerExtraEnemy:0.#} más por cada otro, hasta {maxHungerPerSecond:0.#}. Tras {hungerLossDelay:0.#} s sin ninguno, baja {hungerLossPerSecond:0.#} por segundo.\n" +
               $"Con {maxHunger:0.#} de Hambre ya no baja, y tu siguiente golpe cuerpo a cuerpo a un enemigo herido es un Mordisco. Devoras las heridas de todos los que golpeas, haces de golpe un {bitePercent:0.#} % de lo que quedaba y te curas un {healPerEnemy * 100f:0.#} % de la vida máxima por cada uno, hasta un {maxHeal * 100f:0.#} %.";
    }

    public override string[] GetUpgrades() => new[]
    {
        $"El contagio pasa a los demás un {upgradedSpread:0.#} % de la herida mayor, en vez de un {spreadPercent:0.#} %.",
        $"Tus disparos guardan como herida un {upgradedWound:0.#} % de su daño, en vez de un {woundPercent:0.#} %.",
        $"La herida de un enemigo muerto pasa a los {upgradedPlagueTargets} enemigos más cercanos. Si llega a más de uno, la herida de cada uno no puede superar así en más de un {(upgradedPlagueLimit - 1f) * 100f:0.#} % la del muerto.",
        $"El Mordisco hace el mismo daño, pero gasta solo un {upgradedBiteCost * 100f:0.#} % de cada herida, y te deja con {hungerAfterBite:0.#} de Hambre."
    };

    public override ClassMeter? GetMeter(PlayerStats stats)
    {
        if (!states.TryGetValue(stats, out State state))
            return null;

        bool full = state.hunger >= maxHunger;

        return new ClassMeter("Hambre", state.hunger, maxHunger, full ? Color.white : HungerColor)
        {
            textColor = full ? Color.white : HungerTextColor
        };
    }

    public override void Activate(PlayerStats stats)
    {
        State state = states[stats] = new State { lastSuffering = CombatClock.Now };
        CombatEvents.OnPlayerHit += OnPlayerHit;
        CombatEvents.OnMeleeHit += OnMeleeHit;
        CombatEvents.OnEnemyKilled += OnEnemyKilled;
        stats.StartCoroutine(Tick(state));
    }

    public override void Deactivate(PlayerStats stats)
    {
        CombatEvents.OnPlayerHit -= OnPlayerHit;
        CombatEvents.OnMeleeHit -= OnMeleeHit;
        CombatEvents.OnEnemyKilled -= OnEnemyKilled;
        states.Remove(stats);
    }

    // =========================
    // HERIDA
    // =========================

    public float GetMaxTick(PlayerStats stats) => (stats.caCDmg.Current + stats.distDmg.Current) * maxTickPercent / 100f;

    public void AddWound(PlayerStats stats, EnemyCombat enemy, float amount)
    {
        EnemyDotController.AddWound(enemy, stats, this, amount);
    }

    // ctx.damage ya es el daño final: con crítico, parry, rotura y objetos
    private void OnPlayerHit(PlayerStats stats, DamageContext ctx)
    {
        if (states.ContainsKey(stats) && ctx.attackType == AttackType.Ranged)
            AddWound(stats, ctx.target, ctx.damage * (stats.PassiveUpgrades >= 2 ? upgradedWound : woundPercent) / 100f);
    }

    // El enemigo muerto conserva su herida, y ya no está en la lista de vivos
    private void OnEnemyKilled(PlayerStats stats, EnemyCombat enemy)
    {
        if (!states.ContainsKey(stats))
            return;

        float left = EnemyDotController.GetWoundAmount(enemy);

        if (left <= 0f)
            return;

        int count = stats.PassiveUpgrades >= 3 ? upgradedPlagueTargets : 1;
        HashSet<EnemyCombat> reached = new();

        // reached: nadie la recibe dos veces
        for (int i = 0; i < count; i++)
        {
            EnemyCombat nearest = EnemyCombat.FindNearest(enemy.transform.position, plagueRange, reached);

            if (nearest == null)
                break;

            reached.Add(nearest);
        }

        foreach (EnemyCombat target in reached)
        {
            // Con varios, sin este límite cada muerte duplicaría la herida total de un grupo
            float added = reached.Count > 1 ? Mathf.Min(left, (left * upgradedPlagueLimit) - EnemyDotController.GetWoundAmount(target)) : left;
            AddWound(stats, target, added);

            // También si ya estaba en el límite y no ha recibido nada
            EnemyDotController.GetWound(target).KeepActive(pauseTime);
        }
    }

    // =========================
    // GOLPES CUERPO A CUERPO
    // =========================

    private void OnMeleeHit(PlayerStats stats, IReadOnlyList<EnemyCombat> enemies)
    {
        if (!states.TryGetValue(stats, out State state))
            return;

        if (state.hunger >= maxHunger && Bite(stats, enemies))
        {
            state.hunger = stats.PassiveUpgrades >= 4 ? hungerAfterBite : 0f;
            state.lastSuffering = CombatClock.Now;
            return;
        }

        Spread(stats, enemies);
    }

    /*
     * Nadie supera por contagio la herida de quien contagia: sin ese límite, golpear a un
     * grupo haría crecer todas las heridas sin fin.
     */
    private void Spread(PlayerStats stats, IReadOnlyList<EnemyCombat> enemies)
    {
        if (enemies.Count < 2)
            return;

        EnemyCombat source = null;
        float most = 0f;

        foreach (EnemyCombat enemy in enemies)
        {
            float amount = enemy.health.isDead ? 0f : EnemyDotController.GetWoundAmount(enemy);

            if (amount > most)
            {
                source = enemy;
                most = amount;
            }
        }

        if (source == null)
            return;

        float percent = stats.PassiveUpgrades >= 1 ? upgradedSpread : spreadPercent;

        foreach (EnemyCombat enemy in enemies)
        {
            if (enemy.health.isDead)
                continue;

            if (enemy != source)
                AddWound(stats, enemy, Mathf.Min(most * percent / 100f, most - EnemyDotController.GetWoundAmount(enemy)));

            EnemyDotController.GetWound(enemy).KeepActive(pauseTime);
        }
    }

    /*
     * Devuelve si ha devorado alguna herida: si no, la barra sigue llena. No toca el Hambre:
     * también lo usa el final del ritual.
     */
    public bool Bite(PlayerStats stats, IEnumerable<EnemyCombat> enemies)
    {
        float spent = stats.PassiveUpgrades >= 4 ? upgradedBiteCost : 1f;
        Dictionary<EnemyCombat, float> wounds = new();

        // Primero se gastan todas y después se hace el daño: si uno muere, lo que le quede
        // pasa a otro por la plaga, y no debe devorarse también en este mismo Mordisco
        foreach (EnemyCombat enemy in enemies)
        {
            if (enemy == null || enemy.health.isDead || enemy.IsInvulnerable)
                continue;

            float wound = EnemyDotController.ConsumeWound(enemy, spent);

            if (wound > 0f)
                wounds[enemy] = wound;
        }

        foreach (KeyValuePair<EnemyCombat, float> wound in wounds)
            PlayerAttack.HitExact(stats, wound.Key, wound.Value * bitePercent / 100f, StatusDot.GetColor(DotType.Wound));

        stats.GetComponent<PlayerHealth>().HealPercent(Mathf.Min(wounds.Count * healPerEnemy, maxHeal));
        return wounds.Count > 0;
    }

    // =========================
    // HAMBRE
    // =========================

    public float GetHunger(PlayerStats stats) => states.TryGetValue(stats, out State state) ? state.hunger : 0f;

    public void GainHunger(PlayerStats stats, float amount)
    {
        if (states.TryGetValue(stats, out State state))
            state.hunger = Mathf.Min(state.hunger + amount, maxHunger);
    }

    private IEnumerator Tick(State state)
    {
        while (true)
        {
            UpdateHunger(state);
            yield return null;
        }
    }

    private void UpdateHunger(State state)
    {
        int suffering = 0;

        foreach (EnemyCombat enemy in EnemyCombat.Alive)
            if (EnemyDotController.IsSuffering(enemy))
                suffering++;

        if (suffering > 0)
            state.lastSuffering = CombatClock.Now;

        // Llena espera al Mordisco, sin subir ni bajar
        if (state.hunger >= maxHunger)
            return;

        if (suffering > 0)
        {
            float perSecond = Mathf.Min(hungerPerSecond + ((suffering - 1) * hungerPerExtraEnemy), maxHungerPerSecond);
            state.hunger = Mathf.Min(state.hunger + (perSecond * Time.deltaTime), maxHunger);
        }
        else if (!CombatClock.Paused && CombatClock.Now >= state.lastSuffering + hungerLossDelay)
            state.hunger = Mathf.Max(state.hunger - (hungerLossPerSecond * Time.deltaTime), 0f);
    }
}
