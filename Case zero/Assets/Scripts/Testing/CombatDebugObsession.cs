#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/*
 * CombatDebugObsession (TEMPORAL)
 *
 * Pruebas de la Obsesión: seguir o cambiar tras un jefe, sus desventajas, la experiencia y el icono.
 */
public static partial class CombatDebug
{
    private const string CaseObsessionDoor = "Obsesión: seguir o cambiar en la puerta";
    private const string CaseObsessionChoice = "Obsesión: orden de jefes al seguir y al cambiar";
    private const string CaseObsessionHit = "Obsesión: lentitud y Alas rotas";
    private const string CaseObsessionXp = "Obsesión: experiencia extra";
    private const string CaseTorrent = "Obsesión: torrente";
    private const string CaseTorrentRooms = "Obsesión: cuándo caen torrentes";
    private const string CaseObsessionFight = "Obsesión III: combate entero";

    private static List<MenuTest> CreateObsessionTests() => new()
    {
        new MenuTest { name = CaseObsessionDoor, prepare = PrepareObsessionDoor,
            help = "Usa la puerta: prueba Escape y después sigue. Pon el ratón 1 s en el cuadrado rojo y abre la pausa. Sale BIEN al entrar en la sala." },
        new MenuTest { name = CaseObsessionChoice, prepare = PrepareObsessionChoice,
            help = "Automática (10 s): sigue 3 veces y después cambia, pulsando los botones. No toques nada." },
        new MenuTest { name = CaseObsessionHit, prepare = () => PrepareWeapon("Class_Levee", null, TestObsessionHit),
            help = "Automática (11 s): recibe un golpe con cada nivel y mide la velocidad y el dash." },
        new MenuTest { name = CaseObsessionXp, prepare = PrepareObsessionXp,
            help = "Automática: mata al mismo enemigo con cada nivel. 25, 50 y 100 % más." },
        new MenuTest { name = CaseTorrent, prepare = () => PrepareWeapon("Class_Levee", null, TestTorrent),
            help = "Automática (4 s): un torrente encima de ti. Avisa 1 s y quita un 10 % por golpe." },
        new MenuTest { name = CaseTorrentRooms, prepare = () => PrepareWeapon("Class_Levee", null, TestTorrentRooms),
            help = "Automática (14 s): uno cada 2 s a 8 o menos, y ninguno con la sala completada ni en un descanso." },
        new MenuTest { name = CaseObsessionFight, prepare = PrepareObsessionFight,
            help = "Una sala de combate con Obsesión III, en el piso 7, con nivel 21 y 6 objetos. Acaba al completarla. F1 permite rellenar la vida." }
    };

    // =========================
    // SEGUIR O CAMBIAR
    // =========================

    private static void PrepareObsessionDoor()
    {
        PrepareDoorsAt(floorEnds[1]);
        runner.StartCoroutine(TestObsessionDoor());
    }

    private static IEnumerator TestObsessionDoor()
    {
        RunManager run = RunManager.Instance;

        while (!run.IsChangingRoom)
            yield return null;

        while (run.IsChangingRoom)
            yield return null;

        ObsessionHUD hud = Object.FindFirstObjectByType<ObsessionHUD>();
        string error = null;

        if (run.Combat.room is not SORoomRest || run.Floor != 3)
            error = $"la puerta lleva a {run.Combat.room.DisplayName}, en el piso {run.Floor}";
        else if (hud.Number != ObsessionInfo.GetRoman(run.Obsession))
            error = $"el icono dice {hud.Number} y la Obsesión es {run.Obsession}";

        Report(CaseObsessionDoor, error, $"Obsesión {run.Obsession}, en el descanso del piso 3");
    }

    private static void PrepareObsessionChoice()
    {
        PrepareRoom();
        runner.StartCoroutine(TestObsessionChoice());
    }

    // Viene de un descanso: sin quitar su maletín, las puertas no dejarían pasar
    private static void FinishRoomAt(int roomNumber)
    {
        RoomCombat.ClearInteractables();
        RunManager.Instance.Combat.SetRoom(Resources.Load<SORoom>("Rooms/Room_Basic"));
        RunManager.Instance.Combat.HasExtraCase = false;
        SetRoomNumber(roomNumber, false);
        CompleteRoom();
    }

    // Usa la puerta como la usa la tecla, y pulsa los botones de verdad
    private static IEnumerator TestObsessionChoice()
    {
        (int floor, bool stays, int obsession, string boss)[] steps =
        {
            (2, true, 1, "Room_Whus"),
            (4, true, 2, "Room_Rhak"),
            (6, true, 3, "Room_Phel"),
            (4, false, 0, "Room_Nhoi"),
            (6, true, 1, "Room_Whus")
        };
        RunManager run = RunManager.Instance;
        MethodInfo use = typeof(RoomDoor).GetMethod("Interact", BindingFlags.NonPublic | BindingFlags.Instance);
        string error = null;

        foreach (var (floor, stays, obsession, boss) in steps)
        {
            FinishRoomAt(floorEnds[floor - 1]);

            // Las puertas anteriores no desaparecen hasta el final del frame
            yield return null;
            use.Invoke(Object.FindFirstObjectByType<RoomDoor>(), null);

            if (GameMenu.Instance.Current != GameMenu.MenuScreen.FactionChange || run.IsChangingRoom)
            {
                error ??= $"tras el jefe del piso {floor}, la puerta no pregunta";
                break;
            }

            GameMenu.Instance.transform.Find("FactionChange/" + (stays ? "Stay" : "Change")).GetComponent<Button>().onClick.Invoke();

            while (run.IsChangingRoom)
                yield return null;

            if (run.Obsession != obsession)
                error ??= $"tras el piso {floor} queda Obsesión {run.Obsession} y debería ser {obsession}";
            else if (run.GetBossRoom().name != boss)
                error ??= $"con Obsesión {obsession} toca {run.GetBossRoom().name} y debería tocar {boss}";
            else if (run.Combat.room is not SORoomRest)
                error ??= $"el piso {floor + 1} empieza en {run.Combat.room.DisplayName}";
        }

        // En una sala que no es de jefe no pregunta nada
        FinishRoomAt(floorEnds[2]);
        yield return null;
        use.Invoke(Object.FindFirstObjectByType<RoomDoor>(), null);

        if (!run.IsChangingRoom)
            error ??= "también pregunta tras una supervivencia mejorada";

        while (run.IsChangingRoom)
            yield return null;

        PrepareRoomAgain();
        run.SetObsession(0);
        Report(CaseObsessionChoice, error, "Whus, Rhak y Phel al seguir; al cambiar, otra vez Nhoi");
    }

    // =========================
    // DESVENTAJAS
    // =========================

    private static IEnumerator TestObsessionHit()
    {
        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        float normal = player.moveSpeed.Current;
        float distance = movement.dashMultiplier * normal * movement.dashDuration;
        string error = null;

        // Que no quede cooldown de antes
        yield return new WaitForSeconds(1.5f);

        for (int level = 0; level <= 2; level++)
        {
            RunManager.Instance.SetObsession(level);
            MovePlayer(6f, 0f);
            RefillPlayer();
            health.TakeDamage(1f);
            float expected = level > 0 ? normal * 0.7f : normal;

            if (!Same(player.moveSpeed.Current, expected))
                error ??= $"con nivel {level}, tras un golpe vas a {player.moveSpeed.Current:F1} y debería ser {expected:F1}";

            // Pasada la lentitud y aún con las alas rotas
            yield return new WaitForSeconds(0.8f);

            if (!Same(player.moveSpeed.Current, normal))
                error ??= $"con nivel {level}, la lentitud dura más de 0,5 s";

            float part = level >= 2 ? 0.5f : 1f;
            player.currentStamina = 50f;
            Vector2 start = player.transform.position;
            movement.TryDash(Vector2.left);
            float spent = 50f - player.currentStamina;

            while (movement.isDashing)
                yield return null;

            float moved = Vector2.Distance(start, player.transform.position);

            if (!Same(spent, 20f / part))
                error ??= $"con nivel {level}, el dash gasta {spent:F0} y debería gastar {20f / part:F0}";
            else if (Mathf.Abs(moved - (distance * part)) > distance * 0.15f)
                error ??= $"con nivel {level}, el dash recorre {moved:F1} y debería recorrer {distance * part:F1}";

            yield return new WaitForSeconds(1.5f);
        }

        // 3 s desde el golpe
        yield return new WaitForSeconds(0.8f);

        if (movement.HasBrokenWings)
            error ??= "las alas siguen rotas después de 3 s";

        RunManager.Instance.SetObsession(0);
        MovePlayer(0f, 0f);
        RefillPlayer();
        Report(CaseObsessionHit, error, "un 30 % más lento 0,5 s y, con la II, dash de 40 de energía y la mitad de largo");
    }

    private static void PrepareObsessionXp()
    {
        PrepareRoom();
        UseClass("Class_Levee");
        float[] bonus = { 1f, 1.25f, 1.5f, 2f };
        float normal = 0f;
        string error = null;

        for (int level = 0; level <= 3; level++)
        {
            RunManager.Instance.SetObsession(level);
            float gained = KillForXp("Bruiser", true);

            if (level == 0)
                normal = gained;

            if (!Near(gained, normal * bonus[level]))
                error ??= $"con nivel {level} da {gained:F1} y debería dar {normal * bonus[level]:F1}";
        }

        RunManager.Instance.SetObsession(0);
        Report(CaseObsessionXp, error, $"un Bruiser de {normal:F0} da un 25, un 50 y un 100 % más");
    }

    // =========================
    // TORRENTES
    // =========================

    private static IEnumerator TestTorrent()
    {
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        MovePlayer(0f, 0f);
        RefillPlayer();
        float hit = player.maxHP.Current * 0.1f;
        ObsessionTorrent.Create(player.transform.position, health);
        yield return new WaitForSeconds(0.9f);
        string error = LostHealth > 0f ? "daña durante el aviso" : null;
        yield return new WaitForSeconds(0.25f);

        if (Mathf.Abs(LostHealth - hit) > 0.1f)
            error ??= $"el primer golpe quita {LostHealth:F1} y debería quitar {hit:F1}";

        // Sale a tiempo: 1,5 de radio y 0,5 del jugador
        MovePlayer(3f, 0f);
        yield return new WaitForSeconds(0.8f);

        if (LostHealth > hit + 0.1f)
            error ??= "sigue dañando fuera del círculo";

        MovePlayer(0f, 0f);
        yield return new WaitForSeconds(0.2f);

        if (LostHealth < (hit * 2f) - 0.1f)
            error ??= "al volver a entrar ya no daña";

        yield return new WaitForSeconds(1.2f);

        if (Object.FindFirstObjectByType<ObsessionTorrent>() != null)
            error ??= "dura más de 2 s";

        RefillPlayer();
        Report(CaseTorrent, error, $"{hit:F0} por golpe, y solo dentro");
    }

    private static IEnumerator TestTorrentRooms()
    {
        MovePlayer(0f, 0f);
        RunManager.Instance.SetObsession(3);
        HashSet<ObsessionTorrent> seen = new();
        string error = null;
        float end = Time.time + 8.5f;

        while (Time.time < end)
        {
            RefillPlayer();

            foreach (ObsessionTorrent torrent in Object.FindObjectsByType<ObsessionTorrent>(FindObjectsSortMode.None))
                if (seen.Add(torrent) && (Vector2.Distance(torrent.transform.position, player.transform.position) > 8.1f || !Map.IsFree(torrent.transform.position, 0f)))
                    error ??= "uno sale a más de 8, o fuera de la sala";

            yield return null;
        }

        if (seen.Count != 4)
            error ??= $"en 8,5 s salen {seen.Count} y deberían ser 4";

        CompleteRoom();
        yield return null;
        yield return null;

        if (Object.FindFirstObjectByType<ObsessionTorrent>() != null)
            error ??= "al completar la sala no desaparecen";

        yield return new WaitForSeconds(2.3f);

        if (Object.FindFirstObjectByType<ObsessionTorrent>() != null)
            error ??= "caen con la sala completada";

        StartRoom("Room_Rest");
        yield return new WaitForSeconds(2.3f);

        if (Object.FindFirstObjectByType<ObsessionTorrent>() != null)
            error ??= "caen en un descanso";

        RunManager.Instance.SetObsession(0);
        PrepareRoomAgain();
        Report(CaseTorrentRooms, error, "uno cada 2 s, solo con enemigos por derrotar");
    }

    private static void PrepareObsessionFight()
    {
        PrepareBossFight(7, 21, "Room_Basic", 6, 20, 2, 2);
        RunManager.Instance.PlacePlayerAtEntrance();
        RunManager.Instance.SetObsession(3);
        runner.StartCoroutine(TestObsessionFight());
    }

    private static IEnumerator TestObsessionFight()
    {
        while (!RunManager.Instance.Combat.IsCleared)
            yield return null;

        PassCase(CaseObsessionFight, "sala completada con Obsesión III");
    }
}
#endif
