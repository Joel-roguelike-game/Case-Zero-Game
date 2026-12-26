#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

/*
 * CombatDebugClasses (TEMPORAL)
 *
 * Pruebas de las habilidades rehechas de Levee y Xeno, de la barra de la pasiva y de la
 * estabilidad que quita el golpe posterior a un parry, solo en el editor.
 */
public static partial class CombatDebug
{
    private const string CaseDeduction = "Levee: cargas de deducción";
    private const string CaseFinisher = "Levee: disparo definitivo";
    private const string CaseMark = "Levee: marca y espera";
    private const string CaseArmor = "Xeno: coraza";
    private const string CaseRelentless = "Xeno: Implacable";
    private const string CaseMeter = "barra de la pasiva";
    private const string CaseParryStability = "doble estabilidad tras un parry";

    private static List<MenuTest> CreateClassTests() => new()
    {
        new MenuTest { name = CaseDeduction, prepare = () => PrepareWeapon("Class_Levee", null, TestDeduction),
            help = "Automática (18 s): dos críticos dan 2 cargas. A los 10 s se pierde una, a los 15, la otra, y no hay espera." },
        new MenuTest { name = CaseFinisher, prepare = () => PrepareWeapon("Class_Levee", null, TestFinisher),
            help = "Automática (3 s): barra roja, un disparo normal y otro rojo que daña también al de la izquierda." },
        new MenuTest { name = CaseMark, prepare = () => PrepareWeapon("Class_Levee", null, TestMark),
            help = "Automática (8 s): el marcado recibe un 50 % más, el otro, un 10 % de eso, y su muerte quita la espera." },
        new MenuTest { name = CaseArmor, prepare = () => PrepareWeapon("Class_Xeno", null, TestArmor),
            help = "Automática (20 s): los golpes llenan la barra verde, y 17 s después sigue llena." },
        new MenuTest { name = CaseRelentless, prepare = () => PrepareWeapon("Class_Xeno", null, TestRelentless),
            help = "Automática (14 s): se cura, pega más y a los 5 s pierde vida. Termina sola la primera vez y a mano la segunda." },
        new MenuTest { name = CaseMeter, prepare = () => PrepareWeapon("Class_Levee", null, TestMeter),
            help = "Automática (5 s): pasa por los 5 personajes. Mira que la barra se lea bien, sobre todo la negra de Blade." }
    };

    private static MenuTest CreateParryStabilityTest() => new MenuTest { name = CaseParryStability,
        prepare = () => PrepareWeapon("Class_Levee", null, TestParryStability),
        help = "Automática: el golpe posterior a un parry quita el doble de estabilidad, y el siguiente, lo normal." };

    private static ClassMeter Meter => player.classPassive.GetMeter(player) ?? default;

    private static void SetCrit(float chance) => player.critChance.SetFixed(noCritSource, chance);

    private static void HitRanged(EnemyCombat enemy) => PlayerAttack.HitWithWeapon(player, enemy, AttackType.Ranged);

    // =========================
    // LEVEE
    // =========================

    private static string CheckStacks(string moment, int stacks, bool waiting = false)
    {
        ClassMeter meter = Meter;
        float speed = player.moveSpeed.Base * (1f + (0.03f * stacks));

        if (!Same(meter.value, stacks) || !Same(player.moveSpeed.Current, speed))
            return $"{moment} hay {meter.value} cargas y {player.moveSpeed.Current:F2} de velocidad, y deberían ser {stacks} y {speed:F2}";

        if (waiting != meter.seconds.HasValue)
            return waiting ? $"{moment} la barra no queda en espera" : $"{moment} la barra está en espera";

        return null;
    }

    private static IEnumerator TestDeduction()
    {
        EnemyCombat target = SpawnMeleeTargets(Vector2.right * 4f)[0];
        SetCrit(100f);
        HitRanged(target);
        HitRanged(target);
        string error = CheckStacks("tras dos críticos seguidos", 1);

        // 20 % de Levee, más 5 puntos por cada punto de velocidad extra
        player.critChance.RemoveModifiers(noCritSource);

        if (!Same(player.critChance.Current, 21.5f))
            error ??= $"con 1 carga la probabilidad de crítico es {player.critChance.Current:F1} y debería ser 21,5";

        SetCrit(100f);
        yield return new WaitForSeconds(1.1f);
        HitRanged(target);
        error ??= CheckStacks("un segundo después", 2);

        yield return new WaitForSeconds(9.5f);
        error ??= CheckStacks("antes de los 10 s", 2);

        yield return new WaitForSeconds(1f);
        error ??= CheckStacks("pasados 10 s", 1);

        yield return new WaitForSeconds(5f);
        error ??= CheckStacks("pasados 15 s", 0);

        HitRanged(target);
        error ??= CheckStacks("con un crítico justo después de perderlas todas", 1);

        RemoveEnemies();
        Report(CaseDeduction, error, "1 por segundo, 3 % de velocidad, y se pierden una a una desde los 10 s, sin espera");
    }

    private static IEnumerator TestFinisher()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(Vector2.right * 4f, Vector2.left * 6f);
        LeveePassive passive = (LeveePassive)player.classPassive;
        SetCrit(100f);
        passive.Fill(player);
        string error = CheckStacks("al llenar la barra", 6);

        Handler.TryShoot(Vector2.right);
        yield return new WaitForSeconds(0.2f);
        float crit = player.critDamage.Current / 100f;
        error ??= CheckHits("el primero, antes de 1 s,", targets[0], RangedDamage(40f) * crit);
        error ??= CheckStacks("tras un disparo normal", 6);

        yield return new WaitForSeconds(1f);
        weaponHits.Clear();
        float finisher = RangedDamage(40f) * 2.5f * crit;
        Handler.TryShoot(Vector2.right);
        yield return new WaitForSeconds(0.2f);
        List<DamageContext> shared = weaponHits.FindAll(hit => hit.target == targets[1]);

        error ??= CheckHits("con el disparo definitivo, el primero", targets[0], finisher);

        if (shared.Count != 1 || !Same(shared[0].damage, finisher * 0.25f))
            error ??= $"el otro enemigo recibe [{string.Join(", ", shared.Select(hit => hit.damage))}] y debería recibir {finisher * 0.25f:F1}";

        error ??= CheckStacks("tras el disparo definitivo", 0, true);
        RemoveEnemies();
        Report(CaseFinisher, error, $"{finisher:F1} al primero y {finisher * 0.25f:F1} al resto");
    }

    private static IEnumerator TestMark()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(Vector2.right * 4f, Vector2.left * 6f);
        yield return null;
        player.TryActivate();
        EnemyCombat marked = ((LeveeActive)player.classActive).GetTarget(player);

        if (marked == null)
        {
            Fail($"{CaseMark}: la activa no marca a nadie");
            RemoveEnemies();
            yield break;
        }

        string error = CheckStacks("al usar la activa", 6);

        if (!Same(player.currentFocus, 150f))
            error ??= $"quedan {player.currentFocus:F0} de focus y deberían ser 150";

        EnemyCombat other = targets.Find(enemy => enemy != marked);
        float expected = RangedDamage(40f) * 1.5f;
        HitRanged(marked);
        List<DamageContext> shared = weaponHits.FindAll(hit => hit.target == other);
        error ??= CheckHits("el marcado", marked, expected);

        if (shared.Count != 1 || !Same(shared[0].damage, expected * 0.1f))
            error ??= $"el otro recibe [{string.Join(", ", shared.Select(hit => hit.damage))}] y debería recibir {expected * 0.1f:F1}";

        // También la máxima: el comprobador del focus cuenta los cuartos de vida que pierde
        EnemyStats markedStats = marked.GetComponent<EnemyStats>();
        markedStats.baseHealth = 1f;
        markedStats.currentHealth = 1f;
        HitRanged(marked);

        // La barra llena se vacía sola a los 6 s
        yield return new WaitForSeconds(6.3f);
        error ??= CheckStacks("al vaciarse tras matar al marcado", 0);
        SetCrit(100f);
        HitRanged(other);
        error ??= CheckStacks("con un crítico justo después", 1);

        RemoveEnemies();
        Report(CaseMark, error, "50 % más de daño, un 10 % a los demás y sin espera al morir");
    }

    // =========================
    // XENO
    // =========================

    // Los multiplicadores, con Implacable en marcha
    private static string CheckArmor(string moment, float armor, float meleeBonus = 1f, float rangedBonus = 1f)
    {
        float current = ((XenoPassive)player.classPassive).GetArmor(player);
        float damage = 10f + (current * 0.075f);

        if (!Same(current, armor))
            return $"{moment} tiene {current:F1} de coraza y debería tener {armor:F1}";

        if (!Same(player.caCDmg.Current, damage * meleeBonus) || !Same(player.distDmg.Current, damage * rangedBonus))
            return $"{moment} hace {player.caCDmg.Current:F2} y {player.distDmg.Current:F2} de daño, y deberían ser {damage * meleeBonus:F2} y {damage * rangedBonus:F2}";

        return null;
    }

    private static IEnumerator TestArmor()
    {
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        health.TakeDamage(20f);
        string error = Same(player.currentHp, 100f) ? CheckArmor("tras 20 de daño", 10f) : $"tiene {player.currentHp:F0} de vida y deberían ser 100";

        // Por encima del máximo, que es 90. Entre golpes hay 1 s de invulnerabilidad
        for (int i = 0; i < 2; i++)
        {
            yield return new WaitForSeconds(1.1f);
            RefillPlayer();
            health.TakeDamage(110f);
        }

        error ??= CheckArmor("tras mucho daño", 90f);
        RefillPlayer();

        // Antes empezaba a bajar a los 15 s sin recibir daño
        yield return new WaitForSeconds(17f);
        error ??= CheckArmor("17 s después", 90f);
        Report(CaseArmor, error, "la mitad del daño, máximo 90, 7,5 % como daño y no baja con el tiempo");
    }

    private static string CheckBoost(string moment, bool boosted)
    {
        // La coraza suma antes de los porcentajes
        float damage = 10f + (((XenoPassive)player.classPassive).GetArmor(player) * 0.075f);
        float melee = damage * (boosted ? 1.3f : 1f);
        float ranged = damage * (boosted ? 1.4f : 1f);
        float reach = boosted ? 2f : 1f;

        return Same(player.caCDmg.Current, melee) && Same(player.distDmg.Current, ranged) && Same(player.caCRange.Current, reach)
            ? null
            : $"{moment} tiene {player.caCDmg.Current:F1} y {player.distDmg.Current:F1} de daño y x{player.caCRange.Current:F1} de alcance, y deberían ser {melee:F1}, {ranged:F1} y x{reach:F0}";
    }

    private static IEnumerator TestRelentless()
    {
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        health.TakeDamage(60f);
        player.TryActivate();

        // 60 + 20 + la mitad de los 30 de coraza
        string error = Same(player.currentHp, 95f) ? null : $"queda con {player.currentHp:F1} de vida y deberían ser 95";
        error ??= CheckArmorGone("al usarla") ?? CheckBoost("al usarla", true);

        if (!Same(player.currentFocus, 100f))
            error ??= $"quedan {player.currentFocus:F0} de focus y deberían ser 100";

        yield return new WaitForSeconds(1.2f);
        health.TakeDamage(5f);
        player.TryActivate();
        error ??= CheckArmorGone("al recibir daño mientras dura") ?? CheckBoost("al pulsarla antes de 5 s", true);

        yield return new WaitForSeconds(3.6f);

        if (!Same(player.currentHp, 90f))
            error ??= $"antes de los 5 s tiene {player.currentHp:F1} de vida y deberían ser 90";

        yield return new WaitForSeconds(2.2f);

        // 2 s a 4,8 por segundo
        if (Mathf.Abs(player.currentHp - 80.4f) > 1.5f)
            error ??= $"2 s después tiene {player.currentHp:F1} de vida y deberían ser unos 80";

        // Ha perdido vida desde los 90 que tenía: la mitad es coraza
        error ??= CheckArmor("mientras pierde vida", (90f - player.currentHp) * 0.5f, 1.3f, 1.4f);

        // El mínimo es 30
        player.currentHp = 31f;
        yield return new WaitForSeconds(0.5f);

        if (!Same(player.currentHp, 30f))
            error ??= $"se detiene con {player.currentHp:F1} de vida y deberían ser 30";

        error ??= CheckBoost("al terminar sola", false) ?? CheckFullCooldown("al terminar sola");

        // Otra vez, y ahora se termina a mano
        UseClass("Class_Xeno");
        yield return null;
        player.TryActivate();
        yield return new WaitForSeconds(5.3f);

        if (!player.classActive.CanStop(player))
            error ??= "pasados 5 s no se puede terminar a mano";

        player.TryActivate();
        yield return null;
        yield return null;
        error ??= CheckBoost("al terminarla a mano", false) ?? CheckFullCooldown("al terminarla a mano");

        if (!Same(player.currentFocus, 100f))
            error ??= $"terminarla deja {player.currentFocus:F0} de focus y deberían ser 100";

        Report(CaseRelentless, error, "cura, más daño y alcance, 4 % de vida por segundo hasta el 25 %, la mitad como coraza, y 20 s de cooldown al acabar");
    }

    private static string CheckArmorGone(string moment)
    {
        float armor = ((XenoPassive)player.classPassive).GetArmor(player);
        return Same(armor, 0f) ? null : $"{moment} tiene {armor:F1} de coraza y no debería tener";
    }

    private static string CheckFullCooldown(string moment)
    {
        float left = player.ActiveCooldownLeft;
        return left > 19f && left <= 20f ? null : $"{moment} el cooldown es de {left:F1} s y debería ser de 20";
    }

    // =========================
    // BARRA Y PARRY
    // =========================

    private static IEnumerator TestMeter()
    {
        (string className, string label)[] expected =
            { ("Levee", "Deducción"), ("Xeno", "Coraza"), ("Blade", "Eco"), ("Caela", null), ("Zhex", null) };
        PassiveMeter meter = Object.FindFirstObjectByType<PassiveMeter>(FindObjectsInactive.Include);
        string error = null;

        foreach (var (className, label) in expected)
        {
            UseClass("Class_" + className);

            if (className == "Blade")
                CombatEvents.OnDash?.Invoke(player);

            yield return new WaitForSeconds(0.8f);
            string shown = meter.gameObject.activeSelf ? meter.transform.Find("Name").GetComponent<TMP_Text>().text : null;

            if (shown != label)
                error ??= $"{className} muestra \"{shown ?? "nada"}\" y debería mostrar \"{label ?? "nada"}\"";

            // El eco dura 5 s y han pasado 0,8
            if (className == "Blade" && Mathf.Abs(Meter.value - 4.2f) > 0.15f)
                error ??= $"al eco le quedan {Meter.value:F1} s en la barra y deberían ser 4,2";
        }

        Report(CaseMeter, error, "Deducción, Coraza y Eco. Caela y Zhex, sin barra");
    }

    private static IEnumerator TestParryStability()
    {
        EnemyCombat target = SpawnMeleeTargets(Vector2.right * 4f)[0];
        EnemyStats stats = target.GetComponent<EnemyStats>();
        yield return null;
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        health.StartParryInvulnerability(0.3f);
        health.TakeDamage(10f, target);

        // Con 100000 de estabilidad, los decimales se perderían
        stats.baseStability = 100f;
        stats.currentStability = 100f;
        HitRanged(target);
        float first = 100f - stats.currentStability;
        HitRanged(target);
        float second = 100f - stats.currentStability - first;
        float normal = player.weaponRanged.stabilityBreak;
        string error = Same(first, normal * 2f) && Same(second, normal) ? null : $"quitan {first:F1} y {second:F1}, y deberían ser {normal * 2f:F1} y {normal:F1}";

        RemoveEnemies();
        Report(CaseParryStability, error, $"{first:F1} tras el parry y {second:F1} después");
    }
}
#endif
