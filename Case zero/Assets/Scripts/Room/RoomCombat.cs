using System;
using System.Collections;
using System.Collections.Generic;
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
 * - Colocar a veces bloques con munición u oro junto a las paredes al empezar.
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
    private const int PositionAttempts = 30;

    // Separación con las paredes y entre enemigos que aparecen a la vez
    private const float WallMargin = 2f;

    // Más que WallMargin: pegados a la esquina, el HUD taparía los bloques
    private const float BlockMargin = 3f;
    private const float EnemySpacing = 2.5f;

    public SORoom room;
    public BoxCollider2D area;
    public Color markColor = new Color(0.6f, 0.1f, 0.8f);

    public bool IsCleared { get; private set; }

    // A esta sala le ha tocado uno de los maletines del piso. Lo decide RunManager antes de
    // empezarla
    public bool HasExtraCase { get; set; }

    // Hay algún grupo marcado en el suelo que todavía no ha aparecido
    public bool IsSpawning => groupsSpawning > 0;

    public event Action Cleared;

    private int groupsSpawning;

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
        text.text = current == "" ? "" : $"Objetivo actual:\n{current}";
    }

    /*
     * Una embestida que empieza pegada a la pared puede atravesarla. Un enemigo fuera
     * de la sala no se podría matar, y una sala de combate no terminaría nunca.
     */
    private void FixedUpdate()
    {
        foreach (EnemyCombat enemy in EnemyCombat.Alive)
        {
            Vector3 position = enemy.transform.position;
            Vector2 inside = ClampInside(position, 0f);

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

    /*
     * Empieza la sala desde el principio.
     */
    public void StartRoom()
    {
        StopRoom();
        CombatClock.Pause();
        ClearBlocks();
        ClearInteractables();

        int blocks = room.hasBlocks ? RollBlockCount() : 0;

        if (blocks > 0)
            SpawnBlocks(blocks);

        CombatEvents.OnRoomStarted?.Invoke();
        StartCoroutine(RoomRoutine());
    }

    /*
     * Probabilidades de Joel: nada, 30 %; 1 o 2, 35 %; 3, 20 %; 4 o 5, 10 %; 6, 5 %.
     * Dentro de cada pareja, las dos cantidades salen igual.
     */
    public static int RollBlockCount()
    {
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
     * Cada bloque va a una esquina libre, elegida al azar. Con las 4 ocupadas, los demás
     * van a la mitad de las paredes izquierda y derecha: caben 6. Sin content, cada uno
     * lleva algo al azar.
     */
    public void SpawnBlocks(int count, BlockContent? content = null)
    {
        List<Vector2> free = GetCorners(BlockMargin);
        List<Vector2> sides = new() { (free[0] + free[1]) / 2f, (free[2] + free[3]) / 2f };
        List<Vector2> positions = new();

        while (positions.Count < count && free.Count > 0)
        {
            int index = Random.Range(0, free.Count);
            positions.Add(free[index]);
            BreakableBlock.Create(free[index], content ?? BreakableBlock.RollContent());

            // Sitio ocupado: no puede volver a salir
            free.RemoveAt(index);

            if (free.Count == 0)
            {
                free.AddRange(sides);
                sides.Clear();
            }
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
     * Añade a la sala en marcha cajas que solo llevan munición, en esquinas al azar. totalPart es
     * la parte de la munición máxima que se reparten; con 0, cada una lleva lo normal.
     * Si no queda ninguna esquina libre, la caja sale al lado de otra.
     */
    public void AddAmmoBlocks(int count, float totalPart = 0f)
    {
        List<Vector2> taken = new();

        foreach (BreakableBlock block in FindObjectsByType<BreakableBlock>(FindObjectsSortMode.None))
            taken.Add(block.transform.position);

        for (int i = 0; i < count; i++)
        {
            List<Vector2> corners = GetCorners(BlockMargin);
            List<Vector2> free = corners.FindAll(corner => !taken.Exists(other => Vector2.Distance(corner, other) < 1f));
            Vector2 position = free.Count > 0
                ? free[Random.Range(0, free.Count)]
                : ClampInside(corners[Random.Range(0, corners.Count)] + (Random.insideUnitCircle.normalized * 2f), 1f);

            taken.Add(position);
            BreakableBlock.Create(position, BlockContent.Ammo, totalPart / count);
        }
    }

    // Bloques, munición y oro sin recoger
    public static void ClearBlocks()
    {
        foreach (BreakableBlock block in FindObjectsByType<BreakableBlock>(FindObjectsSortMode.None))
            Destroy(block.gameObject);

        foreach (Pickup pickup in FindObjectsByType<Pickup>(FindObjectsSortMode.None))
            Destroy(pickup.gameObject);
    }

    // Vendedor y demás. Las puertas no: las quita RunManager
    public static void ClearInteractables()
    {
        foreach (Interactable item in FindObjectsByType<Interactable>(FindObjectsSortMode.None))
            if (item is not RoomDoor)
                Destroy(item.gameObject);
    }

    public void StopRoom()
    {
        StopAllCoroutines();
        groupsSpawning = 0;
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
        StopRoom();
        CombatClock.Pause();
        IsCleared = true;

        if (HasExtraCase || room.alwaysHasCase)
            Briefcase.Create(area.bounds.center, room.caseGold);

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
     * Marca el sitio de cada enemigo, espera warningTime y los crea. Cada uno tiene un nivel
     * cercano al de la sala; los jefes, justo el suyo.
     * Con summonedLevel son invocados de un jefe: tienen ese nivel y no dan nada, como los
     * del Necromancer.
     */
    public IEnumerator SpawnGroup(List<GameObject> prefabs, int summonedLevel = 0)
    {
        List<Vector2> positions = new();

        for (int i = 0; i < prefabs.Count; i++)
            positions.Add(FindPosition(positions));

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

            GameObject enemy = Instantiate(prefabs[i], positions[i], Quaternion.identity);
            enemy.name = prefabs[i].name;
            bool isBoss = enemy.GetComponent<Boss>() != null;
            int level = RunManager.Instance.GetEnemyLevel(isBoss);
            enemy.GetComponent<EnemyStats>().InitializeFromLevel(isBoss ? level : SOProgression.Current.RollEnemyLevel(level));
        }

        groupsSpawning = Mathf.Max(0, groupsSpawning - 1);
        CombatDebug.GroupSpawned();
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
     * Prueba puntos al azar alrededor del jugador hasta dar con uno dentro de la sala
     * y separado de los demás. Si no lo encuentra, usa el más alejado del jugador.
     */
    private Vector2 FindPosition(List<Vector2> used)
    {
        Bounds bounds = area.bounds;
        Vector2 min = (Vector2)bounds.min + Vector2.one * WallMargin;
        Vector2 max = (Vector2)bounds.max - Vector2.one * WallMargin;
        Vector2 center = player.position;
        Vector2 best = bounds.center;

        for (int i = 0; i < PositionAttempts; i++)
        {
            float angle = Random.Range(0f, 2f * Mathf.PI);
            float distance = Random.Range(room.minPlayerDistance, room.maxPlayerDistance);
            Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;

            // Un punto fuera de la sala se lleva a la pared, y puede quedar demasiado cerca
            point = Vector2.Max(min, Vector2.Min(max, point));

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
