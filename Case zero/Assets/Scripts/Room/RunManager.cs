using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static UIBuilder;

/*
 * RunManager
 *
 * Lleva al jugador del lobby a la run, y de sala en sala, con sus datos:
 * - En el lobby hay una sola puerta. Al usarla se elige la primera facción y empieza la
 *   run: hasta entonces no cuenta el tiempo ni hay nada que guardar.
 * - En la sala inicial hay que elegir el Peligro antes de salir. Completar la run da su medalla.
 * - Al completar una sala abre varias puertas en la pared superior.
 * - La última sala de cada piso es obligatoria, con una sola puerta: supervivencia
 *   mejorada en los pisos impares y jefe en los pares. También las de descanso: la primera
 *   de cada piso desde el 2, y la anterior al último jefe.
 * - Tras el jefe de los pisos 2, 4 y 6, la puerta pregunta si seguir contra la misma facción,
 *   que sube la Obsesión, o cambiar, que la quita.
 * - Reparte por las salas normales de cada piso sus maletines (FloorCases). Una sala con
 *   maletín es más larga y, a veces, una de sus puertas es un despacho.
 * - Con un maletín cerrado en la sala, las puertas no dejan pasar.
 * - Las supervivencias al azar solo se ofrecen en unas pocas salas de cada piso.
 * - Desde el piso 2, en una sala de cada piso ofrece la escena del crimen.
 * - Tras el último jefe, la puerta termina la run.
 * - Al cruzar una, limpia la sala y empieza la elegida. El jugador conserva todo.
 * - Cuenta el tiempo, las bajas, el daño y el número de sala.
 * - Los enemigos dan experiencia al morir, y algunos sueltan oro.
 * - Al completar una sala, si hay pistas pendientes, se eligen antes de abrir las puertas. Al
 *   terminar un piso impar, además, una pista clave.
 * - Al terminar la run convierte el oro conseguido en conocimiento y lo guarda junto
 *   al tiempo. El oro se pierde.
 *
 * Todas las salas usan la misma escena. Se crea solo al cargarla: reiniciar la run la
 * recarga, vuelve al lobby y deja los datos a cero. Las salas son los SORoom de Resources/Rooms.
 */
public class RunManager : MonoBehaviour
{
    private const string RoomsFolder = "Rooms";
    private const string LobbyRoom = "Room_Lobby";
    private const string FirstRoom = "Room_Start";

    // Por encima del texto de la sala y por debajo de los menús
    private const int FadeOrder = 60;
    private const float FadeTime = 0.3f;

    // Las puertas van en este ancho del centro, el de la sala común: en las grandes quedarían muy
    // lejos unas de otras. DoorClear es lo que tiene que estar libre de muros delante de cada una
    private const float DoorsWidth = 39.2f;
    private const float DoorSpacing = 4.5f;
    private static readonly Vector2 DoorClear = new Vector2(4f, 3f);

    // Salas de cada piso. La primera del piso 1 es la inicial
    private static readonly int[] FloorSizes = { 6, 6, 7, 7, 7, 7, 7, 8 };
    public static int FloorCount => FloorSizes.Length;

    // Mínimo (X) y máximo (Y) de maletines de cada piso. Aparte van los fijos: descanso, jefe y
    // supervivencia mejorada del final
    private static readonly Vector2Int[] FloorCases =
    {
        new(1, 1), new(0, 2), new(1, 2), new(1, 2), new(1, 2), new(1, 3), new(1, 3), new(1, 3)
    };

    // Parte del conocimiento que da de más la opción "Aleatoria" al terminar la run
    public const float RandomKnowledgeBonus = 0.25f;

    public static RunManager Instance { get; private set; }

    public int maxDoors = 3;

    [Tooltip("Si la siguiente sala tiene maletín, probabilidad de que una de las puertas sea un despacho.")]
    [Range(0f, 1f)] public float officeChance = 0.35f;

    [Tooltip("Primer piso con una escena del crimen. Desde ahí se ofrece una vez en cada uno.")]
    public int crimeSceneFirstFloor = 2;

    [Tooltip("Veces que se ofrece una supervivencia en cada piso, como mucho.")]
    public int survivalsPerFloor = 1;

    [Tooltip("Desde que se completa la sala hasta que salen las pistas.")]
    public float clueDelay = 0.8f;

    [Header("Monedas")]
    [Tooltip("Oro conseguido en la run por cada punto de conocimiento.")]
    public int goldPerKnowledge = 100;

    // false en el lobby
    public bool RunStarted { get; private set; }

    // Contra la que se va, y si ha tocado con "Aleatoria"
    public Faction Faction { get; private set; }
    public bool IsRandomFaction { get; private set; }

    // De 0 a 3: cuántas veces seguidas se ha seguido contra ella. Es también cuántos jefes suyos
    // se han derrotado desde que se empezó con ella
    public int Obsession { get; private set; }

    // De 1 a DangerInfo.Max. 0 hasta elegirlo en la sala inicial
    public int Danger { get; private set; }

    public RunIcon DangerIcon { get; private set; }
    public RunIcon ObsessionIcon { get; private set; }

    // La que se acaba de ganar al terminar la run, si es mejor que la que tenía
    public Medal? NewMedal { get; private set; }

    // false si el Peligro lo ha puesto una prueba y no el jugador
    private bool dangerChosen;

    // Contando las de todos los pisos. 0 en el lobby
    public int RoomNumber { get; private set; }

    // 1 también en el lobby
    public int Floor => GetFloor(Mathf.Max(1, RoomNumber), out _);
    public bool IsRunComplete => RunStarted && Combat.IsCleared && IsLastRoom(RoomNumber);
    public int Kills { get; private set; }
    public float RunTime { get; private set; }
    public float DamageDealt { get; private set; }

    // 250 de oro son 2, y lo que sobra se pierde. Se redondea al final, con los premios ya sumados.
    // El de "Aleatoria" y el del Peligro se suman entre sí, no se multiplican
    public int Knowledge => Mathf.FloorToInt(stats.goldEarned * (1f + (IsRandomFaction ? RandomKnowledgeBonus : 0f) + DangerInfo.Current.knowledge) / goldPerKnowledge);
    public RoomCombat Combat { get; private set; }
    public bool IsChangingRoom { get; private set; }

    // Una run solo se guarda una vez
    private bool saved;

    private PlayerHealth player;
    private PlayerStats stats;
    private BoxCollider2D room;
    private SORoom firstRoom;
    private SORoom lobbyRoom;
    private SORoom officeRoom;
    private SORoom crimeRoom;
    private Coroutine clueRoutine;

    // Último piso que ya ha dado su pista clave
    private int keyClueFloor;
    private Image fade;

    private readonly List<SORoom> rooms = new();
    private readonly List<RoomDoor> doors = new();

    // Números de las salas con maletín del piso casesFloor
    private readonly HashSet<int> caseRooms = new();
    private int casesFloor;

    // La sala de ese piso en la que se ofrece la escena del crimen. 0 si no tiene
    private int crimeNumber;

    // Las salas de ese piso en las que se ofrece una supervivencia
    private readonly HashSet<int> survivalRooms = new();

    // Una de las puertas abiertas es un despacho
    private bool officeOffered;

    // =========================
    // CREACIÓN
    // =========================

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        CreateInScene();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        CreateInScene();
    }

    private static void CreateInScene()
    {
        PlayerMovement movement = FindFirstObjectByType<PlayerMovement>();

        if (Instance != null || movement == null || movement.roomCollider == null)
            return;

        SORoom lobby = Resources.Load<SORoom>($"{RoomsFolder}/{LobbyRoom}");
        SORoom first = Resources.Load<SORoom>($"{RoomsFolder}/{FirstRoom}");

        if (lobby == null || first == null)
        {
            Debug.LogError($"[RunManager] Falta la sala {LobbyRoom} o {FirstRoom}");
            return;
        }

        RunManager run = new GameObject("RunManager").AddComponent<RunManager>();
        run.player = movement.GetComponent<PlayerHealth>();
        run.stats = movement.GetComponent<PlayerStats>();
        run.room = movement.roomCollider;
        run.firstRoom = first;
        run.lobbyRoom = lobby;

        run.Combat = run.gameObject.AddComponent<RoomCombat>();
        run.Combat.area = run.room;
        run.Combat.Map = run.gameObject.AddComponent<RoomMap>();
        run.Combat.Map.Init(run.room);
        run.Combat.SetRoom(lobby);
        run.Combat.Cleared += run.OnRoomCleared;
        run.gameObject.AddComponent<EnemySeparation>();
        run.gameObject.AddComponent<ObsessionEffects>();
        run.DangerIcon = RunIcon.CreateDanger(run);
        run.ObsessionIcon = RunIcon.CreateObsession(run, run.DangerIcon);

        // El lobby y la sala inicial no salen en las puertas de la run. El despacho y la escena del
        // crimen van aparte
        foreach (SORoom option in Resources.LoadAll<SORoom>(RoomsFolder))
        {
            if (option is SORoomOffice)
                run.officeRoom = option;
            else if (option is SORoomCrimeScene)
                run.crimeRoom = option;
            else if (option != lobby && option != first)
                run.rooms.Add(option);
        }
    }

    private void Awake()
    {
        Instance = this;
        BuildFade();
    }

    private void OnEnable()
    {
        CombatEvents.OnEnemyKilled += OnEnemyKilled;
        CombatEvents.OnDamageDealt += OnDamageDealt;
    }

    // CombatEvents es estático: sin esto seguiría llamando a este objeto tras recargar
    private void OnDisable()
    {
        CombatEvents.OnEnemyKilled -= OnEnemyKilled;
        CombatEvents.OnDamageDealt -= OnDamageDealt;
    }

    private void OnEnemyKilled(PlayerStats source, EnemyCombat enemy)
    {
        Kills++;

        // Los invocados no dan nada: si no, un Necromancer sería oro y experiencia infinitos
        if (!enemy.givesRewards)
            return;

        EnemyStats enemyStats = enemy.GetComponent<EnemyStats>();
        source.GainXp(enemyStats.XpReward * (1f + ObsessionInfo.GetXpBonus(Obsession)));

        Vector2 position = enemy.transform.position;

        if (Random.value < enemyStats.goldDropChance)
            GoldPickup.Create(position, source, enemyStats.RollGold());

        // A un lado, por si también suelta oro, y hacia el centro: así nunca cae en la pared
        Vector2 side = position.x > room.bounds.center.x ? Vector2.left : Vector2.right;

        if (Random.value < enemyStats.ammoDropChance)
            AmmoPickup.Create(position + (side * 1.5f), source, BreakableBlock.RollAmmo(source.weaponRanged.maxAmmo));
    }

    // El mismo daño que muestran los números, aunque al enemigo le quedara menos vida
    private void OnDamageDealt(PlayerStats source, DamageContext ctx)
    {
        DamageDealt += ctx.damage;
    }

    // null es "Aleatoria". Se elige antes de BeginRun
    public void ChooseFaction(Faction? choice)
    {
        IsRandomFaction = choice == null;
        Faction = choice ?? FactionInfo.Roll();
    }

    // La llama el tablón. Los enemigos lo leen al crearse, y en la sala inicial no hay ninguno
    public void ChooseDanger(int danger)
    {
        Danger = danger;
        dangerChosen = true;
    }

    // Tras un jefe: el siguiente será el siguiente de la misma facción
    public void ContinueFaction()
    {
        Obsession = Mathf.Min(Obsession + 1, ObsessionInfo.Max);
    }

    /*
     * Tras un jefe: se empieza de cero contra otra, con su primer jefe. Mientras no haya otra
     * abierta la simula la misma. Con más, aquí se pondrá la elegida.
     */
    public void ChangeFaction()
    {
        Obsession = 0;
    }

    /*
     * Sale del lobby. Volver a cargar la clase deshace lo gastado allí, como la munición, y
     * quita los modificadores.
     */
    public void BeginRun()
    {
        RunStarted = true;
        RoomNumber = 1;
        Obsession = 0;
        Danger = 0;
        dangerChosen = false;
        casesFloor = 0;
        stats.LoadClass(stats.pClass);
    }

    /*
     * Termina la run: al morir, al salir desde la pausa o al cerrar el juego. Sin tiempo
     * jugado no hay run que guardar, como al cerrar desde el menú o desde el lobby.
     */
    public void EndRun()
    {
        if (saved || RunTime <= 0f || !SaveSystem.HasSlot)
            return;

        saved = true;
        float timeBefore = SaveSystem.Current.playTime;
        int knowledgeBefore = SaveSystem.Current.knowledge;

        // Muerto por un charco tras el último jefe no cuenta como completada
        if (IsRunComplete && dangerChosen && !player.IsDead)
        {
            Medal medal = DangerInfo.GetMedal(Danger);

            if (SaveSystem.Current.RaiseMedal(stats.pClass.name, medal))
                NewMedal = medal;
        }

        SaveSystem.AddRun(RunTime, Knowledge);
        CombatDebug.RunSaved(timeBefore + RunTime, knowledgeBefore + Knowledge);
    }

    private void OnApplicationQuit()
    {
        EndRun();
    }

    /*
     * Tiempo real, para que la cámara lenta del parry no lo frene. Se detiene con el
     * juego en pausa y al morir.
     */
    private void Update()
    {
        if (RunStarted && Time.timeScale > 0f && !player.IsDead)
            RunTime += Mathf.Min(Time.unscaledDeltaTime, Time.maximumDeltaTime);
    }

    /*
     * Resumen para el menú de pausa.
     */
    public string GetSummary()
    {
        if (!RunStarted)
            return $"{Combat.room.DisplayName}\n{Texts.Get("run.knowledge", SaveSystem.HasSlot ? SaveSystem.Current.knowledge : 0)}";

        int floor = GetFloor(RoomNumber, out int roomInFloor);
        return $"{Texts.Get("run.summary", FormatTime(RunTime), Kills, floor, FloorSizes.Length, roomInFloor, FloorSizes[floor - 1])}\n" +
               $"<size=75%>{Combat.room.DisplayName}</size>\n{GetFactionText()}{GetDangerText()}\n{Texts.Get("run.knowledge", "+" + Knowledge)}";
    }

    private string GetFactionText()
    {
        string bonus = IsRandomFaction ? $"\n<size=75%>{Texts.Get("run.randomFaction", RandomKnowledgeBonus * 100f)}</size>" : "";
        return Texts.Get("run.faction", FactionInfo.GetName(Faction)) + bonus;
    }

    private string GetDangerText() => Danger == 0 ? "" : "\n" + DangerInfo.GetTitle(Danger);

    /*
     * Resultado de la run, para la pantalla final.
     */
    public string GetStatistics()
    {
        string total = SaveSystem.HasSlot ? " " + Texts.Get("run.knowledgeTotal", SaveSystem.Current.knowledge) : "";
        string medal = NewMedal == null ? "" : "\n\n" + Texts.Get("run.newMedal", Medals.GetName(NewMedal.Value));
        return $"{Texts.Get("run.statistics", $"{DamageDealt:F0}", Kills, stats.goldEarned)}\n{Texts.Get("run.knowledge", "+" + Knowledge)}{total}{medal}";
    }

    public static string FormatTime(float seconds)
    {
        int total = Mathf.FloorToInt(seconds);
        string minutesAndSeconds = $"{total / 60 % 60:00}:{total % 60:00}";
        return total >= 3600 ? $"{total / 3600}:{minutesAndSeconds}" : minutesAndSeconds;
    }

    // =========================
    // PISOS
    // =========================

    /*
     * Piso de una sala, a partir de su número en la run. Le va quitando las salas de cada
     * piso hasta que cabe en uno: la 9 es la 3 del piso 2, porque el primero tiene 6.
     */
    private static int GetFloor(int roomNumber, out int roomInFloor)
    {
        int floor = 1;
        roomInFloor = roomNumber;

        while (floor < FloorSizes.Length && roomInFloor > FloorSizes[floor - 1])
        {
            roomInFloor -= FloorSizes[floor - 1];
            floor++;
        }

        return floor;
    }

    private static bool IsLastRoom(int roomNumber)
    {
        int floor = GetFloor(roomNumber, out int roomInFloor);
        return floor == FloorSizes.Length && roomInFloor >= FloorSizes[floor - 1];
    }

    // Qué salas puede haber en ese número
    private static RoomPlacement GetPlacement(int roomNumber)
    {
        int floor = GetFloor(roomNumber, out int roomInFloor);

        int size = FloorSizes[floor - 1];

        // La primera de la run es la inicial: tampoco es una sala normal
        bool beforeLastBoss = floor == FloorSizes.Length && roomInFloor == size - 1;

        if (roomInFloor == 1 || beforeLastBoss)
            return RoomPlacement.Rest;

        if (roomInFloor < size)
            return RoomPlacement.Anywhere;

        return floor % 2 == 0 ? RoomPlacement.EndOfEvenFloor : RoomPlacement.EndOfOddFloor;
    }

    /*
     * El de los enemigos de la sala actual. Sube poco a poco desde el primero de su piso, en la
     * segunda sala, hasta el último, en la última sin jefe. Los del piso dependen del Peligro.
     */
    public int EnemyLevel
    {
        get
        {
            if (!SOProgression.Current.scaleEnemies)
                return 1;

            int floor = GetFloor(RoomNumber, out int roomInFloor);
            int last = FloorSizes[floor - 1];

            // Los pares acaban en un jefe, y antes del último hay además un descanso
            if (floor % 2 == 0)
                last -= floor == FloorCount ? 2 : 1;

            Vector2Int range = DangerInfo.Current.enemyLevels[floor - 1];
            float progress = Mathf.Clamp01((roomInFloor - 2f) / (last - 2f));
            return Mathf.FloorToInt(Mathf.Lerp(range.x, range.y, progress) + 0.5f);
        }
    }

    // Solo hay jefe en los pisos pares
    public int BossLevel => SOProgression.Current.scaleEnemies ? DangerInfo.Current.bossLevels[Mathf.Max(0, (Floor / 2) - 1)] : 1;

    // El de un enemigo suelto: cerca del de su sala, y nunca fuera de los de su piso
    public int RollEnemyLevel()
    {
        if (!SOProgression.Current.scaleEnemies)
            return 1;

        int level = EnemyLevel;
        int spread = SOProgression.Current.levelSpread;
        Vector2Int range = DangerInfo.Current.enemyLevels[Floor - 1];
        return Random.Range(Mathf.Max(range.x, level - spread), Mathf.Min(range.y, level + spread) + 1);
    }

#if UNITY_EDITOR
    // Para las pruebas: llegar al último piso jugando llevaría 55 salas. Con keyClue a false,
    // completar esa sala abre las puertas sin pasar por la pista clave
    public void SetRoomNumber(int roomNumber, bool keyClue = true)
    {
        RoomNumber = roomNumber;
        keyClueFloor = keyClue ? 0 : Floor;
    }

    // Con 0, sin elegir. No da medalla: así las pruebas no la regalan
    public void SetDanger(int danger)
    {
        Danger = danger;
        dangerChosen = false;
    }

    public void SetObsession(int obsession)
    {
        Obsession = obsession;
    }
#endif

    // =========================
    // MALETINES
    // =========================

    /*
     * Al llegar a un piso nuevo sortea cuántos maletines tiene y en qué salas, y en cuál se ofrece
     * la escena del crimen. Esa no lleva maletín del piso: la escena ya da el suyo.
     */
    private void PlaceCases(int floor)
    {
        if (floor == casesFloor)
            return;

        casesFloor = floor;
        caseRooms.Clear();
        crimeNumber = 0;
        Vector2Int range = FloorCases[floor - 1];
        int count = Random.Range(range.x, range.y + 1);

        for (int i = 0; i < count; i++)
            AddCaseAfter(0);

        List<int> free = GetRoomsWithoutCase(0);

        if (floor >= crimeSceneFirstFloor && crimeRoom != null && free.Count > 0)
            crimeNumber = free[Random.Range(0, free.Count)];

        PlaceSurvivals();

        CombatDebug.CasesPlaced(floor, caseRooms);
    }

    // En salas normales distintas. En la de la escena del crimen no: ya tiene una puerta más
    private void PlaceSurvivals()
    {
        survivalRooms.Clear();
        List<int> free = GetNormalRooms();
        free.Remove(crimeNumber);

        for (int i = 0; i < survivalsPerFloor && free.Count > 0; i++)
        {
            int index = Random.Range(0, free.Count);
            survivalRooms.Add(free[index]);
            free.RemoveAt(index);
        }
    }

    /*
     * Pone uno en una sala normal del piso sin maletín y posterior a esa. Devuelve false si
     * no queda ninguna.
     */
    private bool AddCaseAfter(int roomNumber)
    {
        List<int> free = GetRoomsWithoutCase(roomNumber);

        if (free.Count == 0)
            return false;

        caseRooms.Add(free[Random.Range(0, free.Count)]);
        return true;
    }

    private List<int> GetRoomsWithoutCase(int after)
    {
        return GetNormalRooms().FindAll(number => number > after && !caseRooms.Contains(number) && number != crimeNumber);
    }

    // Las del piso casesFloor que no son de descanso, la inicial ni la última
    private List<int> GetNormalRooms()
    {
        List<int> normal = new();
        int first = 1;

        for (int i = 0; i < casesFloor - 1; i++)
            first += FloorSizes[i];

        int last = first + FloorSizes[casesFloor - 1] - 1;

        for (int number = first; number <= last; number++)
            if (GetPlacement(number) == RoomPlacement.Anywhere)
                normal.Add(number);

        return normal;
    }

    /*
     * Si la sala en la que se entra da un maletín de los del piso. Los del despacho y la escena del
     * crimen son suyos.
     *
     * Quien deja pasar un despacho sabría que las otras puertas también lo tenían: por eso, en
     * ese caso, el maletín se cambia a otra sala del piso.
     */
    private bool TakeCase(SORoom next)
    {
        if (next.alwaysHasCase || !caseRooms.Contains(RoomNumber))
            return false;

        if (!officeOffered)
            return true;

        AddCaseAfter(RoomNumber);
        caseRooms.Remove(RoomNumber);
        return false;
    }

    // =========================
    // PUERTAS
    // =========================

    // Los pisos 1, 3, 5 y 7 terminan con una
    private bool HasKeyClue => RunStarted && keyClueFloor != Floor && GetPlacement(RoomNumber) == RoomPlacement.EndOfOddFloor;

    private void OnRoomCleared()
    {
        // Tras el último jefe ya no servirían para nada
        if ((stats.PendingClues.Count > 0 || HasKeyClue) && !IsRunComplete)
            clueRoutine = StartCoroutine(ChooseClues());
        else
            OpenDoors();
    }

    /*
     * Espera un momento para que se vea morir al último enemigo. Si el jugador abre la
     * pausa entretanto, espera a que la cierre.
     */
    private IEnumerator ChooseClues()
    {
        yield return new WaitForSeconds(clueDelay);

        while (GameMenu.Instance.Current != GameMenu.MenuScreen.None)
            yield return null;

        // Un charco o una bala que quede en la sala todavía puede matarlo
        if (!player.IsDead)
            GameMenu.Instance.OpenClues(stats, ChooseKeyClue);
    }

    // Después de las de nivel. OpenClues llega aquí al momento si no había ninguna
    private void ChooseKeyClue()
    {
        if (!HasKeyClue)
        {
            OpenDoors();
            return;
        }

        keyClueFloor = Floor;
        GameMenu.Instance.OpenKeyClue(stats, OpenDoors);
    }

    private void OpenDoors()
    {
        CloseDoors();

        if (!RunStarted)
        {
            AddDoor(firstRoom, () => Texts.Get("door.start"), 0.5f);
            CombatDebug.DoorsOpened(this, doors);
            return;
        }

        // Una puerta, y no terminar al momento: así se puede recoger el oro del jefe
        if (IsRunComplete)
        {
            AddDoor(lobbyRoom, () => Texts.Get("door.finish"), 0.5f);
            CombatDebug.DoorsOpened(this, doors);
            return;
        }

        int nextNumber = RoomNumber + 1;
        RoomPlacement placement = GetPlacement(nextNumber);
        PlaceCases(GetFloor(nextNumber, out _));

        // Nunca dos seguidos. Sin otra sala a la que pasar el maletín, tampoco se ofrece
        officeOffered = caseRooms.Contains(nextNumber) && Combat.room != officeRoom && Random.value < officeChance && GetRoomsWithoutCase(nextNumber).Count > 0;

        bool crimeOffered = nextNumber == crimeNumber;

        // De una a tres puertas, y cada una de un tipo de sala distinto
        List<SORoom> options = rooms.FindAll(option => option.placement == placement);

        if (!Combat.room.CanRepeat)
            options.Remove(Combat.room);

        // Tampoco dos supervivencias seguidas, aunque la anterior sea la mejorada del final de un piso
        if (placement == RoomPlacement.Anywhere && (Combat.room is SORoomSurvival || !survivalRooms.Contains(nextNumber)))
            options.RemoveAll(option => option is SORoomSurvival);

        if (placement == RoomPlacement.EndOfEvenFloor)
            options = new List<SORoom> { GetBossRoom() };

        int wanted = placement == RoomPlacement.Anywhere ? maxDoors : 1;
        List<SORoom> chosen = new();

        if (officeOffered)
            wanted--;

        if (crimeOffered)
            wanted--;

        while (chosen.Count < wanted && options.Count > 0)
        {
            int index = Random.Range(0, options.Count);
            SORoom picked = options[index];
            chosen.Add(picked);

            // Dos salas con el mismo nombre son iguales para el jugador
            options.RemoveAll(option => option.DisplayName == picked.DisplayName);
        }

        // En cualquier sitio, para que no sea siempre la misma puerta
        if (officeOffered)
            chosen.Insert(Random.Range(0, chosen.Count + 1), officeRoom);

        if (crimeOffered)
            chosen.Insert(Random.Range(0, chosen.Count + 1), crimeRoom);

        for (int i = 0; i < chosen.Count; i++)
        {
            SORoom next = chosen[i];
            AddDoor(next, () => next.DisplayName, (i + 1f) / (chosen.Count + 1f));
        }

        CombatDebug.DoorsOpened(this, doors);
    }

    /*
     * Los de la facción actual salen en orden, empezando por el primero cada vez que se cambia: con
     * Obsesión I toca el segundo. Si faltan jefes, se repite el último que haya.
     */
    public SORoomBoss GetBossRoom()
    {
        SORoomBoss chosen = null;

        foreach (SORoom option in rooms)
            if (option is SORoomBoss boss && boss.faction == Faction && boss.bossOrder <= Obsession + 1 && (chosen == null || boss.bossOrder > chosen.bossOrder))
                chosen = boss;

        return chosen;
    }

    // side va de 0, el extremo izquierdo de la pared superior, a 1, el derecho
    private void AddDoor(SORoom next, System.Func<string> getText, float side)
    {
        Bounds bounds = room.bounds;
        float width = Mathf.Min(DoorsWidth, bounds.size.x);
        float x = bounds.center.x + Mathf.Lerp(-width / 2f, width / 2f, side);
        Vector2 position = new Vector2(FindDoorSide(x), bounds.max.y + 0.9f);
        doors.Add(RoomDoor.Create(next, getText, position, UsesPortal, EnterDoor));
    }

    // Lo que lleva a otro sitio es un portal: entrar en la run, bajar de piso y terminarla
    private bool UsesPortal => !RunStarted || IsRunComplete || GetFloor(RoomNumber + 1, out _) != Floor;

    /*
     * El sitio más cercano a ese en la pared superior sin un muro delante ni otra puerta al lado.
     */
    private float FindDoorSide(float x)
    {
        for (float offset = 0f; offset < DoorsWidth / 2f; offset += 0.5f)
        {
            if (IsDoorFree(x + offset))
                return x + offset;

            if (IsDoorFree(x - offset))
                return x - offset;
        }

        return x;
    }

    private bool IsDoorFree(float x)
    {
        Bounds bounds = room.bounds;

        if (x < bounds.min.x + (DoorClear.x / 2f) || x > bounds.max.x - (DoorClear.x / 2f))
            return false;

        if (doors.Exists(door => Mathf.Abs(door.transform.position.x - x) < DoorSpacing))
            return false;

        Rect front = new Rect(x - (DoorClear.x / 2f), bounds.max.y - DoorClear.y, DoorClear.x, DoorClear.y);

        foreach (Rect wall in Combat.Map.Obstacles)
            if (wall.Overlaps(front))
                return false;

        return true;
    }

    // Queda un maletín sin abrir en la sala
    private static bool HasClosedCase
    {
        get
        {
            foreach (Interactable item in Interactable.All)
                if (item is Briefcase { IsOpened: false })
                    return true;

            return false;
        }
    }

    public void CloseDoors()
    {
        if (clueRoutine != null)
            StopCoroutine(clueRoutine);

        clueRoutine = null;

        foreach (RoomDoor door in doors)
            if (door != null)
                Destroy(door.gameObject);

        doors.Clear();
    }

    private void EnterDoor(RoomDoor door)
    {
        if (IsChangingRoom || player.IsDead)
            return;

        if (IsRunComplete)
            GameMenu.Instance.CompleteRun();
        else if (HasClosedCase)
            door.Refuse(Texts.Get("door.closedCase"));
        else if (!RunStarted)
            GameMenu.Instance.OpenFactions(choice => LeaveLobby(choice, door.Room));
        else if (Danger == 0)
            door.Refuse(Texts.Get("door.noDanger"));
        else if (GetPlacement(RoomNumber) == RoomPlacement.EndOfEvenFloor)
            GameMenu.Instance.OpenFactionChange(stays => LeaveBoss(stays, door.Room));
        else
            StartCoroutine(ChangeRoom(door.Room));
    }

    // =========================
    // CAMBIO DE SALA
    // =========================

    private void LeaveLobby(Faction? choice, SORoom next)
    {
        ChooseFaction(choice);
        StartCoroutine(ChangeRoom(next));
    }

    // La run completa no llega aquí: su puerta la termina
    private void LeaveBoss(bool stays, SORoom next)
    {
        if (stays)
            ContinueFaction();
        else
            ChangeFaction();

        StartCoroutine(ChangeRoom(next));
    }

    private IEnumerator ChangeRoom(SORoom next)
    {
        IsChangingRoom = true;
        CombatDebug.RoomLeft(this, next);

        PlayerInputController input = player.GetComponent<PlayerInputController>();
        input.SetInputActive(false);
        CloseDoors();
        ClearRoom();

        yield return Fade(0f, 1f);

        if (RunStarted)
            RoomNumber++;
        else
            BeginRun();

        // El maletín decide la forma, y la forma, dónde está la entrada
        Combat.HasExtraCase = TakeCase(next);
        Combat.SetRoom(next);
        PlacePlayerAtEntrance();
        Combat.StartRoom();
        input.SetInputActive(true);
        CombatDebug.RoomEntered(this);

        yield return Fade(1f, 0f);
        IsChangingRoom = false;
    }

    /*
     * Quita lo que quede de la sala anterior: enemigos muertos, proyectiles, charcos,
     * bloques, munición y objetos como el vendedor.
     */
    private static void ClearRoom()
    {
        RoomCombat.ClearBlocks();
        RoomCombat.ClearInteractables();
        ZhexRitualZone.Clear();

        foreach (EnemyCombat enemy in FindObjectsByType<EnemyCombat>(FindObjectsSortMode.None))
            Destroy(enemy.gameObject);

        foreach (EnemyProjectile projectile in FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None))
            Destroy(projectile.gameObject);

        foreach (ToxicPuddle puddle in FindObjectsByType<ToxicPuddle>(FindObjectsSortMode.None))
            Destroy(puddle.gameObject);
    }

    // Sale por arriba y entra por abajo
    public void PlacePlayerAtEntrance()
    {
        Bounds bounds = room.bounds;
        player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        player.transform.position = new Vector3(bounds.center.x, bounds.min.y + 1.5f, player.transform.position.z);
    }

    private IEnumerator Fade(float from, float to)
    {
        float elapsed = 0f;

        while (elapsed < FadeTime)
        {
            elapsed += Time.deltaTime;
            fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, elapsed / FadeTime));
            yield return null;
        }
    }

    private void BuildFade()
    {
        RectTransform canvas = CreateRect("RoomFade", null);
        AddCanvas(canvas.gameObject, FadeOrder);

        RectTransform rect = CreateRect("Black", canvas);
        Stretch(rect);
        fade = AddImage(rect, Color.clear);
    }
}
