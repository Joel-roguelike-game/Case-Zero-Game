#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

/*
 * CombatDebugRooms (TEMPORAL)
 *
 * Pruebas de las formas de las salas, los grupos de enemigos, el maletín delante de las puertas y
 * la escena del crimen.
 */
public static partial class CombatDebug
{
    private const string CaseRoomShapes = "Salas: formas, sitios libres y escena al 70 %";
    private const string CaseGroups = "Salas: grupos, oleadas y cantidades";
    private const string CaseCaseFirst = "Salas: el maletín antes que las puertas";
    private const string CaseCrimeSleep = "Escena del crimen al 70 %: dormidos y despertar";
    private const string CaseCrimeDark = "Escena del crimen: oscuridad";
    private const string CaseSleepShared = "Escena del crimen: el daño repartido no despierta";
    private const string CaseCrime = "Escena del crimen al 70 %, forma ";
    private const string CaseShapeFight = "Combate en la sala ";

    // Con => y no con =: el menú las usa al crearse, y las variables estáticas de este archivo podrían
    // no tener valor todavía
    private static string[] normalShapes => new[] { "Base", "Normal2", "Normal3", "Normal4", "Normal5" };
    private static string[] largeShapes => new[] { "Large1", "Large2", "Large3" };
    private static string[] crimeShapes => new[] { "Crime1", "Crime2" };

    // Los de la última escena del crimen, por grupos
    private static List<List<EnemyCombat>> crimeGroups;
    private static string crimeError;

    private static List<MenuTest> CreateShapeTests()
    {
        List<MenuTest> tests = new()
        {
            new MenuTest { name = CaseRoomShapes, prepare = () => PrepareShapeTest(TestRoomShapes),
                help = "Automática (10 s): en las 10 formas se llega a todas las cajas, nada sale encima de un muro, y en las grandes el Necromancer sale fuera de la cámara." },
            new MenuTest { name = CaseGroups, prepare = () => PrepareShapeTest(TestGroups),
                help = "Automática: reparte enemigos en 2 o 3 oleadas, 3 o 4 con maletín, y sortea 24000 grupos. Uno de cada 4 lleva Abomination, Necromancer o Kamikaze." },
            new MenuTest { name = CaseCaseFirst, prepare = () => PrepareShapeTest(TestCaseFirst),
                help = "Automática (3 s): con el maletín cerrado la puerta no deja pasar. Al abrirlo, sí." },
            new MenuTest { name = CaseCrimeDark, prepare = () => PrepareShapeTest(TestCrimeDark),
                help = "Automática (1 s): se oculta a los enemigos a más de 8, se ve a los que se acercan y todo vuelve al terminar." },
            new MenuTest { name = CaseCrimeSleep, prepare = () => PrepareShapeTest(TestCrimeSleep),
                help = "Automática (8 s): 25 dormidos. Despierta un grupo por daño, otro por una muerte y otro por verte. Los muros tapan." },
            new MenuTest { name = CaseSleepShared, prepare = () => PrepareWeapon("Class_Levee", null, TestSleepShared),
                help = "Automática (3 s): ni la activa ni la pasiva de Levee, ni una explosión, ni un salto alcanzan a los dormidos. Un golpe directo sí los despierta." }
        };

        for (int i = 0; i < crimeShapes.Length; i++)
        {
            string shape = crimeShapes[i];
            string test = CaseCrime + (i + 1);
            tests.Add(new MenuTest { name = test, prepare = () => PrepareShapeFight("Room_CrimeScene", shape, test),
                help = "Mátalos a todos, grupo a grupo. Al final sale el maletín delante de las puertas." });
        }

        foreach (string shape in normalShapes.Skip(1).Concat(largeShapes))
        {
            bool isLarge = largeShapes.Contains(shape);
            string test = CaseShapeFight + shape;
            tests.Add(new MenuTest { name = test, prepare = () => PrepareShapeFight("Room_Basic", shape, test, isLarge),
                help = $"Un combate entero en esta sala{(isLarge ? ", con maletín" : "")}. Mira que los enemigos no se queden atascados. F1 permite rellenar la vida." });
        }

        return tests;
    }

    // =========================
    // AYUDAS
    // =========================

    private static SORoomLayout LoadShape(string shape) => Resources.Load<SORoomLayout>("Layouts/Layout_" + shape);

    private static void PrepareShapeTest(System.Func<IEnumerator> test)
    {
        PrepareRoom();
        runner.StartCoroutine(test());
    }

    // Empieza una sala con una forma concreta, en lugar de una al azar
    private static void StartShape(string roomName, string shape)
    {
        RunManager.Instance.Combat.SetRoom(Resources.Load<SORoom>("Rooms/" + roomName));
        Map.Apply(LoadShape(shape));
        RunManager.Instance.PlacePlayerAtEntrance();
        Physics2D.SyncTransforms();
        RestartRoom();
    }

    private static void PrepareShapeFight(string roomName, string shape, string test, bool hasCase = false)
    {
        PrepareRoom();
        RunManager.Instance.Combat.HasExtraCase = hasCase;
        StartShape(roomName, shape);
        runner.StartCoroutine(WatchShapeFight(test));
    }

    // Hasta que se complete jugándola: ningún enemigo puede pisar un muro
    private static IEnumerator WatchShapeFight(string test)
    {
        RoomCombat room = RunManager.Instance.Combat;
        bool failed = false;

        while (!room.IsCleared)
        {
            foreach (EnemyCombat enemy in EnemyCombat.Alive)
                if (!failed && IsInWall(enemy.transform))
                {
                    failed = true;
                    Fail($"{test}: {enemy.name} pisa un muro");
                }

            yield return null;
        }

        if (!failed)
            PassCase(test, "completada, y ninguno ha pisado un muro");
    }

    // Al terminar una prueba automática vuelve la sala común
    private static void LeaveShape()
    {
        PrepareRoomAgain();
        RunManager.Instance.Combat.SetRoom(Resources.Load<SORoom>("Rooms/Room_Basic"));
        Map.Apply(null);
        MovePlayer(0f, 0f);
    }

    // Va de esquina en esquina, como un enemigo de ese tamaño. false si no llega
    private static bool CanWalk(Vector2 from, Vector2 to, float half)
    {
        Vector2 end = Map.PushOut(to, half);

        for (int i = 0; i < 40; i++)
        {
            if (Vector2.Distance(from, end) < 0.05f)
                return true;

            Vector2 next = Map.GetNextPoint(from, end, half);

            // Sin camino, devuelve el final aunque haya un muro en medio
            if (Map.GetFreeDistance(from, (next - from).normalized, Vector2.Distance(from, next), half - 0.05f) < Vector2.Distance(from, next) - 0.05f)
                return false;

            from = next;
        }

        return false;
    }

    // =========================
    // PRUEBAS
    // =========================

    private static IEnumerator TestRoomShapes()
    {
        const float abominationHalf = 1.25f;
        GameObject necromancer = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(EnemyFolder + "Necromancer.prefab");
        RoomCombat room = RunManager.Instance.Combat;
        string error = null;
        yield return null;

        // Con las puertas del piso 2, que son las de una sala normal
        SetRoomNumber(7, false);

        foreach (string shape in normalShapes.Concat(largeShapes).Concat(crimeShapes))
        {
            SORoomLayout layout = LoadShape(shape);

            if (layout == null)
            {
                error ??= $"no se encuentra {shape}";
                continue;
            }

            Map.Apply(layout);
            RunManager.Instance.PlacePlayerAtEntrance();
            Physics2D.SyncTransforms();
            Vector2 entrance = player.transform.position;

            if (Vector2.Distance(room.area.bounds.size, layout.size) > 0.05f)
                error ??= $"{shape} mide {room.area.bounds.size.x:F1} x {room.area.bounds.size.y:F1}";

            if (Map.Overlaps(entrance, 0.6f))
                error ??= $"{shape}: hay un muro en la entrada";

            Vector2 start = Map.PushOut(room.ClampInside(entrance, abominationHalf), abominationHalf);

            foreach (Vector2 box in room.GetMarkedBlocks())
                if (!CanWalk(start, box, abominationHalf))
                    error ??= $"{shape}: no se llega a la caja de {box}";

            Vector2 place = room.GetCasePosition();
            float drop = room.area.bounds.max.y - place.y;

            if (drop < 3f || drop > 9.1f || Map.Obstacles.Any(wall => wall.Overlaps(Briefcase.GetArea(place))))
                error ??= $"{shape}: el maletín saldría en {place}";

            for (int i = 0; i < 100; i++)
                if (Map.Overlaps(room.FindPosition(new List<Vector2>()), 1.7f))
                    error ??= $"{shape}: un enemigo aparecería encima de un muro";

            for (int i = 0; i < 5; i++)
            {
                RoomCombat.ClearBlocks();
                room.SpawnBlocks(layout.boxes.Count > 8 ? 8 : layout.boxes.Count);

                if (blocksFailed)
                    error ??= $"{shape}: hay cajas mal colocadas";

                yield return null;
            }

            // En las grandes siempre hay sitio fuera de la cámara
            if (largeShapes.Contains(shape))
                for (int i = 0; i < 50; i++)
                    if (RoomCombat.IsOnCamera(room.FindPosition(necromancer, new List<Vector2>()), 0.6f))
                        error ??= $"{shape}: un Necromancer aparecería a la vista";

            RoomCombat.ClearBlocks();
            CompleteRoom();

            if (doorsFailed)
                error ??= $"{shape}: las puertas están mal";

            // Las de la forma anterior no desaparecen hasta el final del frame
            yield return null;

            foreach (Interactable item in Interactable.All)
                if (item is RoomDoor door && Map.Overlaps(new Vector2(door.transform.position.x, room.area.bounds.max.y - 1f), 0.9f))
                    error ??= $"{shape}: hay un muro delante de una puerta";
        }

        LeaveShape();
        Report(CaseRoomShapes, error, "10 formas, con todo a mano y nada encima de un muro");
    }

    /*
     * Ninguna oleada baja de 3 ni pasa de 10, o de 13 con maletín.
     */
    private static string CheckWaveShapes()
    {
        SORoomWaves room = Resources.Load<SORoomWaves>("Rooms/Room_Basic");

        if (room.shapes.Count != 3 || room.upgradedShapes.Count != 3)
            return $"hay {room.shapes.Count} y {room.upgradedShapes.Count} formas de repartir, y deberían ser 3 y 3";

        foreach (bool hasCase in new[] { false, true })
        {
            Vector2Int range = hasCase ? room.upgradedCount : room.enemyCount;

            foreach (SORoomWaves.Shape shape in hasCase ? room.upgradedShapes : room.shapes)
                for (int total = range.x; total <= range.y; total++)
                {
                    List<int> sizes = SORoomWaves.Split(total, shape.weights);

                    if (sizes.Sum() != total || (hasCase ? sizes.Count is not (3 or 4) : sizes.Count is not (2 or 3)) || sizes.Min() < 3 || sizes.Max() > (hasCase ? 13 : 10))
                        return $"{shape.name}: {total} queda en {string.Join(", ", sizes)}";
                }
        }

        return null;
    }

    /*
     * Desde el piso 4, ninguna oleada de combate lleva a todos del mismo coste, con cualquier
     * Obsesión. En el 3 todavía puede pasar.
     */
    private static string FindMixedWaveError()
    {
        RunManager run = RunManager.Instance;
        int equalBefore = 0;
        string error = null;

        for (int obsession = 0; obsession <= 3; obsession++)
        {
            run.SetObsession(obsession);

            for (int size = 3; size <= 13; size++)
                for (int i = 0; i < 300; i++)
                {
                    SetRoomNumber(floorEnds[2]);
                    equalBefore += HasOneCost(SOEnemyGroups.Current.PickWave(size)) ? 1 : 0;

                    SetRoomNumber(floorEnds[2] + 1);
                    List<GameObject> wave = SOEnemyGroups.Current.PickWave(size);

                    if (HasOneCost(wave) || GetSize(wave) != size)
                        error ??= $"en el piso 4, una oleada de {size} lleva {string.Join(", ", wave.Select(prefab => prefab.name))}";
                }
        }

        run.SetObsession(0);
        SetRoomNumber(1);
        return error ?? (equalBefore == 0 ? "en el piso 3 también se mezclan siempre" : null);
    }

    private static bool HasOneCost(List<GameObject> wave) => wave.Select(SOEnemyGroups.GetCost).Distinct().Count() < 2;

    private static IEnumerator TestGroups()
    {
        const int rolls = 2000;
        string error = null;

        for (int total = 12; total <= 30; total++)
            for (int parts = 4; parts <= 9; parts++)
            {
                List<int> sizes = SOEnemyGroups.Split(total, parts);

                if (sizes.Sum() != total || sizes.Min() < 2 || sizes.Max() - sizes.Min() > 1 || sizes.Count != Mathf.Min(parts, total / 2))
                    error ??= $"{total} entre {parts} queda en {string.Join(", ", sizes)}";
            }

        error ??= CheckWaveShapes();

        // Con más de 6 se juntan varios grupos
        for (int size = 2; size <= 13; size++)
        {
            int heavy = 0;

            for (int i = 0; i < rolls; i++)
            {
                List<GameObject> group = SOEnemyGroups.Current.Pick(size);

                if (GetSize(group) != size)
                    error ??= $"un grupo de {size} cuenta como {GetSize(group)}: {string.Join(", ", group.Select(prefab => prefab.name))}";

                if (size <= 6 && group.Count(prefab => prefab.name == "Squishy") > 3)
                    error ??= $"un grupo de {size} lleva más de 3 Squishies";

                if (group.Count < size)
                    heavy++;
            }

            float percent = heavy * 100f / rolls;

            // 25 %, con margen por el azar
            if (size <= 6 && Mathf.Abs(percent - 25f) > 4f)
                error ??= $"el {percent:F1} % de los grupos de {size} son pesados y debería ser el 25";
        }

        error ??= FindMixedWaveError();

        foreach (string roomName in new[] { "Room_Survival", "Room_SurvivalPlus" })
        {
            SORoomSurvival room = Resources.Load<SORoomSurvival>("Rooms/" + roomName);
            Vector2Int expected = roomName == "Room_Survival" ? new Vector2Int(12, 20) : new Vector2Int(22, 30);

            if (room.enemyCount != expected)
                error ??= $"{roomName} tiene de {room.enemyCount.x} a {room.enemyCount.y} enemigos";

            foreach (SORoomSurvival.Option option in room.options)
                if (room.GetGroupCount(option) < 4)
                    error ??= $"{roomName}: en {option.duration:F0} s solo caben {room.GetGroupCount(option)} grupos";
        }

        Report(CaseGroups, error, "todos cuentan lo que deben, uno de cada 4 es pesado y, desde el piso 4, las oleadas mezclan costes");
        yield break;
    }

    // La puerta se usa como la usa la tecla. Al final se cambia de sala de verdad
    private static IEnumerator TestCaseFirst()
    {
        RoomCombat room = RunManager.Instance.Combat;
        yield return null;
        SetRoomNumber(2, false);
        room.HasExtraCase = true;
        Map.Apply(LoadShape("Large2"));
        RunManager.Instance.PlacePlayerAtEntrance();
        CompleteRoom();
        yield return null;

        MethodInfo use = typeof(RoomDoor).GetMethod("Interact", BindingFlags.NonPublic | BindingFlags.Instance);
        RoomDoor door = Object.FindFirstObjectByType<RoomDoor>();
        Briefcase briefcase = Object.FindFirstObjectByType<Briefcase>();
        string error = door == null ? "no hay puertas" : briefcase == null ? "no hay maletín" : null;

        if (error == null)
        {
            use.Invoke(door, null);

            if (RunManager.Instance.IsChangingRoom)
                error = "la puerta deja pasar con el maletín cerrado";
            else
            {
                yield return new WaitForSeconds(1f);
                briefcase.Open();
                use.Invoke(door, null);

                if (!RunManager.Instance.IsChangingRoom)
                    error = "la puerta no deja pasar con el maletín abierto";
            }
        }

        while (RunManager.Instance.IsChangingRoom)
            yield return null;

        LeaveShape();
        Report(CaseCaseFirst, error, "cerrado no deja pasar, y abierto sí");
    }

    // =========================
    // ESCENA DEL CRIMEN
    // =========================

    private static void CheckCrimeScene(RoomCombat room, List<List<EnemyCombat>> groups)
    {
        // Los Necromancer no duermen
        crimeGroups = groups.ConvertAll(group => group.FindAll(enemy => enemy.name != "Necromancer"));
        crimeError = null;
        KnowAllEnemies();
        int size = 0;

        foreach (EnemyCombat enemy in groups.SelectMany(group => group))
        {
            size += GetExpectedCost(enemy.name);

            bool isAwake = enemy.name == "Necromancer";

            if (enemy.IsAsleep == isAwake || enemy.IsActing != isAwake)
                crimeError ??= $"{enemy.name} empieza {(enemy.IsAsleep ? "dormido" : "despierto")}";

            if (!Map.IsFree(enemy.transform.position, RoomMap.GetHalf(enemy.transform)))
                crimeError ??= $"{enemy.name} está encima de un muro, en {(Vector2)enemy.transform.position}";

            if (room.GetMarkedBlocks().Exists(box => Vector2.Distance(box, enemy.transform.position) < 1f))
                crimeError ??= $"{enemy.name} está encima del sitio de una caja";
        }

        if (size != 25)
            crimeError ??= $"hay {size} enemigos y deberían ser 25";

        if (crimeError != null)
            Fail($"Escena del crimen: {crimeError}");
        else
            Info($"Escena del crimen: {groups.Count} grupos, {EnemyCombat.Alive.Count} enemigos que cuentan como 25");
    }

    // Cuántos hay vivos y despiertos en ese grupo
    private static int CountAwake(int group) => crimeGroups[group].Count(enemy => EnemyCombat.Alive.Contains(enemy) && !enemy.IsAsleep);
    private static int CountAlive(int group) => crimeGroups[group].Count(enemy => EnemyCombat.Alive.Contains(enemy));

    private static IEnumerator TestCrimeSleep()
    {
        string error = null;
        yield return null;

        // La segunda solo se mira al entrar
        foreach (string shape in crimeShapes.Reverse())
        {
            RemoveEnemies();
            yield return null;

            // Sin Necromancer: sus invocados cambiarían las cuentas. Casi la mitad de las veces sale alguno
            for (int i = 0; i < 30; i++)
            {
                StartShape("Room_CrimeScene", shape);
                error ??= crimeError;

                if (EnemyCombat.Alive.All(enemy => enemy.name != "Necromancer"))
                    break;

                RemoveEnemies();
                yield return null;
            }

            List<Vector3> places = EnemyCombat.Alive.Select(enemy => enemy.transform.position).ToList();
            yield return new WaitForSeconds(1f);

            if (EnemyCombat.AwakeCount > 0)
                error ??= $"{shape}: despiertan {EnemyCombat.AwakeCount} al entrar";

            if (EnemyCombat.Alive.Any(enemy => places.Min(place => Vector2.Distance(place, enemy.transform.position)) > 0.01f))
                error ??= $"{shape}: uno se mueve dormido";
        }

        // En la primera: 0 a 2, a la izquierda; 3 a 5, a la derecha; 6 y 7, abajo. Primero, por daño
        crimeGroups[0][0].GetComponent<EnemyStats>().currentHealth -= 1f;
        yield return new WaitForSeconds(0.3f);

        if (CountAwake(0) != crimeGroups[0].Count || EnemyCombat.AwakeCount != CountAwake(0))
            error ??= $"al herir a uno despiertan {CountAwake(0)} de su grupo y {EnemyCombat.AwakeCount} en total";
        else if (crimeGroups[0].Exists(enemy => !enemy.IsActing))
            error ??= "uno despierta y no se mueve";

        // Morir de un golpe avisa a los demás. Un grupo puede ser solo un Abomination
        crimeGroups[5][0].health.Kill();
        yield return null;

        if (CountAwake(5) != CountAlive(5) || CountAlive(5) != crimeGroups[5].Count - 1)
            error ??= $"al morir uno despiertan {CountAwake(5)} de los {CountAlive(5)} que quedan";

        foreach (EnemyCombat enemy in crimeGroups[0].Concat(crimeGroups[5]))
            if (enemy != null)
                enemy.gameObject.SetActive(false);

        // Al otro lado del muro, a menos de 9. Después, a la vista
        MovePlayer(-3f, 2f);
        yield return new WaitForSeconds(0.3f);

        if (EnemyCombat.AwakeCount > 0)
            error ??= "despiertan a través de un muro";

        MovePlayer(-13.3f, 2f);
        yield return new WaitForSeconds(0.3f);

        if (CountAwake(2) != crimeGroups[2].Count)
            error ??= $"a la vista despiertan {CountAwake(2)} de {crimeGroups[2].Count}";
        else if (CountAwake(1) + CountAwake(4) + CountAwake(6) + CountAwake(7) > 0)
            error ??= "despierta también un grupo que no te ve";

        LeaveShape();
        Report(CaseCrimeSleep, error, "despiertan por grupos, y los muros tapan");
    }

    // Se oculta a los de lejos, a todos se les ve al acercarse, y al terminar no queda rastro
    private static IEnumerator TestCrimeDark()
    {
        string error = null;
        RemoveEnemies();
        yield return null;
        StartShape("Room_CrimeScene", crimeShapes[0]);
        yield return null;
        yield return new WaitForEndOfFrame();
        int hidden = EnemyCombat.Alive.Count(IsHidden);
        error ??= CheckDark("al entrar");

        if (hidden == 0)
            error ??= "al entrar se ve a todos";

        // A 7 y a 11 del jugador
        List<EnemyCombat> moved = EnemyCombat.Alive.Take(2).ToList();
        moved[0].transform.position = player.transform.position + (Vector3.up * 7f);
        moved[1].transform.position = player.transform.position + (Vector3.up * 11f);
        yield return null;
        yield return new WaitForEndOfFrame();
        error ??= CheckDark("al moverlos");

        if (IsHidden(moved[0]) || !IsHidden(moved[1]))
            error ??= $"a 7 está {(IsHidden(moved[0]) ? "oculto" : "a la vista")} y a 11, {(IsHidden(moved[1]) ? "oculto" : "a la vista")}";

        // Salir de la sala con todos vivos
        RunManager.Instance.Combat.SetRoom(Resources.Load<SORoom>("Rooms/Room_Basic"));
        yield return null;
        yield return new WaitForEndOfFrame();

        if (EnemyCombat.Alive.Any(IsHidden) || Object.FindFirstObjectByType<CrimeDarkness>() != null)
            error ??= "la oscuridad sigue al salir de la sala";

        LeaveShape();
        Report(CaseCrimeDark, error, $"{hidden} ocultos al entrar, y se ven a 8 o menos");
    }

    private static bool IsHidden(EnemyCombat enemy) => enemy.GetComponent<SpriteRenderer>().forceRenderingOff;

    private static string CheckDark(string moment)
    {
        foreach (EnemyCombat enemy in EnemyCombat.Alive)
        {
            float distance = Vector2.Distance(enemy.transform.position, player.transform.position) - RoomMap.GetHalf(enemy.transform);

            // En el límite puede haberse movido en este mismo frame
            if (Mathf.Abs(distance - 8f) > 0.5f && IsHidden(enemy) != distance > 8f)
                return $"{moment}, {enemy.name} está a {distance:F1} y {(IsHidden(enemy) ? "no " : "")}se ve";
        }

        return null;
    }

    private static int CountHits(EnemyCombat enemy) => weaponHits.Count(hit => hit.target == enemy);

    /*
     * Siempre hay otro despierto al lado, que sí debe recibirlo: si no, la prueba saldría bien aunque
     * el daño no se repartiera.
     */
    private static IEnumerator TestSleepShared()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(Vector2.right * 4f, new Vector2(4f, -6f), new Vector2(4f, 6f));
        yield return null;
        player.TryActivate();
        EnemyCombat marked = ((LeveeActive)player.classActive).GetTarget(player);

        if (marked == null)
        {
            RemoveEnemies();
            Report(CaseSleepShared, "la activa no marca a nadie", "");
            yield break;
        }

        // Marca al más cercano al cursor, que puede ser cualquiera: se duerme a otro después. Sin
        // EnemySleep, porque a esta distancia despertaría al verte
        targets.Remove(marked);
        EnemyCombat awake = targets[0];
        EnemyCombat asleep = targets[1];
        asleep.IsAsleep = true;

        weaponHits.Clear();
        HitRanged(marked);
        string error = CountHits(awake) != 1 || CountHits(asleep) != 0
            ? $"la activa de Levee daña {CountHits(awake)} veces al despierto y {CountHits(asleep)} al dormido" : null;

        weaponHits.Clear();
        PlayerAttack.Explode(player, marked.transform.position, 20f, 10f, Color.white, marked);

        if (CountHits(awake) == 0 || CountHits(asleep) != 0)
            error ??= $"una explosión daña {CountHits(awake)} veces al despierto y {CountHits(asleep)} al dormido";

        if (EnemyCombat.FindNearest(marked.transform.position, 20f, new HashSet<EnemyCombat> { marked, awake }) != null)
            error ??= "un salto elige al dormido";

        RemoveEnemies();
        yield return null;

        // Dormidos de verdad: a más de 12 del jugador, fuera de la línea de tiro y a menos de 4 del golpeado
        MovePlayer(-10f, 0f);
        targets = SpawnMeleeTargets(Vector2.right * 10f, new Vector2(8f, 3f), new Vector2(12.3f, 2.9f), new Vector2(12.3f, -2.9f));
        EnemySleep.Sleep(targets.GetRange(2, 2));
        SetCrit(100f);
        ((LeveePassive)player.classPassive).Fill(player);
        yield return new WaitForSeconds(1.2f);

        weaponHits.Clear();
        Handler.TryShoot(Vector2.right);
        yield return new WaitForSeconds(0.3f);

        if (CountHits(targets[1]) != 1 || CountHits(targets[2]) + CountHits(targets[3]) != 0)
            error ??= $"el disparo definitivo daña {CountHits(targets[1])} veces al despierto y {CountHits(targets[2]) + CountHits(targets[3])} a los dormidos";
        else if (!targets[2].IsAsleep || !targets[3].IsAsleep)
            error ??= "el disparo definitivo despierta a los dormidos";

        HitRanged(targets[2]);
        yield return null;
        yield return null;

        if (targets[2].IsAsleep || targets[3].IsAsleep)
            error ??= "un golpe directo no despierta al grupo";

        RemoveEnemies();
        MovePlayer(0f, 0f);
        Report(CaseSleepShared, error, "activa, pasiva, explosiones y saltos los respetan, y un golpe directo despierta al grupo");
    }
}
#endif
