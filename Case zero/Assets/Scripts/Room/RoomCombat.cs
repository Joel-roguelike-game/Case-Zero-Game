using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using static UIBuilder;
using Random = UnityEngine.Random;

/*
 * RoomCombat
 *
 * Ejecuta la sala actual, sea del tipo que sea. SORoom dice qué ocurre y este script
 * hace el trabajo común:
 * - Marcar en el suelo dónde aparecerá cada enemigo y después crearlos.
 * - Colocar a veces bloques con munición u oro, en sitios al azar, al empezar.
 * - Mostrar el objetivo actual arriba a la derecha.
 * - Al terminar la rutina de la sala, darla por completada, poner su maletín si lo tiene y
 *   avisar con Cleared.
 *
 * Lo crea RunManager, que le asigna cada sala. Los enemigos colocados en la escena se
 * desactivan.
 */
public class RoomCombat : MonoBehaviour
{
    // Por encima del HUD y por debajo de los menús
    private const int SortingOrder = 50;
    private const int PositionAttempts = 100;

    // Separación con las paredes y entre enemigos que aparecen a la vez
    private const float WallMargin = 2f;

    // Más que WallMargin: pegados a la esquina, el HUD taparía los bloques
    private const float BlockMargin = 3f;

    // Hueco entre el borde de un bloque y el de cualquier otra cosa del suelo
    public const float BlockSpacing = 1f;
    private const int BlockAttempts = 200;

    // En los sitios marcados basta con no tocar nada: algunos están pegados a un muro a propósito
    public const float MarkedBlockSpacing = 0.4f;

    // El maletín sale delante de las puertas: lo que baja desde la pared, y dónde se busca otro
    // sitio si ahí hay un muro
    private const float CaseDrop = 4.5f;
    private const float MinCaseDrop = 3.2f;
    private const float MaxCaseDrop = 9f;
    private const float MaxCaseSide = 12f;
    private const float CaseMargin = 0.3f;
    private const float CaseStep = 0.5f;

    // Los jefes solo dan munición por debajo de esta parte de la máxima
    private const float LowAmmoPart = 0.25f;
    private const float EnemySpacing = 2.5f;

    // Focus por unidad fuera de un reparto, como en las pruebas: el de una sala normal
    public const float DefaultFocusPerUnit = 13f;

    // Del centro de un enemigo que aparece al borde de un muro: el más grande, Phel, mide 1,5 hasta el suyo
    public const float ObstacleMargin = 1.75f;

    public SORoom room;
    public BoxCollider2D area;
    public RoomMap Map { get; set; }
    public Color markColor = new Color(0.6f, 0.1f, 0.8f);

    public bool IsCleared { get; private set; }

    // A esta sala le ha tocado uno de los maletines del piso. Lo decide RunManager antes de
    // empezarla
    public bool HasExtraCase { get; set; }

    // Hay algún grupo marcado en el suelo que todavía no ha aparecido
    public bool IsSpawning => groupsSpawning > 0;

    public event Action Cleared;

    private int groupsSpawning;
    private float focusPerUnit = DefaultFocusPerUnit;

    private Transform player;
    private readonly List<SpriteRenderer> marks = new();

    private TextMeshProUGUI text;
    private string status = "";
    private string shownText;

    private void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;

        // Copia: al desactivar un enemigo sale de la lista
        foreach (EnemyCombat enemy in new List<EnemyCombat>(EnemyCombat.Alive))
            enemy.gameObject.SetActive(false);

        BuildText();
        StartRoom();
    }

    private void Update()
    {
        string current = IsCleared ? room.ClearedText : status;

        // Cambiar un texto obliga a redibujarlo: solo cuando hace falta
        if (current == shownText)
            return;

        shownText = current;
        text.text = current == "" ? "" : $"{Texts.Get("objective.title")}\n{current}";
    }

    /*
     * Una embestida que empieza pegada a la pared puede atravesarla. Un enemigo fuera
     * de la sala no se podría matar, y una sala de combate no terminaría nunca. También saca a
     * quien haya quedado dentro de un muro.
     */
    private void FixedUpdate()
    {
        foreach (EnemyCombat enemy in EnemyCombat.Alive)
        {
            Vector3 position = enemy.transform.position;
            Vector2 inside = Map.PushOut(ClampInside(position, 0f), RoomMap.GetHalf(enemy.transform));

            if (inside != (Vector2)position)
                enemy.transform.position = new Vector3(inside.x, inside.y, position.z);
        }
    }

    // El punto de la sala más cercano, separado de las paredes al menos margin
    public Vector2 ClampInside(Vector2 point, float margin)
    {
        Bounds bounds = area.bounds;
        return new Vector2(
            Mathf.Clamp(point.x, bounds.min.x + margin, bounds.max.x - margin),
            Mathf.Clamp(point.y, bounds.min.y + margin, bounds.max.y - margin)
        );
    }

    // =========================
    // SALA
    // =========================

    // La sala que toca y su forma, que depende de HasExtraCase. Después hay que empezarla con StartRoom
    public void SetRoom(SORoom next)
    {
        room = next;
        Map.Apply(next.PickLayout(HasExtraCase, Map.Layout));
    }

    /*
     * Empieza la sala desde el principio.
     */
    public void StartRoom()
    {
        StopRoom();
        CombatClock.Pause();
        ClearBlocks();
        ClearInteractables();

        int blocks = room.hasBlocks ? RollBlockCount(room.blockRange) : 0;

        if (blocks > 0)
            SpawnBlocks(blocks);

        CombatEvents.OnRoomStarted?.Invoke();
        StartCoroutine(RoomRoutine());
    }

    /*
     * Probabilidades de Joel: nada, 30 %; 1 o 2, 35 %; 3, 20 %; 4 o 5, 10 %; 6, 5 %.
     * Dentro de cada pareja, las dos cantidades salen igual. Con range, entre esos dos números.
     */
    public static int RollBlockCount(Vector2Int range = default)
    {
        if (range.y > 0)
            return Random.Range(range.x, range.y + 1);

        float roll = Random.Range(0f, 100f);

        if (roll < 30f)
            return 0;

        if (roll < 65f)
            return Random.Range(1, 3);

        if (roll < 85f)
            return 3;

        return roll < 95f ? Random.Range(4, 6) : 6;
    }

    /*
     * Cada bloque va a un sitio libre al azar: si la forma de la sala tiene sitios marcados, solo a
     * esos. Si no queda ninguno, ese no sale. Sin content,
     * cada uno lleva algo al azar.
     */
    public void SpawnBlocks(int count, BlockContent? content = null)
    {
        List<Vector2> positions = new();

        for (int i = 0; i < count && TryFindBlockPosition(out Vector2 position, false); i++)
        {
            positions.Add(position);
            BreakableBlock.Create(position, content ?? BreakableBlock.RollContent());
        }

        CombatDebug.BlocksSpawned(this, positions);
    }

    // Izquierda abajo y arriba, y derecha abajo y arriba, separadas de las paredes
    public List<Vector2> GetCorners(float margin)
    {
        Vector2 min = ClampInside(Vector2.negativeInfinity, margin);
        Vector2 max = ClampInside(Vector2.positiveInfinity, margin);
        return new List<Vector2> { min, new Vector2(min.x, max.y), new Vector2(max.x, min.y), max };
    }

    /*
     * Añade a la sala en marcha cajas que solo llevan munición, en sitios libres al azar. totalPart
     * es la parte de la munición máxima que se reparten; con 0, cada una lleva lo normal.
     */
    public void AddAmmoBlocks(int count, float totalPart = 0f)
    {
        for (int i = 0; i < count && TryFindBlockPosition(out Vector2 position, true); i++)
            BreakableBlock.Create(position, BlockContent.Ammo, totalPart / count);
    }

    // Lo miran los jefes antes de dar una caja
    public bool PlayerNeedsAmmo
    {
        get
        {
            PlayerStats stats = player.GetComponent<PlayerStats>();
            return stats.currentAmmo < stats.weaponRanged.maxAmmo * LowAmmoPart;
        }
    }

    /*
     * Uno de los sitios marcados que esté libre. Si no hay o no queda ninguno (con anywhere), prueba
     * puntos al azar hasta que la caja, con BlockSpacing de hueco por cada lado, no toque nada.
     */
    private bool TryFindBlockPosition(out Vector2 position, bool anywhere)
    {
        List<Rect> taken = GetFloorAreas();

        if (Map.Layout != null && Map.Layout.boxes.Count > 0)
        {
            List<Vector2> free = GetMarkedBlocks().FindAll(point => IsBlockFree(point, MarkedBlockSpacing, taken));
            position = free.Count > 0 ? free[Random.Range(0, free.Count)] : Vector2.zero;

            if (free.Count > 0 || !anywhere)
                return free.Count > 0;
        }

        Vector2 min = ClampInside(Vector2.negativeInfinity, BlockMargin);
        Vector2 max = ClampInside(Vector2.positiveInfinity, BlockMargin);

        for (int i = 0; i < BlockAttempts; i++)
        {
            position = new Vector2(Random.Range(min.x, max.x), Random.Range(min.y, max.y));

            if (IsBlockFree(position, BlockSpacing, taken))
                return true;
        }

        position = Vector2.zero;
        return false;
    }

    // Se comparan rectángulos, no centros: a 1 entre centros, dos cajas se pisarían
    private static bool IsBlockFree(Vector2 position, float spacing, List<Rect> taken)
    {
        Rect block = Grow(BreakableBlock.GetArea(position), spacing);
        return !taken.Exists(other => other.Overlaps(block));
    }

    private static Rect Grow(Rect rect, float amount)
    {
        return new Rect(rect.position - (Vector2.one * amount), rect.size + (Vector2.one * (amount * 2f)));
    }

    // Los sitios de las cajas de esta forma, en el mundo
    public List<Vector2> GetMarkedBlocks()
    {
        return Map.Layout == null ? new List<Vector2>() : Map.Layout.boxes.ConvertAll(box => box + (Vector2)area.bounds.center);
    }

    /*
     * Dónde sale el maletín: en el centro, delante de las puertas. Si ahí hay un muro, en el sitio
     * libre más cercano.
     */
    public Vector2 GetCasePosition()
    {
        Bounds bounds = area.bounds;
        Vector2 wanted = new Vector2(bounds.center.x, bounds.max.y - CaseDrop);
        Vector2 best = wanted;
        float bestDistance = float.PositiveInfinity;

        for (float drop = MinCaseDrop; drop <= MaxCaseDrop; drop += CaseStep)
            for (float side = -MaxCaseSide; side <= MaxCaseSide; side += CaseStep)
                Consider(new Vector2(bounds.center.x + side, bounds.max.y - drop));

        Consider(wanted);
        return best;

        void Consider(Vector2 point)
        {
            Rect place = Grow(Briefcase.GetArea(point), CaseMargin);
            float distance = Vector2.Distance(point, wanted);

            if (distance >= bestDistance || Map.Obstacles.Any(wall => wall.Overlaps(place)))
                return;

            best = point;
            bestDistance = distance;
        }
    }

    /*
     * Lo que ya ocupa el suelo: muros, cajas, munición, oro, objetos y maletines, y el jugador. También
     * el sitio del maletín, aunque esté vacío: ahí saldrá al completar la sala.
     */
    private List<Rect> GetFloorAreas()
    {
        Bounds body = player.GetComponent<Collider2D>().bounds;
        List<Rect> areas = new(Map.Obstacles) { Briefcase.GetArea(GetCasePosition()), new Rect(body.min, body.size) };

        foreach (BreakableBlock block in FindObjectsByType<BreakableBlock>(FindObjectsSortMode.None))
            areas.Add(BreakableBlock.GetArea(block.transform.position));

        foreach (Pickup pickup in FindObjectsByType<Pickup>(FindObjectsSortMode.None))
            areas.Add(pickup.Area);

        foreach (Interactable item in Interactable.All)
            areas.Add(item.Area);

        return areas;
    }

    /*
     * Bloques, munición y oro sin recoger. Destroy espera al final del frame: al desactivarlos
     * antes, dejan de ocupar sitio para las cajas de la sala siguiente.
     */
    public static void ClearBlocks()
    {
        foreach (BreakableBlock block in FindObjectsByType<BreakableBlock>(FindObjectsSortMode.None))
            Remove(block.gameObject);

        foreach (Pickup pickup in FindObjectsByType<Pickup>(FindObjectsSortMode.None))
            Remove(pickup.gameObject);
    }

    private static void Remove(GameObject item)
    {
        item.SetActive(false);
        Destroy(item);
    }

    // Vendedor y demás. Las puertas no: las quita RunManager
    public static void ClearInteractables()
    {
        foreach (Interactable item in FindObjectsByType<Interactable>(FindObjectsSortMode.None))
            if (item is not RoomDoor)
                Remove(item.gameObject);
    }

    public void StopRoom()
    {
        StopAllCoroutines();
        groupsSpawning = 0;
        focusPerUnit = DefaultFocusPerUnit;
        ClearMarks();
        Boss.ClearLeftovers();
        SetStatus("");
        IsCleared = false;
    }

    /*
     * Las esperas usan el tiempo del juego: se detienen en la pausa y en el menú.
     */
    private IEnumerator RoomRoutine()
    {
        yield return room.Run(this);
        Complete();
    }

    /*
     * Da la sala por completada. El menú de pruebas la llama para saltarse el combate.
     */
    public void Complete()
    {
        CombatDebug.RoomCompleted();
        StopRoom();
        CombatClock.Pause();
        IsCleared = true;

        if (HasExtraCase || room.alwaysHasCase)
            Briefcase.Create(GetCasePosition(), room.caseGold);

        Cleared?.Invoke();
    }

    // =========================
    // LO QUE USAN LAS SALAS
    // =========================

    // detail es la segunda línea, más pequeña. Sin objetivo no se muestra nada
    public void SetStatus(string objective, string detail = "")
    {
        status = detail == "" ? objective : $"{objective}\n<size=75%>{detail}</size>";
    }

    /*
     * Sortea el focus de la sala y lo reparte entre sus unidades (EnemyStats.roomCost). La sala la
     * llama antes de crear a nadie, con las de todos los que van a salir. Así da lo mismo con 12
     * enemigos que con 30.
     */
    public void ShareFocus(int units)
    {
        Vector2Int range = HasExtraCase ? room.caseFocusRange : room.focusRange;
        int total = Random.Range(range.x, range.y + 1);
        focusPerUnit = (float)total / units;
        CombatDebug.FocusShared(total);
    }

    /*
     * Marca el sitio de cada enemigo, espera warningTime y los crea. Cada uno tiene un nivel
     * cercano al de la sala; los jefes, justo el suyo.
     * Con summonedLevel son invocados de un jefe: tienen ese nivel y no dan nada, como los
     * del Necromancer.
     */
    public IEnumerator SpawnGroup(List<GameObject> prefabs, int summonedLevel = 0)
    {
        List<Vector2> positions = new();

        for (int i = 0; i < prefabs.Count; i++)
            positions.Add(FindPosition(prefabs[i], positions));

        groupsSpawning++;
        CombatDebug.GroupMarked(this, positions);

        float elapsed = 0f;

        while (elapsed < room.warningTime)
        {
            ShowMarks(prefabs, positions, elapsed / room.warningTime);
            yield return null;
            elapsed += Time.deltaTime;
        }

        ClearMarks();

        for (int i = 0; i < prefabs.Count; i++)
        {
            if (summonedLevel > 0)
            {
                Summon(prefabs[i], positions[i], summonedLevel);
                continue;
            }

            CreateEnemy(prefabs[i], positions[i]);
        }

        groupsSpawning = Mathf.Max(0, groupsSpawning - 1);
        CombatDebug.GroupSpawned();
    }

    // Crea al momento un enemigo de la sala, con un nivel cercano al suyo. Los jefes, justo ese
    public EnemyCombat CreateEnemy(GameObject prefab, Vector2 position)
    {
        EnemyCombat enemy = Instantiate(prefab, position, Quaternion.identity).GetComponent<EnemyCombat>();
        enemy.name = prefab.name;
        int level = RunManager.Instance.GetEnemyLevel(enemy.IsBoss);
        EnemyStats stats = enemy.GetComponent<EnemyStats>();
        enemy.FocusReward = stats.roomCost * focusPerUnit;
        stats.InitializeFromLevel(enemy.IsBoss ? level : SOProgression.Current.RollEnemyLevel(level));
        return enemy;
    }

    // Crea al momento un invocado de un jefe: con ese nivel y sin recompensas
    public EnemyCombat Summon(GameObject prefab, Vector2 position, int level)
    {
        EnemyCombat enemy = Instantiate(prefab, position, Quaternion.identity).GetComponent<EnemyCombat>();
        enemy.givesRewards = false;
        enemy.GetComponent<EnemyStats>().InitializeFromLevel(level);
        return enemy;
    }

    /*
     * Mata a todos los enemigos vivos. Recorre una copia: al morir salen de Alive, y
     * una lista no se puede cambiar mientras se recorre.
     */
    public void KillAll()
    {
        foreach (EnemyCombat enemy in new List<EnemyCombat>(EnemyCombat.Alive))
            enemy.health.Kill();
    }

    /*
     * Los que atacan de lejos (EnemyStats.spawnsHidden), fuera de lo que ve la cámara. En una sala
     * que cabe casi entera en la pantalla puede no haber sitio: entonces, lo más lejos posible.
     */
    public Vector2 FindPosition(GameObject prefab, List<Vector2> used)
    {
        if (!prefab.GetComponent<EnemyStats>().spawnsHidden)
            return FindPosition(used);

        Vector2 min = ClampInside(Vector2.negativeInfinity, WallMargin);
        Vector2 max = ClampInside(Vector2.positiveInfinity, WallMargin);
        Vector2 best = Vector2.zero;
        float bestDistance = 0f;

        for (int i = 0; i < PositionAttempts; i++)
        {
            Vector2 point = new Vector2(Random.Range(min.x, max.x), Random.Range(min.y, max.y));
            float distance = Vector2.Distance(point, player.position);

            if (distance < room.minPlayerDistance || Map.Overlaps(point, ObstacleMargin) || used.Exists(other => Vector2.Distance(other, point) < EnemySpacing))
                continue;

            if (!IsOnCamera(point, RoomMap.GetHalf(prefab.transform)))
                return point;

            if (distance > bestDistance)
            {
                bestDistance = distance;
                best = point;
            }
        }

        return bestDistance > 0f ? best : FindPosition(used);
    }

    // Si se ve alguna parte de un cuerpo en ese punto
    public static bool IsOnCamera(Vector2 point, float half)
    {
        Camera cam = Camera.main;
        Vector2 offset = point - (Vector2)cam.transform.position;
        return Mathf.Abs(offset.x) < (cam.orthographicSize * cam.aspect) + half && Mathf.Abs(offset.y) < cam.orthographicSize + half;
    }

    /*
     * Prueba puntos al azar alrededor del jugador hasta dar con uno dentro de la sala
     * y separado de los demás y de los muros. Si no lo encuentra, usa el más alejado del jugador.
     */
    public Vector2 FindPosition(List<Vector2> used)
    {
        Bounds bounds = area.bounds;
        Vector2 min = (Vector2)bounds.min + Vector2.one * WallMargin;
        Vector2 max = (Vector2)bounds.max - Vector2.one * WallMargin;
        Vector2 center = player.position;
        Vector2 best = Map.PushOut(bounds.center, ObstacleMargin);

        for (int i = 0; i < PositionAttempts; i++)
        {
            float angle = Random.Range(0f, 2f * Mathf.PI);
            float distance = Random.Range(room.minPlayerDistance, room.maxPlayerDistance);
            Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;

            // Un punto fuera de la sala se lleva a la pared, y puede quedar demasiado cerca
            point = Vector2.Max(min, Vector2.Min(max, point));

            if (Map.Overlaps(point, ObstacleMargin))
                continue;

            bool farFromPlayer = Vector2.Distance(point, center) >= room.minPlayerDistance;
            bool farFromOthers = !used.Exists(other => Vector2.Distance(other, point) < EnemySpacing);

            if (farFromPlayer && farFromOthers)
                return point;

            if (Vector2.Distance(point, center) > Vector2.Distance(best, center))
                best = point;
        }

        return best;
    }

    // =========================
    // MARCAS Y TEXTO
    // =========================

    /*
     * Cuadrado que crece hasta el tamaño del enemigo. progress va de 0 a 1.
     */
    private void ShowMarks(List<GameObject> prefabs, List<Vector2> positions, float progress)
    {
        while (marks.Count < prefabs.Count)
            marks.Add(AttackVisuals.CreateBox(transform));

        for (int i = 0; i < prefabs.Count; i++)
        {
            Vector2 size = prefabs[i].transform.localScale * Mathf.Lerp(0.2f, 1f, progress);
            AttackVisuals.Place(marks[i], positions[i], size, 0f);
            marks[i].color = markColor;
            AttackVisuals.SetAlpha(marks[i], Mathf.Lerp(0.2f, 0.7f, progress));
        }
    }

    private void ClearMarks()
    {
        foreach (SpriteRenderer mark in marks)
            Destroy(mark.gameObject);

        marks.Clear();
    }

    private void BuildText()
    {
        RectTransform canvas = CreateRect("RoomText", null);
        AddCanvas(canvas.gameObject, SortingOrder);

        RectTransform rect = CreateRect("Text", canvas);
        Place(rect, Vector2.one, new Vector2(-30f, -20f), new Vector2(600f, 140f));
        text = AddText(rect, 34f, TextAlignmentOptions.TopRight);
        text.text = "";
        shownText = "";
    }
}
