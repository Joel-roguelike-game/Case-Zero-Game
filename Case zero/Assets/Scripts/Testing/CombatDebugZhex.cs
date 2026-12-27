#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * CombatDebugZhex (TEMPORAL)
 *
 * Pruebas de Zhex, solo en el editor. Usa la preparación y las ayudas de
 * CombatDebugWeapons. Los números esperados están escritos aquí, no leídos de los assets.
 */
public static partial class CombatDebug
{
    private const string CaseZhexWound = "Zhex: herida, pausa y reactivarla";
    private const string CaseZhexTick = "Zhex: máximo por segundo y final de la herida";
    private const string CaseZhexSpread = "Zhex: contagio";
    private const string CaseZhexPlague = "Zhex: plaga al morir";
    private const string CaseZhexHunger = "Zhex: cómo sube y baja el Hambre";
    private const string CaseZhexBite = "Zhex: Mordisco";
    private const string CaseZhexRitual = "Zhex: ritual";

    // Rifle con el daño de Zhex: 12 + 125 % de 10. La herida guarda el 75 %
    private const float ZhexShot = 24.5f;
    private const float ZhexWound = 18.375f;

    private static List<MenuTest> CreateZhexTests() => new()
    {
        new MenuTest { name = CaseZhexWound, prepare = () => PrepareWeapon("Class_Zhex", null, TestZhexWound),
            help = "Automática (8 s): un disparo, cinco números negros y la herida se pausa. Otro disparo la reactiva." },
        new MenuTest { name = CaseZhexTick, prepare = () => PrepareWeapon("Class_Zhex", null, TestZhexTick),
            help = "Automática (2 s): una herida enorme hace 27 y una muy pequeña sale de golpe." },
        new MenuTest { name = CaseZhexSpread, prepare = () => PrepareWeapon("Class_Zhex", null, TestZhexSpread),
            help = "Automática (7 s): un golpe a tres enemigos. Mira cómo aparece el punto rojo en los demás." },
        new MenuTest { name = CaseZhexPlague, prepare = () => PrepareWeapon("Class_Zhex", null, TestZhexPlague),
            help = "Automática (3 s): un enemigo muere herido y su herida pasa al más cercano." },
        new MenuTest { name = CaseZhexHunger, prepare = () => PrepareWeapon("Class_Zhex", null, TestZhexHunger),
            help = "Automática (14 s): mira la barra granate. Sube cada vez más deprisa, espera 8 s y baja." },
        new MenuTest { name = CaseZhexBite, prepare = () => PrepareWeapon("Class_Zhex", null, TestZhexBite),
            help = "Automática (2 s): la barra se pone blanca y un golpe devora dos heridas y cura." },
        new MenuTest { name = CaseZhexRitual, prepare = () => PrepareWeapon("Class_Zhex", null, TestZhexRitual),
            help = "Automática (6 s): primero la activa de verdad, donde tengas el cursor. Después, un ritual sobre 5 enemigos." }
    };

    private static ZhexPassive Zhex => (ZhexPassive)player.classPassive;

    private static float Wound(EnemyCombat enemy) => EnemyDotController.GetWoundAmount(enemy);

    private static bool IsWoundPaused(EnemyCombat enemy) => EnemyDotController.GetWound(enemy)?.IsPaused ?? true;

    // Como CheckDot, pero cada vez puede ser un daño distinto
    private static string CheckWoundHits(string enemyName, EnemyCombat enemy, params float[] expected)
    {
        List<DamageContext> hits = DotHits(enemy);
        bool same = hits.Count == expected.Length;

        for (int i = 0; same && i < expected.Length; i++)
            same = Same(hits[i].damage, expected[i]) && hits[i].textColor.Value == Color.black;

        return same ? null : $"{enemyName} recibe [{ToText(hits.ConvertAll(hit => hit.damage))}] de herida y debería recibir [{ToText(expected)}] en negro";
    }

    private static string CheckWounds(string moment, List<EnemyCombat> enemies, params float[] expected)
    {
        List<float> wounds = enemies.ConvertAll(Wound);

        for (int i = 0; i < expected.Length; i++)
            if (!Same(wounds[i], expected[i]))
                return $"{moment} las heridas son [{ToText(wounds)}] y deberían ser [{ToText(expected)}]";

        return null;
    }

    /*
     * Un disparo deja 18,375. En cinco segundos hace el 25 % de lo que queda en cada uno, y se
     * pausa con 4,36. Otro disparo la sube a 22,74 y vuelve a hacer daño.
     */
    private static IEnumerator TestZhexWound()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(3f, 0f));
        yield return new WaitForSeconds(0.2f);

        yield return FireShots(1, new List<float>());
        float left = ZhexWound;
        float[] ticks = new float[5];

        for (int i = 0; i < ticks.Length; i++)
        {
            ticks[i] = left * 0.25f;
            left -= ticks[i];
        }

        yield return new WaitForSeconds(6.2f);
        string error =
            CheckHits("el enemigo", targets[0], ZhexShot) ??
            CheckWoundHits("con un disparo", targets[0], ticks) ??
            CheckWounds("en pausa,", targets, left);

        if (!IsWoundPaused(targets[0]))
            error ??= "la herida no se pausa a los 5 s sin disparos";

        weaponHits.Clear();
        yield return FireShots(1, new List<float>());

        if (IsWoundPaused(targets[0]))
            error ??= "otro disparo no la reactiva";

        yield return new WaitForSeconds(1.1f);
        error ??= CheckWoundHits("al reactivarla", targets[0], (left + ZhexWound) * 0.25f);
        Report(CaseZhexWound, error, $"guarda {ZhexWound:F1}, hace el 25 % por segundo y se pausa sin perderse");
    }

    // El primero recibe además un 50 % más de daño de todo: a la herida no debe afectarle
    private static IEnumerator TestZhexTick()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(3f, 1f), new Vector2(3f, -1f));
        targets[0].AddDamageTakenModifier(runner, 0.5f);
        yield return new WaitForSeconds(0.2f);

        Zhex.AddWound(player, targets[0], 200f);
        Zhex.AddWound(player, targets[1], 3.9f);
        yield return new WaitForSeconds(1.3f);

        string error =
            CheckWoundHits("el de 200", targets[0], 27f) ??
            CheckWoundHits("el de 3,9", targets[1], 3.9f) ??
            CheckWounds("después", targets, 173f, 0f);

        Report(CaseZhexTick, error, "como mucho 27 por segundo, y el resto pequeño sale de golpe");
    }

    /*
     * El primero llega con 23,73 y en pausa; el segundo, sin herida, y el tercero, con 23,5.
     * El tercero solo puede subir hasta 23,73.
     */
    private static IEnumerator TestZhexSpread()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(1.8f, 0f), new Vector2(1.8f, 1.2f), new Vector2(1.8f, -1.2f));
        yield return new WaitForSeconds(0.2f);

        Zhex.AddWound(player, targets[0], 100f);
        yield return new WaitForSeconds(5.3f);
        bool paused = IsWoundPaused(targets[0]);
        Zhex.AddWound(player, targets[2], 23.5f);
        MeleeWithFullStamina(Vector2.right);
        yield return new WaitForSeconds(0.4f);

        float melee = MeleeDamage(115.5f);
        string error =
            CheckHits("el primero", targets[0], melee) ??
            CheckHits("el segundo", targets[1], melee) ??
            CheckHits("el tercero", targets[2], melee) ??
            CheckWounds("tras el golpe", targets, 23.73f, 4.75f, 23.73f);

        if (!paused)
            error ??= "la herida no estaba en pausa antes del golpe";
        else if (IsWoundPaused(targets[0]))
            error ??= "el golpe no reactiva la herida en pausa";

        Report(CaseZhexSpread, error, "un 20 % de la mayor a los demás, sin pasar de ella, y la reactiva");
    }

    /*
     * Dos muertes: en la primera hay un enemigo a 2 y otro a 3,5; en la segunda, el único
     * que queda está a 6,5.
     */
    private static IEnumerator TestZhexPlague()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(2f, 0f), new Vector2(4f, 0f), new Vector2(2f, 3.5f));
        yield return new WaitForSeconds(0.2f);

        targets[0].GetComponent<EnemyStats>().currentHealth = 1f;
        Zhex.AddWound(player, targets[0], 100f);
        yield return new WaitForSeconds(1.2f);
        bool firstDead = targets[0].health.isDead;
        float near = Wound(targets[1]);
        float far = Wound(targets[2]);

        targets[2].transform.position = targets[1].transform.position + (Vector3.up * 6.5f);
        targets[1].GetComponent<EnemyStats>().currentHealth = 1f;
        yield return new WaitForSeconds(1.2f);
        bool secondDead = targets[1].health.isDead;
        float outside = Wound(targets[2]);

        string error = null;

        if (!firstDead || !secondDead)
            error = "la herida no mata a los enemigos";
        else if (!Same(near, 75f) || !Same(far, 0f))
            error = $"el más cercano recibe {near:F1} y el otro {far:F1}, y deberían ser 75 y 0";
        else if (outside > 0f)
            error = "salta a un enemigo que está a 6,5 unidades, y el máximo es 6";

        Report(CaseZhexPlague, error, "lo que quedaba salta al más cercano, y no pasa de 6 unidades");
    }

    /*
     * Un enemigo: 6 por segundo. Dos: 9. Seis: 14, que es el máximo. Una quemadura cuenta
     * como una herida.
     */
    private static IEnumerator TestZhexHunger()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(3f, 2f), new Vector2(3f, 1f), new Vector2(3f, 0f),
            new Vector2(3f, -1f), new Vector2(4.5f, 1f), new Vector2(4.5f, -1f));
        List<float> gains = new();
        yield return new WaitForSeconds(0.2f);

        foreach (int count in new[] { 1, 2, 6 })
        {
            for (int i = 0; i < count; i++)
                EnemyDotController.Apply(targets[i], DotType.Burn, player, 1f, 10f);

            yield return null;
            float before = Zhex.GetHunger(player);
            float start = Time.time;
            yield return new WaitForSeconds(1f);
            gains.Add((Zhex.GetHunger(player) - before) / (Time.time - start));
        }

        RemoveEnemies();
        yield return null;
        float top = Zhex.GetHunger(player);
        yield return new WaitForSeconds(7.5f);
        float kept = Zhex.GetHunger(player);
        yield return new WaitForSeconds(1.5f);
        float lost = kept - Zhex.GetHunger(player);

        string error = null;

        if (Mathf.Abs(gains[0] - 6f) > 0.3f || Mathf.Abs(gains[1] - 9f) > 0.3f || Mathf.Abs(gains[2] - 14f) > 0.3f)
            error = $"sube [{ToText(gains)}] por segundo con 1, 2 y 6 enemigos, y debería ser [6 / 9 / 14]";
        else if (!Same(top, kept))
            error = $"baja de {top:F1} a {kept:F1} antes de los 8 s";
        else if (Mathf.Abs(lost - 10f) > 1f)
            error = $"en 1 s pierde {lost:F1} y debería perder 10";

        Report(CaseZhexHunger, error, "6, 9 y 14 por segundo, y baja 10 por segundo a los 8 s");
    }

    // Todo ocurre antes del primer segundo: ninguna herida llega a hacer daño por su cuenta
    private static IEnumerator TestZhexBite()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(1.8f, 0f), new Vector2(1.8f, 1.2f), new Vector2(1.8f, -1.2f));
        yield return new WaitForSeconds(0.2f);

        player.currentHp = 40f;
        Zhex.GainHunger(player, 150f);
        float full = Zhex.GetHunger(player);
        bool white = Meter.color == Color.white;

        // Sin heridas no hay nada que devorar: la barra debe seguir llena
        MeleeWithFullStamina(Vector2.right);
        yield return new WaitForSeconds(0.8f);
        float kept = Zhex.GetHunger(player);

        Zhex.AddWound(player, targets[0], 100f);
        Zhex.AddWound(player, targets[1], 40f);
        MeleeWithFullStamina(Vector2.right);
        yield return new WaitForSeconds(0.4f);

        string error =
            CheckWoundHits("el de 100", targets[0], 200f) ??
            CheckWoundHits("el de 40", targets[1], 80f) ??
            CheckWoundHits("el que no tenía", targets[2]) ??
            CheckWounds("tras el Mordisco", targets, 0f, 0f, 0f);

        if (!Same(full, 100f) || !white)
            error = $"al llenarse vale {full:F0} y debería valer 100, con la barra blanca";
        else if (!Same(kept, 100f))
            error = $"golpear a enemigos sin herida la deja en {kept:F0} y debería seguir en 100";
        else if (!Same(Zhex.GetHunger(player), 0f))
            error ??= $"después queda {Zhex.GetHunger(player):F0} de Hambre y debería quedar 0";
        else if (!Same(player.currentHp, 46.4f))
            error ??= $"la vida pasa de 40 a {player.currentHp:F1} y debería ser 46,4";

        Report(CaseZhexBite, error, "el doble de cada herida, un 4 % de vida por cada una y no contagia");
    }

    /*
     * Primero se lanza de verdad, sin enemigos: la zona sale donde esté el cursor. Después,
     * una zona sobre 5 enemigos, con otro fuera. La herida de 72 hace 18, 13,5 y 10,1: el
     * tercer daño solo sale si dentro no se pausa.
     */
    private static IEnumerator TestZhexRitual()
    {
        float speed = player.moveSpeed.Current;
        player.TryActivate();
        float casting = player.moveSpeed.Current;
        bool early = Object.FindFirstObjectByType<ZhexRitualZone>() != null;
        yield return new WaitForSeconds(0.85f);
        bool created = Object.FindFirstObjectByType<ZhexRitualZone>() != null;
        float after = player.moveSpeed.Current;
        float focus = player.currentFocus;
        ZhexRitualZone.Clear();

        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(2f, 0f), new Vector2(2f, 1.2f), new Vector2(2f, -1.2f),
            new Vector2(3.2f, 0.6f), new Vector2(3.2f, -0.6f), new Vector2(-4f, 0f));
        EnemyStats inside = targets[0].GetComponent<EnemyStats>();
        EnemyStats outside = targets[5].GetComponent<EnemyStats>();
        yield return new WaitForSeconds(0.2f);

        ((ZhexActive)player.classActive).Cast(player, player.transform.position + (Vector3.right * 2.5f));
        yield return new WaitForSeconds(0.1f);
        string error = CheckWounds("al tocar la zona", targets, 72f, 72f, 72f, 72f, 72f, 0f);
        float hunger = Zhex.GetHunger(player);
        float slowed = inside.SpeedMultiplier;
        float normal = outside.SpeedMultiplier;
        yield return new WaitForSeconds(4.2f);
        error ??= CheckWoundHits("el de dentro", targets[0], 18f, 13.5f, 10.125f);

        if (!Same(casting, 0f) || !Same(after, speed) || early || !created)
            error = $"al lanzarlo va a {casting:F1} y después a {after:F1} (normal {speed:F1}), y la zona {(created ? "" : "no ")}aparece{(early ? " antes de tiempo" : "")}";
        else if (!Same(focus, 150f))
            error = $"quedan {focus:F0} de focus y deberían ser 150";
        else if (hunger < 40f || hunger > 44f)
            error ??= $"5 enemigos dan {hunger:F1} de Hambre y el máximo por ritual es 40";
        else if (!Same(slowed, 0.6f) || !Same(normal, 1f) || !Same(inside.SpeedMultiplier, 1f))
            error ??= $"velocidad {slowed:F2} dentro, {normal:F2} fuera y {inside.SpeedMultiplier:F2} al acabar. Deberían ser 0,60, 1 y 1";

        Report(CaseZhexRitual, error, "0,75 s quieto, herida de 72, 40 de Hambre y un 40 % más lentos");
    }
}
#endif
