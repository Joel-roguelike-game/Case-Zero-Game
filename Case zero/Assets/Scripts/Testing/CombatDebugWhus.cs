#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * CombatDebugWhus (TEMPORAL)
 *
 * Pruebas de Whus, solo en el editor. Como en las de Nhoi (CombatDebugBoss), el jefe solo
 * hace lo que se le pide y los números esperados están escritos aquí.
 */
public static partial class CombatDebug
{
    private const string CaseWhusFight = "Whus: pelea completa";
    private const string CaseWhusBlades = "Whus: cuchillas que vuelven";
    private const string CaseWhusSummon = "Whus: 4 Necromancers";
    private const string CaseWhusBurst = "Whus: estallido y fuego blanco";
    private const string CaseWhusBeam = "Whus: rayo que gira";
    private const string CaseWhusHunt = "Whus: embestidas seguidas";
    private const string CaseWhusHuntParry = "Whus: parry a las embestidas";
    private const string CaseWhusUnlock = "Whus: ataque del 60 % y base";
    private const string CaseBossOrder = "Jefes: orden por piso";
    private const string CaseDamageInvul = "Invulnerabilidad de 0,5 s tras un golpe";

    private const string WhusPath = "Assets/Prefabs/Enemy/Bosses/Whus.prefab";
    private const float WhusDamage = 25f;
    private const float WhusBeam = 22.5f;
    private const float WhusFire = 15f;

    private static List<MenuTest> CreateWhusTests() => new()
    {
        new MenuTest { name = CaseWhusFight, prepare = () => PrepareBossFight(4, 11, "Room_Whus"),
            help = "Como al final del piso 4: jefe de nivel 11, y tú de nivel 11 con 10 pistas al azar." },
        new MenuTest { name = CaseWhusBlades, prepare = () => PrepareBoss(7f, TestWhusBlades, WhusPath),
            help = "Automática (4 s): no te muevas. 7 cuchillas se abren, se frenan y vuelven." },
        new MenuTest { name = CaseWhusSummon, prepare = () => PrepareBoss(7f, TestWhusSummon, WhusPath),
            help = "Automática (3 s): 2 s quieto y un Necromancer en cada esquina." },
        new MenuTest { name = CaseWhusBurst, prepare = () => PrepareBoss(10f, TestWhusBurst, WhusPath),
            help = "Automática (18 s): no te muevas. Aparece a tu lado, explota y deja un anillo de fuego 12 s." },
        new MenuTest { name = CaseWhusBeam, prepare = () => PrepareBoss(7f, TestWhusBeam, WhusPath),
            help = "Automática (5 s): no te muevas. El rayo te golpea, te sigue y se corta al romper su estabilidad." },
        new MenuTest { name = CaseWhusHunt, prepare = () => PrepareBoss(8f, TestWhusHunt, WhusPath),
            help = "Automática (8 s): no te muevas. De 4 a 6 embestidas, una por segundo." },
        new MenuTest { name = CaseWhusHuntParry, prepare = () => PrepareBoss(8f, TestWhusHuntParry, WhusPath),
            help = "Automática (12 s): no te muevas. 4 parrys lo dejan sin estabilidad y aturdido 3 s." },
        new MenuTest { name = CaseWhusUnlock, prepare = () => PrepareBoss(10f, TestWhusUnlock, WhusPath),
            help = "Automática (7 s): las embestidas solo se pueden usar desde el 60 % de vida." },
        new MenuTest { name = CaseBossOrder, prepare = PrepareBossOrder,
            help = "Automática: Nhoi en el piso 2 y Whus en el 4 y los siguientes." },
        new MenuTest { name = CaseDamageInvul, prepare = PrepareDamageInvul,
            help = "Automática (1 s): un segundo golpe a los 0,3 s no daña, y a los 0,6 s sí." }
    };

    // =========================
    // ATAQUES
    // =========================

    private static IEnumerator TestWhusBlades(Boss boss)
    {
        Vector2 origin = boss.transform.position;
        boss.UseAttack(WhusAI.Blades);
        yield return null;
        int count = FindVolley() != null ? FindVolley().transform.childCount : 0;
        float farthest = 0f;
        float last = 99f;

        for (float t = 0f; t < 3f; t += Time.deltaTime)
        {
            BossVolley volley = FindVolley();

            if (volley != null && volley.transform.childCount > 0)
            {
                last = Vector2.Distance(origin, volley.transform.GetChild(0).position);
                farthest = Mathf.Max(farthest, last);
            }

            yield return null;
        }

        string error = null;

        if (count != 7)
            error = $"aparecen {count} cuchillas y deberían ser 7";
        else if (!Same(LostHealth, WhusDamage))
            error = $"quita {LostHealth:F1} y debería quitar {WhusDamage}";
        else if (farthest < 8f)
            error = $"solo se alejan {farthest:F1}";
        else if (last > 3f)
            error = $"desaparecen a {last:F1} del punto de partida: no han vuelto";
        else if (FindVolley() != null)
            error = "quedan cuchillas después de volver";

        FinishBossTest(boss, CaseWhusBlades, error, $"7 cuchillas, se alejan {farthest:F1} y vuelven");
    }

    private static IEnumerator TestWhusSummon(Boss boss)
    {
        Bounds room = RunManager.Instance.Combat.area.bounds;
        boss.UseAttack(WhusAI.Summon);
        yield return new WaitForSeconds(1.8f);
        int early = EnemyCombat.Alive.Count - 1;
        yield return new WaitForSeconds(0.4f);
        string error = early > 0 ? "aparecen antes de los 2 segundos" : null;

        foreach (EnemyCombat enemy in EnemyCombat.Alive)
        {
            if (enemy.IsBoss)
                continue;

            Vector2 offset = enemy.transform.position - room.center;

            if (enemy.GetComponent<EnemyNecromancerAI>() == null)
                error ??= $"invoca un {enemy.name}";
            else if (room.extents.x - Mathf.Abs(offset.x) > 3f || room.extents.y - Mathf.Abs(offset.y) > 3f)
                error ??= "hay uno lejos de las esquinas";
            else if (enemy.givesRewards)
                error ??= "los invocados dan recompensa";
        }

        if (boss.CanUse(WhusAI.Summon))
            error ??= "puede invocar más con los 4 vivos";

        int count = RemoveSummoned(boss);
        yield return null;

        if (count != 4)
            error ??= $"invoca {count} y deberían ser 4";
        else if (!boss.CanUse(WhusAI.Summon))
            error ??= "no puede volver a invocar cuando ya no quedan";

        FinishBossTest(boss, CaseWhusSummon, error, "uno en cada esquina a los 2 s, y no repite mientras queden");
    }

    private static IEnumerator TestWhusBurst(Boss boss)
    {
        boss.UseAttack(WhusAI.Burst);
        yield return new WaitForSeconds(0.5f);
        float distance = DistanceTo(boss);
        yield return new WaitForSeconds(3.5f);
        float early = LostHealth;
        yield return new WaitForSeconds(0.5f);
        float burst = LostHealth;
        bool hasRing = Object.FindFirstObjectByType<BossFireRing>() != null;

        // Fuera de la invulnerabilidad del golpe, a pisar el fuego
        yield return new WaitForSeconds(0.6f);
        float inside = LostHealth;
        RefillPlayer();
        Vector3 center = boss.transform.position;
        player.transform.position = center + (Vector3.right * 6f);
        yield return new WaitForSeconds(0.2f);
        float fire = LostHealth;
        player.transform.position = center + (Vector3.right * 9f);
        yield return new WaitForSeconds(10f);
        bool stillBurning = Object.FindFirstObjectByType<BossFireRing>() != null;
        yield return new WaitForSeconds(1.5f);
        string error = null;

        // Entre los bordes, 1. Entre los centros, 2,75 en recto y 3,5 en diagonal
        if (distance < 2.7f || distance > 3.6f)
            error = $"aparece a {distance:F2} del jugador, entre centros";
        else if (early > 0f)
            error = $"quita {early:F1} antes de explotar";
        else if (!Same(burst, WhusDamage))
            error = $"la explosión quita {burst:F1} y debería quitar {WhusDamage}";
        else if (!hasRing)
            error = "no deja fuego";
        else if (!Same(inside, WhusDamage))
            error = "el fuego quema dentro del anillo";
        else if (!Same(fire, WhusFire))
            error = $"el fuego quita {fire:F1} y debería quitar {WhusFire}";
        else if (!stillBurning)
            error = "el fuego se apaga antes de 11 s";
        else if (Object.FindFirstObjectByType<BossFireRing>() != null)
            error = "el fuego dura más de 12 s";

        FinishBossTest(boss, CaseWhusBurst, error, $"{WhusDamage} al explotar, {WhusFire} al pisar el fuego, 12 s");
    }

    private static IEnumerator TestWhusBeam(Boss boss)
    {
        EnemyCombat combat = boss.GetComponent<EnemyCombat>();
        boss.UseAttack(WhusAI.Beam);
        yield return new WaitForSeconds(0.9f);
        float early = LostHealth;
        yield return new WaitForSeconds(0.3f);
        float hit = LostHealth;

        // A 90 grados de donde apunta: tarda 1 s en llegar
        player.transform.position = boss.transform.position + (Vector3.up * 7f);
        yield return new WaitForSeconds(0.6f);
        RefillPlayer();
        yield return null;
        float turning = LostHealth;
        yield return new WaitForSeconds(0.7f);
        float reached = LostHealth;

        combat.LoseStability(9999f, player);
        yield return null;
        yield return new WaitForSeconds(0.6f);
        RefillPlayer();
        yield return new WaitForSeconds(0.7f);
        string error = null;

        if (early > 0f)
            error = $"quita {early:F1} antes de cargar 1 s";
        else if (!Same(hit, WhusBeam))
            error = $"quita {hit:F1} y debería quitar {WhusBeam}";
        else if (turning > 0f)
            error = "gira a más de 90 grados por segundo";
        else if (reached <= 0f)
            error = "no alcanza al jugador después de girar";
        else if (LostHealth > 0f)
            error = "sigue después de romper su estabilidad";
        else if (combat.IsParalyzed)
            error = "queda aturdido, y eso solo pasa en las embestidas";

        FinishBossTest(boss, CaseWhusBeam, error, $"{WhusBeam} de daño, 90 grados por segundo y se corta");
    }

    private static IEnumerator TestWhusHunt(Boss boss)
    {
        EnemyCombat combat = boss.GetComponent<EnemyCombat>();
        List<float> times = new();
        string error = null;
        bool wasHidden = false;
        boss.UseAttack(WhusAI.Hunt);

        for (float t = 0f; t < 7.5f; t += Time.deltaTime)
        {
            // Solo se esconde en este ataque
            wasHidden |= combat.IsInvulnerable && !boss.GetComponent<Collider2D>().enabled;

            if (LostHealth > 0f)
            {
                if (!Same(LostHealth, WhusDamage))
                    error ??= $"una embestida quita {LostHealth:F1} y debería quitar {WhusDamage}";

                times.Add(Time.time);
                RefillPlayer();
            }

            yield return null;
        }

        for (int i = 1; i < times.Count; i++)
            if (Mathf.Abs(times[i] - times[i - 1] - 1f) > 0.2f)
                error ??= $"entre dos embestidas pasan {times[i] - times[i - 1]:F2} s y debería ser 1";

        if (times.Count is < 4 or > 6)
            error ??= $"golpea {times.Count} veces y deberían ser de 4 a 6";
        else if (!wasHidden)
            error ??= "no se vuelve invisible";
        else if (combat.IsInvulnerable || !combat.dealsContactDamage)
            error ??= "al terminar sigue oculto o sin daño por contacto";

        FinishBossTest(boss, CaseWhusHunt, error, $"{times.Count} embestidas de {WhusDamage}, una por segundo");
    }

    private static IEnumerator TestWhusHuntParry(Boss boss)
    {
        EnemyCombat combat = boss.GetComponent<EnemyCombat>();
        player.GetComponent<PlayerHealth>().StartParryInvulnerability(20f);
        boss.UseAttack(WhusAI.Hunt);
        float lowest = boss.Stats.currentStability;

        for (float t = 0f; t < 8f && !combat.IsParalyzed; t += Time.deltaTime)
        {
            lowest = Mathf.Min(lowest, boss.Stats.currentStability);
            yield return null;
        }

        bool stunned = combat.IsParalyzed;
        bool visible = boss.GetComponent<SpriteRenderer>().enabled;
        yield return new WaitForSeconds(2.8f);
        bool stillStunned = combat.IsParalyzed;
        yield return new WaitForSeconds(0.4f);
        player.GetComponent<PlayerHealth>().EndParryInvulnerability();
        string error = null;

        if (!stunned)
            error = $"no se queda sin estabilidad: le quedan {boss.Stats.currentStability:F0}";
        else if (!Same(lowest, 50f))
            error = $"antes del último parry tenía {lowest:F0} de estabilidad y deberían ser 50";
        else if (!visible)
            error = "aturdido no se ve";
        else if (!stillStunned || combat.IsParalyzed)
            error = "no queda aturdido 3 segundos";
        else if (LostHealth > 0f)
            error = "daña durante el parry";

        FinishBossTest(boss, CaseWhusHuntParry, error, "4 parrys de 50 y 3 s aturdido");
    }

    private static IEnumerator TestWhusUnlock(Boss boss)
    {
        EnemyStats stats = boss.Stats;
        string error = null;

        if (!Same(stats.baseHealth, 1200f) || !Same(stats.baseDamage, WhusDamage) || !Same(stats.baseStability, 200f))
            error = $"tiene {stats.baseHealth:F0} de vida, {stats.baseDamage:F1} de daño y {stats.baseStability:F0} de firmeza, y deberían ser 1200, 25 y 200";

        for (int gate = 1; gate <= 2; gate++)
        {
            if (boss.CanUse(WhusAI.Hunt))
                error ??= $"puede embestir con {stats.currentHealth:F0} de vida";

            HitBoss(boss, 9999f);
            yield return new WaitForSeconds(2.7f);
            RemoveSummoned(boss);
        }

        if (!boss.CanUse(WhusAI.Hunt))
            error ??= "no puede embestir al 60 % de vida";

        FinishBossTest(boss, CaseWhusUnlock, error, "1200 de vida, 25 de daño, 200 de firmeza y embestidas desde el 60 %");
    }

    // =========================
    // ORDEN E INVULNERABILIDAD
    // =========================

    private static void PrepareBossOrder()
    {
        string[] expected = { "Room_Nhoi", "Room_Whus", "Room_Whus", "Room_Whus" };
        string error = null;

        for (int i = 0; i < expected.Length; i++)
        {
            int floor = (i + 1) * 2;
            SORoomBoss room = RunManager.Instance.GetBossRoom(floor);

            if (room == null || room.name != expected[i])
                error ??= $"en el piso {floor} sale {(room != null ? room.name : "nada")} y debería salir {expected[i]}";
        }

        Report(CaseBossOrder, error, "Nhoi en el 2 y Whus desde el 4");
    }

    private static void PrepareDamageInvul()
    {
        PrepareRoom();
        UseClass("Class_Levee");
        runner.StartCoroutine(TestDamageInvul());
    }

    private static IEnumerator TestDamageInvul()
    {
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        health.TakeDamage(10f);
        yield return new WaitForSeconds(0.3f);
        bool early = health.TakeDamage(10f);
        yield return new WaitForSeconds(0.3f);
        bool late = health.TakeDamage(10f);
        Report(CaseDamageInvul, early ? "a los 0,3 s ya vuelve a recibir daño" : !late ? "a los 0,6 s sigue sin recibir daño" : null, "0,5 s");
    }
}
#endif
