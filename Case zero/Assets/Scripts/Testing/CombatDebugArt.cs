#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/*
 * CombatDebugArt (TEMPORAL)
 *
 * Pruebas del arte. Ningún código sabe si un dibujo queda bien: aquí solo se prepara cada escena, y
 * es Joel quien decide.
 * - Enter: se ve bien. La prueba queda hecha.
 * - Retroceso: verla otra vez.
 *
 * Mientras se mira, la vida del jugador se rellena sola.
 */
public static partial class CombatDebug
{
    private const string CaseArt = "Arte: ";
    private const string ArtKeys = "\n<color=#F2C14E>Enter: se ve bien. Retroceso: repetir.</color>";
    private const float ArtEnemyHealth = 5f;
    private const float ArtTargetHealth = 100000f;

    private static List<MenuTest> CreateArtEnemyTests() => new()
    {
        CreateArtBoss("Nhoi", () => PrepareBoss(5f, boss => ShowBoss(boss, NhoiAI.Pull, NhoiAI.Cage, NhoiAI.Cross, NhoiAI.Fall, NhoiAI.Arc))),
        CreateArtBoss("Whus", () => PrepareBoss(5f, boss => ShowBoss(boss, WhusAI.Blades, WhusAI.Summon, WhusAI.Burst, WhusAI.Beam, WhusAI.Hunt), WhusPath)),
        CreateArtBoss("Rhak", () => PrepareBoss(5f, boss => ShowBoss(boss, RhakAI.Chains, RhakAI.Lasers, RhakAI.Burst, RhakAI.Needles, RhakAI.Spiral), RhakPath)),
        CreateArtBoss("Phel", () => PreparePhel(new Vector2(-5f, -5f), new Vector2(3f, 3f),
            boss => ShowBoss(boss, PhelAI.Judgment, PhelAI.Roots, PhelAI.Antlers, PhelAI.Trees, PhelAI.Charge, PhelAI.Sweep, PhelAI.Waves))),

        CreateArtEnemy("Bruiser", "cómo anda, prepara el golpe y golpea"),
        CreateArtEnemy("Trapper", "cómo anda, prepara el golpe y golpea"),
        CreateArtEnemy("Necromancer", "cómo levanta el báculo al invocar y golpea de cerca"),
        CreateArtEnemy("Squishy", "cómo pliega las alas, embiste y, si falla, cae al suelo"),
        CreateArtEnemy("Shooter", "cómo apunta y dispara, y su flecha"),
        CreateArtEnemy("Abomination", "la embestida y el golpe en área"),
        CreateArtEnemy("Kamikaze", "cómo huye parpadeando, corre hacia ti, se hincha y explota"),
        CreateArtEnemy("FallenGladiator", "la estocada, las tres balas y su flecha"),
        CreateArtEnemy("FallenGuardian", "cómo planta la lanza para proteger y las dos estocadas"),
        CreateArtEnemy("FallenDivinity", "cómo abre los brazos con cada oleada de cuchillas y en el golpe en círculo")
    };

    private static List<MenuTest> CreateArtPlayerTests() => new()
    {
        CreateArtWeapon("Levee, armas base", null,
            "Quieto, corre, haz dash y parry. Golpea y dispara, también andando. Deja que te golpee. El Bruiser casi no muere."),
        CreateArtWeapon("Levee con Claymore", "Claymore",
            "Golpe normal, golpe cargado (mantén el clic derecho, quieto y andando) y parry."),
        CreateArtWeapon("Levee con Katana", "Katana", "Golpe normal, golpe justo después de un dash y parry."),
        CreateArtWeapon("Levee con Magnum", "Magnum",
            "Dispara quieto y andando. La sexta bala es dorada, y después recarga: míralo también quieto y andando."),
        CreateArtWeapon("Levee con fusil automático", "AutoRifle", "Mantén el disparo, quieto y andando, hacia los dos lados."),
        new MenuTest { name = CaseArt + "muerte de Levee", prepare = PrepareArtDeath,
            help = "Pulsa F11 y mira cómo cae. Después vuelve a empezar desde la pantalla de muerte, y responde en la sala." + ArtKeys },

        CreateArtRoom("sala común", PrepareRoom, "Suelo, paredes y antorchas de los 4 lados."),
        CreateArtRoom("sala de las dos L", () => PrepareArtShape("Normal5"), "Los muros, el hueco nuevo de la entrada y las antorchas."),
        CreateArtRoom("sala de Phel", () => PrepareArtShape("Phel"), "La sala grande y sus 4 muros."),
        CreateArtRoom("puertas", PrepareDoors, "Las puertas abiertas, sus textos y las antorchas de al lado."),
        CreateArtRoom("portal de piso", () => PrepareDoorsAt(floorEnds[0]), "El portal al piso siguiente. Puedes cruzarlo y responder después."),
        CreateArtRoom("portales del lobby", PrepareLobby, "La sala del lobby y sus portales.")
    };

    // =========================
    // CREAR LAS PRUEBAS
    // =========================

    private static MenuTest CreateArtBoss(string bossName, Action prepare)
    {
        return new MenuTest { name = CaseArt + bossName, help = "Automática (1 o 2 minutos): anda, lanza todos sus ataques, se aturde en los 4 umbrales y muere. Puedes moverte." + ArtKeys,
            prepare = () =>
            {
                prepare();
                runner.StartCoroutine(KeepPlayerAlive());
            } };
    }

    private static MenuTest CreateArtEnemy(string enemyName, string details)
    {
        return new MenuTest { name = CaseArt + enemyName, prepare = () => PrepareArtFight(enemyName, false),
            help = $"Mira {details}. Después golpéalo y mátalo: también se ven el daño y la muerte. Tiene 5 veces su vida." + ArtKeys };
    }

    private static MenuTest CreateArtWeapon(string testName, string weaponFile, string details)
    {
        return new MenuTest { name = CaseArt + testName, help = details + ArtKeys,
            prepare = () =>
            {
                PrepareArtFight("Bruiser", true);

                if (weaponFile != null)
                    Equip("Evolutions/Weapons_" + weaponFile);
            } };
    }

    private static MenuTest CreateArtRoom(string testName, Action prepare, string details)
    {
        return new MenuTest { name = CaseArt + testName, prepare = prepare, help = details + ArtKeys };
    }

    // =========================
    // PREPARAR LA ESCENA
    // =========================

    private static void PrepareArtFight(string enemyName, bool isTarget)
    {
        PrepareRoom();
        UseClass("Class_Levee");
        GameObject enemy = SpawnEnemy(enemyName);

        if (enemy == null)
            return;

        runner.StartCoroutine(SetArtHealth(enemy.GetComponent<EnemyStats>(), isTarget));
        runner.StartCoroutine(KeepPlayerAlive());
    }

    // Su nivel le pone la vida al empezar: se cambia un momento después
    private static IEnumerator SetArtHealth(EnemyStats stats, bool isTarget)
    {
        yield return new WaitForSeconds(0.3f);

        if (stats == null)
            yield break;

        stats.baseHealth = isTarget ? ArtTargetHealth : stats.baseHealth * ArtEnemyHealth;
        stats.currentHealth = stats.baseHealth;
    }

    private static void PrepareArtShape(string shape)
    {
        PrepareRoom();
        Map.Apply(LoadShape(shape));
        RunManager.Instance.PlacePlayerAtEntrance();
        Physics2D.SyncTransforms();
    }

    private static void PrepareArtDeath()
    {
        PrepareRoom();
        UseClass("Class_Levee");
        runner.StartCoroutine(KeepTestAfterDeath());
    }

    // Volver a empezar recarga la escena, y con ella se olvidaría la prueba
    private static IEnumerator KeepTestAfterDeath()
    {
        PlayerHealth health = player.GetComponent<PlayerHealth>();

        while (!health.IsDead)
            yield return null;

        keepTestOnLoad = true;
    }

    // Hasta la prueba siguiente, que para todas las corrutinas. Con F11 sí muere
    private static IEnumerator KeepPlayerAlive()
    {
        PlayerHealth health = player.GetComponent<PlayerHealth>();

        while (!health.IsDead)
        {
            player.currentHp = player.maxHP.Current;
            yield return null;
        }
    }

    // =========================
    // JEFES
    // =========================

    /*
     * Todo lo que se puede ver de un jefe, en orden. Cada parte espera a que acabe la anterior. Si el
     * jugador lo mata a medias, lo que falta se salta.
     */
    private static IEnumerator ShowBoss(Boss boss, params string[] attacks)
    {
        ShowArtStep("andar");
        yield return WalkBoss(boss, 4f);
        yield return WalkBoss(boss, -4f);

        foreach (string attack in attacks)
        {
            if (!IsBossAlive(boss))
                break;

            ShowArtStep(attack);
            boss.UseAttack(attack);
            yield return WaitUntil(() => IsBossReady(boss), 25f);
            yield return new WaitForSeconds(1f);

            // Lo que haya lanzado o invocado taparía el siguiente
            Boss.ClearLeftovers();

            if (IsBossAlive(boss))
                RemoveSummoned(boss);
        }

        while (IsBossAlive(boss))
        {
            ShowArtStep(boss.Phase < Boss.Gates.Length ? $"umbral {boss.Phase + 1}, aturdido e invulnerable" : "muerte");
            HitBoss(boss, 9999f);
            yield return null;
            yield return WaitUntil(() => IsBossReady(boss), 5f);

            if (IsBossAlive(boss))
                RemoveSummoned(boss);
        }

        yield return new WaitForSeconds(2f);
        RoomCombat.ClearBlocks();
        ShowTestText("Se ha visto todo." + ArtKeys);
    }

    private static bool IsBossAlive(Boss boss) => boss != null && !boss.IsDead;

    // Muerto también vale: así nadie se queda esperándolo
    private static bool IsBossReady(Boss boss)
    {
        return !IsBossAlive(boss) || (!boss.IsAttacking && !boss.IsInvulnerable && !boss.GetComponent<EnemyCombat>().IsParalyzed);
    }

    private static IEnumerator WalkBoss(Boss boss, float distance)
    {
        Vector2 target = boss.transform.position + (Vector3.right * distance);

        for (float t = 0f; t < 1.5f && IsBossAlive(boss); t += Time.deltaTime)
        {
            Map.Walk(boss.transform, target, boss.Stats.CurrentSpeed * Time.deltaTime);
            yield return null;
        }
    }

    private static void ShowArtStep(string step)
    {
        ShowTestText($"Ahora: {step}." + ArtKeys);
    }

    // =========================
    // RESPUESTA
    // =========================

    // La llama Runner en cada frame, con todos los menús cerrados
    private static void UpdateArtTest()
    {
        if (currentTest == null || !currentTest.name.StartsWith(CaseArt) || RunManager.Instance == null || RunManager.Instance.IsChangingRoom)
            return;

        if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame)
        {
            // Lo que quede de la escena cambiaría el texto de BIEN, y podría matar al jugador
            runner.StopAllCoroutines();
            RemoveEnemies();
            Boss.ClearLeftovers();
            PassCase(currentTest.name, "se ve bien");
        }
        else if (Keyboard.current.backspaceKey.wasPressedThisFrame)
            StartTest(currentTest);
    }
}
#endif
