#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * CombatDebugCaela (TEMPORAL)
 *
 * Pruebas de Caela, solo en el editor. Usa la preparación y las ayudas de
 * CombatDebugWeapons. Los números esperados están escritos aquí, no leídos de los assets.
 */
public static partial class CombatDebug
{
    private const string CaseCaelaCharges = "Caela: Ímpetu y espera del parry";
    private const string CaseCaelaCounter = "Caela: Represalia y contraataque";
    private const string CaseCaelaMiss = "Caela: Represalia sin recibir golpes";
    private const string CaseChargePause = "Cargas en pausa entre combates";

    private static List<MenuTest> CreateCaelaTests() => new()
    {
        new MenuTest { name = CaseCaelaCharges, prepare = () => PrepareWeapon("Class_Caela", null, TestCaelaCharges),
            help = "Automática (15 s): parries de verdad. Mira la barra roja: se llena con 8 y después pierde dos cargas." },
        new MenuTest { name = CaseCaelaCounter, prepare = () => PrepareWeapon("Class_Caela", null, TestCaelaCounter),
            help = "Automática (2 s): el primer enemigo recibe 378 y el de al lado, 43,2." },
        new MenuTest { name = CaseCaelaMiss, prepare = () => PrepareWeapon("Class_Caela", null, TestCaelaMiss),
            help = "Automática (2 s): con 5 cargas no deja usarla. Con 6, nadie golpea y recupera 2." },
        new MenuTest { name = CaseChargePause, prepare = () => PrepareWeapon("Class_Caela", null, TestChargePause),
            help = "Automática (32 s): Caela, Levee y Zhex. Con la sala completada, la barra no baja. Al aparecer otro enemigo, sigue donde estaba." }
    };

    private static CaelaPassive Caela => (CaelaPassive)player.classPassive;

    // Un parry con éxito por carga, sin gastar energía ni esperar
    private static void GiveCharges(int count, EnemyCombat enemy)
    {
        for (int i = 0; i < count; i++)
        {
            CombatEvents.OnParry?.Invoke(player);
            CombatEvents.OnParrySuccess?.Invoke(player, enemy);
        }
    }

    // Segundos desde start hasta que se puede hacer otro parry, que deja empezado
    private static IEnumerator WaitForNextParry(float start, List<float> waits)
    {
        PlayerMovement movement = player.GetComponent<PlayerMovement>();

        while (!movement.TryParry() && Time.time < start + 5f)
            yield return null;

        waits.Add(Time.time - start);
    }

    /*
     * Dos ataques en el mismo parry dan una sola carga. La espera es de 0,7 s con éxito y
     * de 1 s sin él, más los 0,15 s de la postura.
     */
    private static IEnumerator TestCaelaCharges()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(4f, 1f), new Vector2(4f, -1f));
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        List<float> waits = new();
        yield return new WaitForSeconds(0.2f);

        float stamina = player.currentStamina;
        float start = Time.time;
        player.GetComponent<PlayerMovement>().TryParry();
        float cost = stamina - player.currentStamina;
        health.TakeDamage(10f, targets[0]);
        health.TakeDamage(10f, targets[1]);
        int first = Caela.GetCharges(player);
        float damage = player.caCDmg.Current;
        float multiplier = player.parryMultiplier.Current;

        // El segundo parry no bloquea nada
        yield return WaitForNextParry(start, waits);
        start = Time.time;
        yield return WaitForNextParry(start, waits);

        GiveCharges(9, targets[0]);
        int most = Caela.GetCharges(player);
        float mostMelee = player.caCDmg.Current;
        float mostRanged = player.distDmg.Current;
        float mostMultiplier = player.parryMultiplier.Current;
        yield return new WaitForSeconds(7.7f);
        int kept = Caela.GetCharges(player);
        yield return new WaitForSeconds(0.6f);
        int left = Caela.GetCharges(player);
        yield return new WaitForSeconds(4f);
        int last = Caela.GetCharges(player);

        string error = null;

        if (!Same(cost, 7.5f))
            error = $"el parry cuesta {cost:F1} de energía y debería costar 7,5";
        else if (first != 1 || !Same(damage, 13.2f) || !Same(multiplier, 2.625f))
            error = $"un parry a dos ataques da {first} cargas, daño {damage:F1} y multiplicador x{multiplier:F3}. Deberían ser 1, 13,2 y x2,625";
        else if (Mathf.Abs(waits[0] - 0.85f) > 0.1f || Mathf.Abs(waits[1] - 1.15f) > 0.1f)
            error = $"tarda {waits[0]:F2} s tras un éxito y {waits[1]:F2} s tras un fallo, y deberían ser 0,85 y 1,15";
        else if (most != 8 || !Same(mostMelee, 21.6f) || !Same(mostRanged, 21.6f) || !Same(mostMultiplier, 3.5f))
            error = $"el máximo es de {most} cargas, daño {mostMelee:F1} y {mostRanged:F1} y x{mostMultiplier:F1}. Deberían ser 8, 21,6 y x3,5";
        else if (kept != 8 || left != 7 || last != 6)
            error = $"antes de los 8 s tiene {kept} cargas, después {left} y a los 12 s {last}. Deberían ser 8, 7 y 6";

        Report(CaseCaelaCharges, error, "7,5 de energía, 0,7 s de espera con éxito, hasta 8 cargas, pierde la primera a los 8 s y otra cada 4");
    }

    /*
     * Con 8 cargas: daño 21,6 y multiplicador x3,5. El contraataque hace 21,6 · 5 · 3,5 y la
     * explosión, 21,6 · 2. El segundo enemigo está a 2 del primero, y el tercero, a 6.
     */
    private static IEnumerator TestCaelaCounter()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(2.5f, 0f), new Vector2(4.5f, 0f), new Vector2(8.5f, 0f));
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        yield return new WaitForSeconds(0.2f);

        GiveCharges(8, targets[2]);
        float hp = player.currentHp;
        player.TryActivate();
        yield return null;
        int spent = Caela.GetCharges(player);
        float held = player.caCDmg.Current;
        float focus = player.currentFocus;
        bool blocking = health.IsParrying;

        health.TakeDamage(10f, targets[0]);
        bool ended = !health.IsParrying;
        bool marked = targets[0].IsParryAffected;
        int charges = Caela.GetCharges(player);
        float damage = player.caCDmg.Current;
        bool safe = !health.TakeDamage(10f, targets[1]) && Same(player.currentHp, hp);
        yield return new WaitForSeconds(0.5f);
        bool vulnerable = health.TakeDamage(10f, targets[1]);
        yield return new WaitForSeconds(0.8f);
        int later = Caela.GetCharges(player);

        List<float> explosion = weaponHits.FindAll(hit => hit.target == targets[1]).ConvertAll(hit => hit.damage);
        bool reached = weaponHits.Exists(hit => hit.target == targets[2]);
        string error = CheckHits("quien la golpea", targets[0], 378f);

        if (spent != 0 || !Same(held, 21.6f) || !Same(focus, 100f) || !blocking)
            error = $"al activarla quedan {spent} cargas, daño {held:F1} y {focus:F0} de focus. Deberían ser 0, 21,6 y 100, y bloquear ataques";
        else if (weaponHits.FindAll(hit => hit.target == targets[0]).Count != 1)
            error ??= "la explosión también daña a quien la golpea";
        else if (explosion.Count != 1 || !Same(explosion[0], 43.2f) || reached)
            error ??= $"el de al lado recibe [{ToText(explosion)}] y debería recibir [43.2], y el lejano, nada";
        else if (!ended || marked)
            error ??= !ended ? "sigue en Represalia después de contraatacar" : "el enemigo queda marcado para otro golpe";
        else if (charges != 4 || later != 4 || !Same(damage, 16.8f))
            error ??= $"recupera {charges} cargas (después {later}) y tiene {damage:F1} de daño. Deberían ser 4 y 16,8";
        else if (!safe || !vulnerable)
            error ??= !safe ? "otro golpe la daña justo después de contraatacar" : "sigue sin recibir daño 0,5 s después";

        Report(CaseCaelaCounter, error, "devuelve 378, explota por 43,2, recupera 4 cargas y no deja marca");
    }

    private static IEnumerator TestCaelaMiss()
    {
        EnemyCombat target = SpawnMeleeTargets(new Vector2(5f, 0f))[0];
        yield return new WaitForSeconds(0.2f);

        GiveCharges(5, target);
        player.TryActivate();
        bool refused = Same(player.currentFocus, 300f) && Same(player.ActiveCooldownLeft, 0f);

        GiveCharges(1, target);
        player.TryActivate();
        float focus = player.currentFocus;
        yield return new WaitForSeconds(1.2f);
        int charges = Caela.GetCharges(player);
        string error = null;

        if (!refused)
            error = "se puede usar con 5 cargas";
        else if (!Same(focus, 100f))
            error = $"con 6 cargas deja {focus:F0} de focus y deberían quedar 100";
        else if (charges != 2 || !Same(player.currentFocus, 200f))
            error = $"sin golpes recupera {charges} cargas y queda {player.currentFocus:F0} de focus. Deberían ser 2 y 200";
        else if (!Same(player.caCDmg.Current, 14.4f) || !Same(player.parryMultiplier.Current, 2.75f))
            error = $"acaba con {player.caCDmg.Current:F1} de daño y x{player.parryMultiplier.Current:F2}, y deberían ser 14,4 y x2,75";
        else if (player.GetComponent<PlayerHealth>().IsParrying)
            error = "sigue en Represalia pasado 1 s";

        Report(CaseCaelaMiss, error, "exige 6 cargas, y sin golpes devuelve 2 cargas y 100 de focus");
    }

    /*
     * Para cada personaje: casi se acaba el tiempo, la sala termina, pasan 3 s y aparece otro
     * enemigo. No debe perder nada hasta gastar el segundo y medio que le quedaba.
     */
    private static IEnumerator TestChargePause()
    {
        string error = null;

        foreach (string className in new[] { "Class_Caela", "Class_Levee", "Class_Zhex" })
        {
            PrepareRoomAgain();
            UseClass(className);
            EnemyCombat enemy = SpawnMeleeTargets(new Vector2(6f, 0f))[0];
            float untilLoss = 8f;

            if (className == "Class_Caela")
                GiveCharges(3, enemy);
            else if (className == "Class_Zhex")
                Zhex.GainHunger(player, 50f);
            else
            {
                ((LeveePassive)player.classPassive).Fill(player);
                untilLoss = 6f;
            }

            float full = MeterValue();
            yield return new WaitForSeconds(untilLoss - 1.5f);
            RemoveEnemies();
            RunManager.Instance.Combat.Complete();
            yield return new WaitForSeconds(3f);
            float paused = MeterValue();
            SpawnMeleeTargets(new Vector2(6f, 0f));
            yield return new WaitForSeconds(1f);
            float resumed = MeterValue();
            yield return new WaitForSeconds(0.9f);
            float lost = MeterValue();

            if (full <= 0f)
                error ??= $"{className}: empieza sin cargas";
            else if (!Same(paused, full))
                error ??= $"{className}: con la sala completada baja de {full:F0} a {paused:F0}";
            else if (!Same(resumed, full))
                error ??= $"{className}: al volver a combatir baja antes de tiempo, a {resumed:F0}";
            else if (lost >= full)
                error ??= $"{className}: en combate ya no pierde nada";
        }

        PrepareRoomAgain();
        Report(CaseChargePause, error, "Caela, Levee y Zhex no pierden nada entre combates, y después siguen por donde iban");
    }

    private static float MeterValue() => player.classPassive.GetMeter(player).Value.value;
}
#endif
