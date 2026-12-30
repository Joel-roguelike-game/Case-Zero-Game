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
    private const string CaseWhusRest = "Whus: pausa quieto entre ataques";
    private const string CaseBossBreak = "Jefes: romper su estabilidad";
    private const string CaseGateAmmo = "Jefes: munición en los umbrales";
    private const string CaseTimedAmmo = "Jefes: caja de munición si te queda poca";
    private const string CaseBossOrder = "Jefes: orden por piso";
    private const string CaseDamageInvul = "Invulnerabilidad de 0,5 s tras un golpe";

    private const string WhusPath = "Assets/Prefabs/Enemy/Bosses/Whus.prefab";
    private const float WhusDamage = 17.5f;
    private const float WhusBeam = 15.75f;
    private const float WhusFire = 10.5f;

    private static List<MenuTest> CreateWhusTests() => new()
    {
        new MenuTest { name = CaseWhusFight, prepare = () => PrepareBossFight(4, 13, "Room_Whus", 6),
            help = "Como al final del piso 4: jefe de nivel 10, y tú de nivel 13 con 12 pistas y 6 objetos al azar." },
        new MenuTest { name = CaseWhusBlades, prepare = () => PrepareBoss(7f, TestWhusBlades, WhusPath),
            help = "Automática (4 s): no te muevas. Tras el destello, 7 cuchillas se abren, se frenan y vuelven." },
        new MenuTest { name = CaseWhusSummon, prepare = () => PrepareBoss(7f, TestWhusSummon, WhusPath),
            help = "Automática (4 s): 2 s quieto y un Necromancer en cada esquina. La espera de 30 s se acorta a 1." },
        new MenuTest { name = CaseWhusBurst, prepare = () => PrepareBoss(10f, TestWhusBurst, WhusPath),
            help = "Automática (17 s): no te muevas. Tras el destello aparece a tu lado, explota y deja un anillo de fuego 12 s." },
        new MenuTest { name = CaseWhusBeam, prepare = () => PrepareBoss(7f, TestWhusBeam, WhusPath),
            help = "Automática (6 s): no te muevas. Tras el destello va al centro; el rayo te golpea, te sigue cada vez más rápido y se corta al romper su estabilidad." },
        new MenuTest { name = CaseWhusHunt, prepare = () => PrepareBoss(8f, TestWhusHunt, WhusPath),
            help = "Automática (8 s): no te muevas. De 4 a 6 embestidas, una por segundo." },
        new MenuTest { name = CaseWhusHuntParry, prepare = () => PrepareBoss(8f, TestWhusHuntParry, WhusPath),
            help = "Automática (12 s): no te muevas. Tras cada parry tarda 1,5 s en embestir. 4 lo dejan sin estabilidad y aturdido 3 s." },
        new MenuTest { name = CaseWhusUnlock, prepare = () => PrepareBoss(10f, TestWhusUnlock, WhusPath),
            help = "Automática (9 s): las embestidas solo se pueden usar desde el 60 % de vida, y con su espera, que aquí se acorta a 2 s." },
        new MenuTest { name = CaseWhusRest, prepare = () => PrepareBoss(7f, TestWhusRest, WhusPath),
            help = "Automática (40 s): ataca solo y tu vida se rellena. Después de cada ataque espera quieto." },
        new MenuTest { name = CaseBossBreak, prepare = () => PrepareBoss(7f, TestBossBreak, WhusPath),
            help = "Automática (4 s): empieza a invocar y se rompe su estabilidad. No invoca, queda aturdido 2 s y el ataque cuenta como usado." },
        new MenuTest { name = CaseGateAmmo, prepare = () => PrepareBoss(10f, TestGateAmmo),
            help = "Automática (6 s): al bajar del 80 % con un 25 % de munición no sale ninguna caja. Al bajar del 60 % con menos, 2 cajas con un 20 a 40 % de la máxima." },
        new MenuTest { name = CaseTimedAmmo, prepare = PrepareTimedAmmo,
            help = "Automática (7 s): sala de Nhoi con 2 s entre cajas, en vez de un minuto. No sale ninguna hasta que te queda menos del 25 % de munición. Cada una lleva un 10 a 25 % de la máxima." },
        new MenuTest { name = CaseBossOrder, prepare = PrepareBossOrder,
            help = "Automática: Nhoi en el piso 2, Whus en el 4 y Rhak en el 6 y el 8." },
        new MenuTest { name = CaseDamageInvul, prepare = PrepareDamageInvul,
            help = "Automática (1 s): un segundo golpe a los 0,3 s no daña, y a los 0,6 s sí." }
    };

    // =========================
    // ATAQUES
    // =========================

    // Con el destello a la vista
    private static bool IsWarning(Boss boss) => boss.TryGetComponent(out AttackFlash flash) && flash.IsPlaying;

    private static IEnumerator TestWhusBlades(Boss boss)
    {
        Vector2 origin = boss.transform.position;
        boss.UseAttack(WhusAI.Blades);
        yield return new WaitForSeconds(0.4f);
        bool warned = IsWarning(boss) && FindVolley() == null;
        yield return new WaitForSeconds(0.2f);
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

        if (!warned)
            error = "no avisa 0,5 s antes de sacar las cuchillas";
        else if (count != 7)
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
        WhusAI whus = (WhusAI)boss;
        float cooldown = whus.summonCooldown;
        whus.summonCooldown = 1f;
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
        yield return new WaitForSeconds(0.7f);
        bool tooSoon = boss.CanUse(WhusAI.Summon);
        yield return new WaitForSeconds(0.6f);

        if (count != 4)
            error ??= $"invoca {count} y deberían ser 4";
        else if (!Same(cooldown, 30f))
            error ??= $"espera {cooldown:F0} s y deberían ser 30";
        else if (tooSoon)
            error ??= "puede volver a invocar antes de que pase la espera";
        else if (!boss.CanUse(WhusAI.Summon))
            error ??= "no puede volver a invocar cuando ha pasado la espera";

        FinishBossTest(boss, CaseWhusSummon, error, "uno en cada esquina a los 2 s, y espera desde que muere el último");
    }

    private static IEnumerator TestWhusBurst(Boss boss)
    {
        Vector3 start = boss.transform.position;
        boss.UseAttack(WhusAI.Burst);
        yield return new WaitForSeconds(0.4f);
        bool warned = IsWarning(boss) && boss.transform.position == start;
        yield return new WaitForSeconds(0.6f);
        float distance = DistanceTo(boss);
        yield return new WaitForSeconds(2f);
        float early = LostHealth;
        yield return new WaitForSeconds(0.5f);
        float burst = LostHealth;
        bool hasRing = Object.FindFirstObjectByType<BossFireRing>() != null;

        // Fuera de la invulnerabilidad del golpe, a pisar el fuego
        yield return new WaitForSeconds(0.6f);
        float inside = LostHealth;
        RefillPlayer();
        Vector3 center = boss.transform.position;
        player.transform.position = center + (Vector3.right * 11f);
        yield return new WaitForSeconds(0.2f);
        float fire = LostHealth;
        player.transform.position = center + (Vector3.right * 14f);
        yield return new WaitForSeconds(10f);
        bool stillBurning = Object.FindFirstObjectByType<BossFireRing>() != null;
        yield return new WaitForSeconds(1.5f);
        string error = null;

        // Entre los bordes, 1. Entre los centros, 2,75 en recto y 3,5 en diagonal
        if (!warned)
            error = "no avisa 0,5 s antes de teletransportarse";
        else if (distance < 2.7f || distance > 3.6f)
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
        Vector3 start = boss.transform.position;
        boss.UseAttack(WhusAI.Beam);
        yield return new WaitForSeconds(0.4f);
        bool warned = IsWarning(boss) && boss.transform.position == start;
        yield return new WaitForSeconds(1.2f);
        float early = LostHealth;
        float offCenter = Vector2.Distance(boss.transform.position, RunManager.Instance.Combat.area.bounds.center);
        yield return new WaitForSeconds(0.4f);
        float hit = LostHealth;

        // A 90 grados de donde apunta. Acelerando de 10 a 90, llega a los 2,7 s de disparar
        player.transform.position = boss.transform.position + (Vector3.up * 7f);
        yield return new WaitForSeconds(1.9f);
        RefillPlayer();
        yield return null;
        float turning = LostHealth;
        yield return new WaitForSeconds(1f);
        float reached = LostHealth;

        combat.LoseStability(9999f, player);
        yield return null;
        bool stunned = combat.IsParalyzed;
        yield return new WaitForSeconds(0.6f);
        RefillPlayer();
        yield return new WaitForSeconds(0.7f);
        string error = null;

        if (!warned)
            error = "no avisa 0,5 s antes de teletransportarse";
        else if (offCenter > 0.1f)
            error = $"dispara a {offCenter:F1} del centro de la sala";
        else if (early > 0f)
            error = $"quita {early:F1} antes de cargar 1 s";
        else if (!Same(hit, WhusBeam))
            error = $"quita {hit:F1} y debería quitar {WhusBeam}";
        else if (turning > 0f)
            error = "gira demasiado rápido al principio";
        else if (reached <= 0f)
            error = "no alcanza al jugador después de girar";
        else if (LostHealth > 0f)
            error = "sigue después de romper su estabilidad";
        else if (!stunned)
            error = "no queda aturdido al romper su estabilidad";

        FinishBossTest(boss, CaseWhusBeam, error, $"{WhusBeam} de daño, desde el centro, acelera y se corta");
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
        float lastParry = -1f;
        string error = null;

        for (float t = 0f; t < 8f && !combat.IsParalyzed; t += Time.deltaTime)
        {
            if (boss.Stats.currentStability < lowest)
            {
                if (lastParry > 0f && Mathf.Abs(Time.time - lastParry - 1.5f) > 0.2f)
                    error ??= $"tras un parry embiste a los {Time.time - lastParry:F2} s y deberían ser 1,5";

                lastParry = Time.time;
                lowest = boss.Stats.currentStability;
            }

            yield return null;
        }

        bool stunned = combat.IsParalyzed;
        bool visible = boss.GetComponent<SpriteRenderer>().enabled;
        yield return new WaitForSeconds(2.8f);
        bool stillStunned = combat.IsParalyzed;
        yield return new WaitForSeconds(0.4f);
        player.GetComponent<PlayerHealth>().EndParryInvulnerability();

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

        FinishBossTest(boss, CaseWhusHuntParry, error, "4 parrys de 50, con 1,5 s entre embestidas, y 3 s aturdido");
    }

    private static IEnumerator TestWhusUnlock(Boss boss)
    {
        EnemyStats stats = boss.Stats;
        string error = null;

        if (!Same(stats.baseHealth, 1100f) || !Same(stats.baseDamage, WhusDamage) || !Same(stats.baseStability, 200f))
            error = $"tiene {stats.baseHealth:F0} de vida, {stats.baseDamage:F1} de daño y {stats.baseStability:F0} de firmeza, y deberían ser 1100, 17,5 y 200";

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

        WhusAI whus = (WhusAI)boss;

        if (!Same(whus.huntCooldown, 30f))
            error ??= $"la espera de las embestidas es de {whus.huntCooldown:F0} s y deberían ser 30";

        whus.huntCooldown = 2f;
        boss.UseAttack(WhusAI.Hunt);
        yield return new WaitForSeconds(1.8f);

        if (boss.CanUse(WhusAI.Hunt))
            error ??= "puede repetir las embestidas antes de que pase la espera";

        yield return new WaitForSeconds(0.4f);

        if (!boss.CanUse(WhusAI.Hunt))
            error ??= "no puede repetir las embestidas cuando ha pasado la espera";

        FinishBossTest(boss, CaseWhusUnlock, error, "1100 de vida, 17,5 de daño, 200 de firmeza y embestidas desde el 60 %, una vez cada 30 s");
    }

    // =========================
    // PAUSA Y MUNICIÓN
    // =========================

    private static IEnumerator TestWhusRest(Boss boss)
    {
        boss.autoAttack = true;
        bool wasAttacking = false;
        float restStart = -1f;
        Vector2 restPosition = Vector2.zero;
        int rests = 0;
        string error = null;

        for (float t = 0f; t < 40f; t += Time.deltaTime)
        {
            player.currentHp = player.maxHP.Current;

            if (wasAttacking && !boss.IsAttacking)
            {
                restStart = Time.time;
                restPosition = boss.transform.position;
            }
            else if (!wasAttacking && boss.IsAttacking && restStart > 0f)
            {
                // Después de 3 ataques, el descanso es de 3 a 5 s
                float seconds = Time.time - restStart;
                rests++;

                if (seconds < 1.95f || seconds > 5.1f)
                    error ??= $"espera {seconds:F1} s después de un ataque";
            }
            else if (!boss.IsAttacking && restStart > 0f && Vector2.Distance(restPosition, boss.transform.position) > 0.01f)
                error ??= "se mueve mientras espera";

            wasAttacking = boss.IsAttacking;
            yield return null;
        }

        if (rests < 3)
            error ??= $"solo descansa {rests} veces en 40 s";

        RemoveSummoned(boss);
        FinishBossTest(boss, CaseWhusRest, error, $"{rests} pausas, siempre quieto");
    }

    private static IEnumerator TestBossBreak(Boss boss)
    {
        EnemyCombat combat = boss.GetComponent<EnemyCombat>();
        ((WhusAI)boss).summonCooldown = 3f;
        boss.UseAttack(WhusAI.Summon);
        yield return new WaitForSeconds(1f);
        combat.LoseStability(9999f, player);
        yield return null;
        bool stopped = combat.IsParalyzed && !boss.IsAttacking;
        bool reusable = boss.CanUse(WhusAI.Summon);
        yield return new WaitForSeconds(1.7f);
        bool stillStunned = combat.IsParalyzed;
        yield return new WaitForSeconds(0.5f);
        string error = null;

        if (!stopped)
            error = "no pierde el ataque o no queda aturdido";
        else if (!stillStunned || combat.IsParalyzed || !boss.enabled)
            error = "no queda aturdido 2 segundos";
        else if (EnemyCombat.Alive.Count > 1)
            error = "invoca aunque se haya interrumpido";
        else if (reusable)
            error = "el ataque interrumpido no cuenta como usado";

        yield return new WaitForSeconds(0.3f);

        if (!boss.CanUse(WhusAI.Summon))
            error ??= "no puede volver a usarlo cuando ha pasado la espera";

        RemoveSummoned(boss);
        FinishBossTest(boss, CaseBossBreak, error, "pierde el ataque, que cuenta como usado, y queda aturdido 2 s");
    }

    private static IEnumerator TestGateAmmo(Boss boss)
    {
        // Justo un 25 % no es poca
        int low = player.weaponRanged.maxAmmo / 4;
        player.currentAmmo = low;
        HitBoss(boss, 9999f);
        yield return null;
        int early = Object.FindObjectsByType<BreakableBlock>(FindObjectsSortMode.None).Length;
        yield return new WaitForSeconds(2.7f);

        player.currentAmmo = low - 1;
        HitBoss(boss, 9999f);
        yield return null;
        BreakableBlock[] blocks = Object.FindObjectsByType<BreakableBlock>(FindObjectsSortMode.None);
        string error = early != 0 ? $"con un 25 % de munición aparecen {early} cajas" : blocks.Length != 2 ? $"aparecen {blocks.Length} cajas y deberían ser 2" : null;

        foreach (BreakableBlock block in blocks)
            block.Break(player, AttackType.Melee);

        // Lejos del jugador: siguen en el suelo
        int ammo = 0;

        foreach (AmmoPickup pickup in Object.FindObjectsByType<AmmoPickup>(FindObjectsSortMode.None))
            ammo += pickup.Amount;

        float part = (float)ammo / player.weaponRanged.maxAmmo;

        if (part < 0.19f || part > 0.41f)
            error ??= $"llevan un {part * 100f:F0} % de la munición máxima";
        else if (Object.FindFirstObjectByType<GoldPickup>() != null)
            error ??= "llevan oro";

        yield return new WaitForSeconds(2.7f);
        RemoveSummoned(boss);
        FinishBossTest(boss, CaseGateAmmo, error, $"2 cajas con un {part * 100f:F0} % entre las dos");
    }

    private static void PrepareTimedAmmo()
    {
        PrepareRoom();
        runner.StartCoroutine(TestTimedAmmo());
    }

    private static IEnumerator TestTimedAmmo()
    {
        // Copia: el original es un asset, y los cambios se quedarían guardados
        SORoomBoss original = Resources.Load<SORoomBoss>("Rooms/Room_Nhoi");
        SORoomBoss copy = Object.Instantiate(original);
        copy.hasBlocks = false;
        copy.ammoInterval = 2f;
        RunManager.Instance.Combat.room = copy;
        RestartRoom();

        int maxAmmo = player.weaponRanged.maxAmmo;
        int early = 0;

        // Con munición de sobra hasta los 3,5 s. Después, una caja al momento y otra 2 s más tarde
        for (float t = 0f; t < 6.5f; t += Time.deltaTime)
        {
            player.currentHp = player.maxHP.Current;
            player.currentAmmo = t < 3.5f ? maxAmmo : maxAmmo / 10;

            if (t < 3.5f)
                early = Object.FindObjectsByType<BreakableBlock>(FindObjectsSortMode.None).Length;

            yield return null;
        }

        BreakableBlock[] blocks = Object.FindObjectsByType<BreakableBlock>(FindObjectsSortMode.None);
        int count = blocks.Length;
        string error = !Same(original.ammoInterval, 60f) ? $"la sala espera {original.ammoInterval:F0} s y deberían ser 60" : early != 0 ? $"con la munición llena salen {early}" : count != 2 ? $"a los 3 s de quedarse sin munición hay {count} cajas y deberían ser 2" : null;

        foreach (BreakableBlock block in blocks)
            block.Break(player, AttackType.Melee);

        foreach (AmmoPickup pickup in Object.FindObjectsByType<AmmoPickup>(FindObjectsSortMode.None))
        {
            float part = (float)pickup.Amount / player.weaponRanged.maxAmmo;

            if (part < 0.09f || part > 0.26f)
                error ??= $"una lleva un {part * 100f:F0} % de la munición máxima";
        }

        // Otra prueba no debe empezar con la copia
        StopRoom();
        RunManager.Instance.Combat.room = Resources.Load<SORoom>("Rooms/Room_Basic");
        RemoveEnemies();
        Report(CaseTimedAmmo, error, "solo con menos del 25 % de munición, y con un 10 a 25 %");
    }

    // =========================
    // ORDEN E INVULNERABILIDAD
    // =========================

    private static void PrepareBossOrder()
    {
        string[] expected = { "Room_Nhoi", "Room_Whus", "Room_Rhak", "Room_Phel" };
        string error = null;

        for (int i = 0; i < expected.Length; i++)
        {
            int floor = (i + 1) * 2;

            // Siguiendo siempre contra la misma facción
            RunManager.Instance.SetObsession(i);
            SORoomBoss room = RunManager.Instance.GetBossRoom();

            if (room == null || room.name != expected[i])
                error ??= $"en el piso {floor} sale {(room != null ? room.name : "nada")} y debería salir {expected[i]}";
        }

        RunManager.Instance.SetObsession(0);
        Report(CaseBossOrder, error, "Nhoi en el 2, Whus en el 4, Rhak en el 6 y Phel en el 8");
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
