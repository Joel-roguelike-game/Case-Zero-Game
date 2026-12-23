using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UIBuilder;

/*
 * RoomWaves
 *
 * Oleadas de la sala:
 * - Marca en el suelo dónde aparecerá cada enemigo y después los crea.
 * - Espera a que no quede ninguno vivo y pasa a la siguiente oleada.
 * - Tras la última, da la sala por completada (IsCleared).
 *
 * Se crea sola al cargar una escena con jugador y sala, con las oleadas de
 * Resources/RoomWaves_Test. Los enemigos colocados en la escena se desactivan.
 */
public class RoomWaves : MonoBehaviour
{
    private const string DefaultWaves = "RoomWaves_Test";

    // Por encima del HUD y por debajo de los menús
    private const int SortingOrder = 50;
    private const int PositionAttempts = 30;

    // Separación con las paredes y entre enemigos que aparecen a la vez
    private const float WallMargin = 2f;
    private const float EnemySpacing = 2.5f;

    public SORoomWaves waves;
    public BoxCollider2D room;
    public Color markColor = new Color(0.6f, 0.1f, 0.8f);

    public int CurrentWave { get; private set; }
    public int TotalWaves => waves.waves.Count;
    public bool IsCleared { get; private set; }

    private Transform player;
    private readonly List<SpriteRenderer> marks = new();

    private TextMeshProUGUI text;
    private string shownText;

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

    // Reiniciar la run recarga la escena, y con ella las oleadas
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        CreateInScene();
    }

    private static void CreateInScene()
    {
        PlayerMovement movement = FindFirstObjectByType<PlayerMovement>();
        SORoomWaves config = Resources.Load<SORoomWaves>(DefaultWaves);

        if (movement == null || movement.roomCollider == null || config == null)
            return;

        // Si la escena ya trae las suyas, se usan esas
        if (FindFirstObjectByType<RoomWaves>() != null)
            return;

        RoomWaves created = new GameObject("RoomWaves").AddComponent<RoomWaves>();
        created.waves = config;
        created.room = movement.roomCollider;
    }

    private void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;

        // Copia: al desactivar un enemigo sale de la lista
        foreach (EnemyCombat enemy in new List<EnemyCombat>(EnemyCombat.Alive))
            enemy.gameObject.SetActive(false);

        BuildText();
        StartWaves();
    }

    private void Update()
    {
        string current = "";

        if (IsCleared)
            current = "Sala completada";
        else if (CurrentWave > 0)
            current = $"Oleada {CurrentWave}/{TotalWaves}\nEnemigos: {EnemyCombat.Alive.Count}";

        // Cambiar un texto obliga a redibujarlo: solo cuando hace falta
        if (current == shownText)
            return;

        shownText = current;
        text.text = current;
    }

    // =========================
    // OLEADAS
    // =========================

    /*
     * Empieza desde la primera oleada.
     */
    public void StartWaves()
    {
        StopWaves();
        StartCoroutine(WavesRoutine());
    }

    public void StopWaves()
    {
        StopAllCoroutines();
        ClearMarks();
        CurrentWave = 0;
        IsCleared = false;
    }

    /*
     * Las esperas usan el tiempo del juego: se detienen en la pausa y en el menú.
     */
    private IEnumerator WavesRoutine()
    {
        yield return new WaitForSeconds(waves.startDelay);

        for (int i = 0; i < TotalWaves; i++)
        {
            if (i > 0)
                yield return new WaitForSeconds(waves.timeBetweenWaves);

            yield return SpawnWave(waves.waves[i], i + 1);

            // También cuentan los enemigos que invoca el Necromancer
            while (EnemyCombat.Alive.Count > 0)
                yield return null;
        }

        IsCleared = true;
        CombatDebug.WavesCleared(this);
    }

    private IEnumerator SpawnWave(SORoomWaves.Wave wave, int number)
    {
        List<GameObject> prefabs = new();
        List<Vector2> positions = new();

        foreach (SORoomWaves.EnemyGroup group in wave.groups)
        {
            for (int i = 0; i < group.count; i++)
            {
                prefabs.Add(group.prefab);
                positions.Add(FindPosition(positions));
            }
        }

        CombatDebug.WaveMarked(this, positions);

        float elapsed = 0f;

        while (elapsed < waves.warningTime)
        {
            ShowMarks(prefabs, positions, elapsed / waves.warningTime);
            yield return null;
            elapsed += Time.deltaTime;
        }

        ClearMarks();

        for (int i = 0; i < prefabs.Count; i++)
        {
            GameObject enemy = Instantiate(prefabs[i], positions[i], Quaternion.identity);
            enemy.name = prefabs[i].name;
        }

        CurrentWave = number;
        CombatDebug.WaveSpawned(this, prefabs.Count);
    }

    /*
     * Prueba puntos al azar alrededor del jugador hasta dar con uno dentro de la sala
     * y separado de los demás. Si no lo encuentra, usa el más alejado del jugador.
     */
    private Vector2 FindPosition(List<Vector2> used)
    {
        Bounds bounds = room.bounds;
        Vector2 min = (Vector2)bounds.min + Vector2.one * WallMargin;
        Vector2 max = (Vector2)bounds.max - Vector2.one * WallMargin;
        Vector2 center = player.position;
        Vector2 best = bounds.center;

        for (int i = 0; i < PositionAttempts; i++)
        {
            float angle = Random.Range(0f, 2f * Mathf.PI);
            float distance = Random.Range(waves.minPlayerDistance, waves.maxPlayerDistance);
            Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;

            // Un punto fuera de la sala se lleva a la pared, y puede quedar demasiado cerca
            point = Vector2.Max(min, Vector2.Min(max, point));

            bool farFromPlayer = Vector2.Distance(point, center) >= waves.minPlayerDistance;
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
        RectTransform canvas = CreateRect("WavesText", null);
        AddCanvas(canvas.gameObject, SortingOrder);

        RectTransform rect = CreateRect("Text", canvas);
        Place(rect, Vector2.one, new Vector2(-30f, -20f), new Vector2(500f, 100f));
        text = AddText(rect, 34f, TextAlignmentOptions.TopRight);
        text.text = "";
        shownText = "";
    }
}
