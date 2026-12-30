using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * RoomMap
 *
 * La forma de la sala actual. Le da su tamaño, crea sus muros y responde a lo que preguntan los
 * demás:
 * - Si algo tapa la línea entre dos puntos (Blocks, CanReach).
 * - Cuánto se puede avanzar sin chocar (GetFreeDistance).
 * - Por dónde ir para rodear los muros (Walk).
 * - Qué sitios están libres (Overlaps, PushOut, FindFreePoint).
 * - Hacia dónde rebota algo (Bounce) y qué parte de la sala se ve desde un punto (GetVisibleArea).
 * También rompe los muros (BreakRandomGroup).
 *
 * Los muros son rectángulos rectos y todo se calcula con ellos, sin la física: los enemigos son
 * triggers y se mueven cambiando su posición, así que un collider no los pararía. El collider de
 * cada muro es solo para el jugador.
 *
 * Un cuerpo de medio lado half cabe donde cabría un punto si los muros fueran half más grandes. Por
 * eso casi todo recibe half: 0 para una línea, y la mitad de su tamaño para un enemigo.
 *
 * Lo crea RunManager. Sin muros, todo responde que hay paso libre.
 */
public class RoomMap : MonoBehaviour
{
    // Por encima de los avisos de los ataques (85) y por debajo de las barras (90)
    private const int WallOrder = 88;
    private const float BorderWidth = 0.08f;
    private static readonly Color WallColor = Color.black;
    private static readonly Color BorderColor = new Color(0.35f, 0.33f, 0.32f);

    // Tocar un muro no es chocar con él
    private const float Skin = 0.02f;

    // Lo que se separan de las esquinas al rodearlas
    private const float CornerGap = 0.05f;
    private const int FreePointAttempts = 40;

    // Quien avanza menos de esta parte del paso al huir está acorralado
    private const float MinFleePart = 0.3f;

    // Más rebotes en un solo frame no llegan a verse
    private const int MaxBounces = 4;
    private const float BreakTime = 0.6f;

    public static RoomMap Current { get; private set; }

    private class Graph
    {
        public readonly List<Vector2> nodes = new();

        // Lo que hay de uno a otro. Infinito si no se ven
        public float[,] distances;
    }

    // La forma actual. null, la común
    public SORoomLayout Layout { get; private set; }

    // En coordenadas del mundo
    public IReadOnlyList<Rect> Obstacles => obstacles;
    private readonly List<Rect> obstacles = new();

    // Sus objetos, en el mismo orden
    private readonly List<GameObject> wallObjects = new();

    // Uno por tamaño de enemigo: donde cabe uno pequeño puede no caber uno grande
    private readonly Dictionary<float, Graph> graphs = new();

    private BoxCollider2D area;
    private Transform scenery;
    private Vector3 commonScale;
    private Vector2 commonSize;
    private Transform walls;

    // area es el suelo por el que se puede andar. Su padre lleva también el dibujo y los límites
    public void Init(BoxCollider2D area)
    {
        Current = this;
        this.area = area;
        scenery = area.transform.parent;
        commonScale = scenery.localScale;
        commonSize = area.bounds.size;
    }

    // =========================
    // FORMA
    // =========================

    /*
     * Cambia el tamaño escalando toda la escenografía: suelo, límites y dibujo van juntos. Con null
     * vuelve a la común.
     */
    public void Apply(SORoomLayout layout)
    {
        Layout = layout;
        Vector2 size = layout != null ? layout.size : commonSize;
        scenery.localScale = new Vector3(commonScale.x * size.x / commonSize.x, commonScale.y * size.y / commonSize.y, commonScale.z);

        // Sin esto, los bounds serían los de antes hasta el siguiente paso de la física
        Physics2D.SyncTransforms();

        if (walls != null)
        {
            walls.gameObject.SetActive(false);
            Destroy(walls.gameObject);
        }

        obstacles.Clear();
        wallObjects.Clear();
        graphs.Clear();
        walls = new GameObject("Walls").transform;
        walls.position = area.bounds.center;

        if (layout == null)
            return;

        foreach (Rect wall in layout.obstacles)
        {
            Rect rect = new Rect(wall.position + (Vector2)area.bounds.center, wall.size);
            obstacles.Add(rect);
            CreateWall(rect);
        }
    }

    private void CreateWall(Rect rect)
    {
        GameObject wall = new GameObject("Wall");
        wall.transform.SetParent(walls, false);
        wall.transform.position = rect.center;
        wall.AddComponent<BoxCollider2D>().size = rect.size;

        // El borde, por debajo de todos los muros: así no se ve entre dos que se tocan
        AddVisual(wall.transform, rect.center, rect.size + (Vector2.one * (BorderWidth * 2f)), BorderColor, WallOrder - 1);
        AddVisual(wall.transform, rect.center, rect.size, WallColor, WallOrder);
        wallObjects.Add(wall);
    }

    /*
     * Rompe un muro al azar con todos los que toca, como la barra y el palo de una T. Deja de
     * tapar y de parar al momento, aunque se vea desaparecer poco a poco.
     */
    public void BreakRandomGroup()
    {
        if (obstacles.Count == 0)
            return;

        List<int> group = new() { Random.Range(0, obstacles.Count) };

        // La lista crece mientras se recorre: así llega también a los que tocan a otros del grupo
        for (int i = 0; i < group.Count; i++)
            for (int other = 0; other < obstacles.Count; other++)
                if (!group.Contains(other) && Grow(obstacles[group[i]], CornerGap).Overlaps(obstacles[other]))
                    group.Add(other);

        // Del último al primero: quitar uno mueve a los siguientes
        group.Sort();

        for (int i = group.Count - 1; i >= 0; i--)
        {
            GameObject wall = wallObjects[group[i]];
            wall.GetComponent<Collider2D>().enabled = false;
            StartCoroutine(FadeWall(wall));
            wallObjects.RemoveAt(group[i]);
            obstacles.RemoveAt(group[i]);
        }

        // Los caminos rodeaban los que ya no están
        graphs.Clear();
    }

    private static IEnumerator FadeWall(GameObject wall)
    {
        SpriteRenderer[] visuals = wall.GetComponentsInChildren<SpriteRenderer>();

        // Al cambiar de sala se destruye antes de acabar
        for (float elapsed = 0f; elapsed < BreakTime && wall != null; elapsed += Time.deltaTime)
        {
            float progress = elapsed / BreakTime;

            foreach (SpriteRenderer visual in visuals)
                visual.color = Color.Lerp(Color.white, new Color(1f, 0.3f, 0.2f, 0f), progress);

            yield return null;
        }

        if (wall != null)
            Destroy(wall);
    }

    private static void AddVisual(Transform parent, Vector2 center, Vector2 size, Color color, int order)
    {
        SpriteRenderer visual = AttackVisuals.CreateBox(parent);
        AttackVisuals.Place(visual, center, size, 0f);
        visual.color = color;
        visual.sortingOrder = order;
    }

    // =========================
    // VISIÓN Y CHOQUES
    // =========================

    // Si algún muro corta la línea entre dos puntos
    public bool Blocks(Vector2 from, Vector2 to)
    {
        return !IsClear(from, to, 0f);
    }

    /*
     * Si desde un punto se ve alguna parte de un cuerpo: su centro o una de sus esquinas. Las
     * esquinas, algo hacia dentro: quien se apoya en un muro lo toca con ellas.
     */
    public bool CanReach(Vector2 from, Bounds body)
    {
        if (obstacles.Count == 0)
            return true;

        Vector2 center = body.center;
        Vector2 extents = (Vector2)body.extents - (Vector2.one * CornerGap);

        return !Blocks(from, center) ||
               !Blocks(from, center + extents) ||
               !Blocks(from, center - extents) ||
               !Blocks(from, center + new Vector2(extents.x, -extents.y)) ||
               !Blocks(from, center + new Vector2(-extents.x, extents.y));
    }

    // Cuánto puede avanzar un cuerpo antes de chocar con un muro, hasta distance
    public float GetFreeDistance(Vector2 from, Vector2 direction, float distance, float half)
    {
        float free = distance;

        foreach (Rect wall in obstacles)
            free = Mathf.Min(free, GetEntry(from, direction * distance, Grow(wall, half - Skin)) * distance);

        return free;
    }

    // Cuánto puede avanzar un cuerpo antes de llegar al borde de la sala, sin contar los muros
    public float GetRoomDistance(Vector2 from, Vector2 direction, float half)
    {
        Bounds bounds = area.bounds;
        float distance = float.PositiveInfinity;

        for (int axis = 0; axis < 2; axis++)
        {
            if (Mathf.Abs(direction[axis]) < 0.00001f)
                continue;

            float edge = direction[axis] > 0f ? bounds.max[axis] - half : bounds.min[axis] + half;
            distance = Mathf.Min(distance, (edge - from[axis]) / direction[axis]);
        }

        return Mathf.Max(0f, distance);
    }

    /*
     * Si un cuerpo que embiste en línea recta toca al objetivo antes que a un muro. No es lo mismo
     * que verlo: por la esquina de un muro se ve, pero el cuerpo puede no caber.
     */
    public bool CanDash(Vector2 from, Bounds target, float half)
    {
        if (obstacles.Count == 0)
            return true;

        // Se tocan cuando el centro entra en el objetivo agrandado. Algo menos: rozarlo no basta
        Rect body = Grow(new Rect(target.min, target.size), half - CornerGap);
        Vector2 path = (Vector2)target.center - from;
        float distance = path.magnitude * GetEntry(from, path, body);
        return GetFreeDistance(from, path.normalized, distance, half) >= distance;
    }

    private bool IsClear(Vector2 from, Vector2 to, float half)
    {
        foreach (Rect wall in obstacles)
            if (GetEntry(from, to - from, Grow(wall, half - Skin)) < 1f)
                return false;

        return true;
    }

    /*
     * En qué parte de path, de 0 a 1, se entra en el rectángulo. 1 si no se entra.
     *
     * Dentro del rectángulo se está a la vez entre sus lados izquierdo y derecho, y entre el de
     * abajo y el de arriba. Se calcula cuándo empieza y termina cada cosa: se entra al empezar la
     * última, si para entonces no ha terminado la otra.
     */
    private static float GetEntry(Vector2 from, Vector2 path, Rect rect) => GetEntry(from, path, rect, out _);

    // side es el eje por el que entra: 0, por un lado; 1, por arriba o por abajo; -1, ya estaba dentro
    private static float GetEntry(Vector2 from, Vector2 path, Rect rect, out int side)
    {
        side = -1;
        float enter = 0f;
        float exit = 1f;

        for (int axis = 0; axis < 2; axis++)
        {
            float start = from[axis];
            float move = path[axis];

            if (Mathf.Abs(move) < 0.00001f)
            {
                if (start <= rect.min[axis] || start >= rect.max[axis])
                    return 1f;

                continue;
            }

            float first = (rect.min[axis] - start) / move;
            float second = (rect.max[axis] - start) / move;
            float begin = Mathf.Min(first, second);

            if (begin >= enter)
            {
                enter = begin;
                side = axis;
            }

            exit = Mathf.Min(exit, Mathf.Max(first, second));
        }

        return enter < exit ? enter : 1f;
    }

    /*
     * Mueve algo que rebota en los muros y en los bordes de la sala. Al chocar con un lado cambia
     * de sentido en ese eje y conserva el otro, y sigue con lo que le quedaba por recorrer.
     */
    public void Bounce(ref Vector2 position, ref Vector2 direction, float distance, float half)
    {
        Bounds bounds = area.bounds;

        for (int i = 0; i < MaxBounces && distance > 0f; i++)
        {
            Vector2 path = direction * distance;
            float nearest = 1f;
            int hitSide = -1;

            foreach (Rect wall in obstacles)
            {
                float entry = GetEntry(position, path, Grow(wall, half), out int side);

                // Uno en el que ya estaba no cuenta: sale por su propio pie
                if (side >= 0 && entry < nearest)
                {
                    nearest = entry;
                    hitSide = side;
                }
            }

            for (int axis = 0; axis < 2; axis++)
            {
                if (Mathf.Abs(path[axis]) < 0.00001f)
                    continue;

                float edge = path[axis] > 0f ? bounds.max[axis] - half : bounds.min[axis] + half;
                float entry = Mathf.Max(0f, (edge - position[axis]) / path[axis]);

                if (entry < nearest)
                {
                    nearest = entry;
                    hitSide = axis;
                }
            }

            position += path * nearest;

            if (hitSide < 0)
                return;

            distance *= 1f - nearest;
            direction[hitSide] = -direction[hitSide];

            // Un poco separado: justo en el borde, los decimales podrían dejarlo dentro
            position[hitSide] += Mathf.Sign(direction[hitSide]) * 0.001f;
        }
    }

    /*
     * El borde de lo que se ve desde un punto, en orden alrededor de él. El primero es el propio
     * punto. Lo que queda fuera es lo que tapan los muros.
     *
     * La vista solo cambia en las esquinas. Basta con lanzar una línea a cada una y otra a cada
     * lado, muy cerca: una choca con el muro y la otra pasa de largo.
     */
    public List<Vector2> GetVisibleArea(Vector2 from)
    {
        const float SideAngle = 0.0005f;
        List<float> angles = new();
        Bounds bounds = area.bounds;
        AddCorners(new Rect(bounds.min, bounds.size), corner => angles.Add(GetRadians(corner - from)));

        foreach (Rect wall in obstacles)
            AddCorners(Grow(wall, -Skin), corner =>
            {
                float angle = GetRadians(corner - from);
                angles.Add(angle - SideAngle);
                angles.Add(angle);
                angles.Add(angle + SideAngle);
            });

        angles.Sort();
        List<Vector2> points = new() { from };

        foreach (float angle in angles)
        {
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            points.Add(from + (direction * GetFreeDistance(from, direction, GetEdgeDistance(from, direction), 0f)));
        }

        return points;
    }

    private static void AddCorners(Rect rect, System.Action<Vector2> add)
    {
        add(rect.min);
        add(rect.max);
        add(new Vector2(rect.xMin, rect.yMax));
        add(new Vector2(rect.xMax, rect.yMin));
    }

    private static float GetRadians(Vector2 direction) => Mathf.Atan2(direction.y, direction.x);

    // Hasta el borde de la sala
    private float GetEdgeDistance(Vector2 from, Vector2 direction)
    {
        Bounds bounds = area.bounds;
        float distance = float.PositiveInfinity;

        for (int axis = 0; axis < 2; axis++)
            if (Mathf.Abs(direction[axis]) > 0.00001f)
                distance = Mathf.Min(distance, ((direction[axis] > 0f ? bounds.max[axis] : bounds.min[axis]) - from[axis]) / direction[axis]);

        return Mathf.Max(0f, distance);
    }

    private static Rect Grow(Rect rect, float amount)
    {
        return new Rect(rect.position - (Vector2.one * amount), rect.size + (Vector2.one * (amount * 2f)));
    }

    // =========================
    // SITIOS LIBRES
    // =========================

    // Si un cuerpo en ese punto pisaría algún muro
    public bool Overlaps(Vector2 point, float half)
    {
        return obstacles.Exists(wall => Grow(wall, half - Skin).Contains(point));
    }

    /*
     * El sitio libre más cercano, si pisa un muro. Se repite porque salir de uno puede meterlo en
     * otro, como en el rincón de una T.
     */
    public Vector2 PushOut(Vector2 point, float half)
    {
        for (int i = 0; i < 4 && Overlaps(point, half); i++)
            foreach (Rect wall in obstacles)
            {
                Rect grown = Grow(wall, half);

                if (!grown.Contains(point))
                    continue;

                float left = point.x - grown.xMin;
                float right = grown.xMax - point.x;
                float down = point.y - grown.yMin;
                float up = grown.yMax - point.y;
                float shortest = Mathf.Min(Mathf.Min(left, right), Mathf.Min(down, up));

                if (shortest == left)
                    point.x = grown.xMin;
                else if (shortest == right)
                    point.x = grown.xMax;
                else if (shortest == down)
                    point.y = grown.yMin;
                else
                    point.y = grown.yMax;
            }

        return point;
    }

    /*
     * Un sitio al azar a radius o menos de center, dentro de la sala, sin pisar un muro ni quedar
     * al otro lado de uno.
     */
    public Vector2 FindFreePoint(Vector2 center, float radius, float half)
    {
        for (int i = 0; i < FreePointAttempts; i++)
        {
            Vector2 point = center + (Random.insideUnitCircle * radius);

            if (IsInside(point, half) && !Overlaps(point, half) && !Blocks(center, point))
                return point;
        }

        return PushOut(center, half);
    }

    // Si un cuerpo cabe en ese punto: dentro de la sala y sin pisar un muro
    public bool IsFree(Vector2 point, float half) => IsInside(point, half) && !Overlaps(point, half);

    private bool IsInside(Vector2 point, float half)
    {
        Bounds bounds = area.bounds;
        return point.x >= bounds.min.x + half && point.x <= bounds.max.x - half &&
               point.y >= bounds.min.y + half && point.y <= bounds.max.y - half;
    }

    // =========================
    // CAMINOS
    // =========================

    public static float GetHalf(Transform body)
    {
        return Mathf.Max(body.localScale.x, body.localScale.y) / 2f;
    }

    // Acerca un enemigo a target, rodeando los muros
    public void Walk(Transform body, Vector2 target, float step)
    {
        Vector2 position = body.position;
        position = Vector2.MoveTowards(position, GetNextPoint(position, target, GetHalf(body)), step);
        body.position = new Vector3(position.x, position.y, body.position.z);
    }

    // Mueve a un enemigo sin buscar camino. Contra una pared o un muro se desliza por él
    public void Slide(Transform body, Vector2 move)
    {
        float half = GetHalf(body);
        Vector2 target = PushOut(RunManager.Instance.Combat.ClampInside((Vector2)body.position + move, half), half);
        body.position = new Vector3(target.x, target.y, body.position.z);
    }

    /*
     * Un paso para alejarse de un punto. Devuelve false si está acorralado: una pared o un muro le
     * quitan casi todo el paso.
     */
    public bool Flee(Transform body, Vector2 threat, float step)
    {
        Vector2 before = body.position;
        Vector2 away = before == threat ? Vector2.right : (before - threat).normalized;
        Slide(body, away * step);
        return Vector2.Dot((Vector2)body.position - before, away) >= step * MinFleePart;
    }

    /*
     * El primer punto del camino más corto: target si se puede ir recto, o la esquina por la que
     * hay que pasar antes.
     *
     * El camino más corto entre muros siempre va de esquina en esquina. Se busca con el algoritmo
     * de Dijkstra: cada vez se cierra la esquina abierta más cercana, y desde ella se mira si se
     * llega antes a las demás.
     */
    public Vector2 GetNextPoint(Vector2 from, Vector2 target, float half)
    {
        if (obstacles.Count == 0)
            return target;

        // Pegado a un muro cabe el jugador, pero no el centro de un enemigo más grande
        Vector2 start = PushOut(from, half);
        Vector2 end = PushOut(target, half);

        if (IsClear(start, end, half))
            return end;

        Graph graph = GetGraph(half);
        int count = graph.nodes.Count;
        float[] distances = new float[count];
        int[] first = new int[count];
        bool[] closed = new bool[count];

        for (int i = 0; i < count; i++)
        {
            distances[i] = GetDistance(start, graph.nodes[i], half);
            first[i] = i;
        }

        float best = float.PositiveInfinity;
        Vector2 next = end;

        while (true)
        {
            int current = -1;

            for (int i = 0; i < count; i++)
                if (!closed[i] && !float.IsInfinity(distances[i]) && (current < 0 || distances[i] < distances[current]))
                    current = i;

            // Ninguna abierta puede mejorar ya el camino encontrado
            if (current < 0 || distances[current] >= best)
                return next;

            closed[current] = true;
            float total = distances[current] + GetDistance(graph.nodes[current], end, half);

            if (total < best)
            {
                best = total;
                next = graph.nodes[first[current]];
            }

            // Con el margen, estar justo en una esquina no cuenta como tener que pasar por ella
            for (int i = 0; i < count; i++)
                if (!closed[i] && distances[current] + graph.distances[current, i] < distances[i] - 0.001f)
                {
                    distances[i] = distances[current] + graph.distances[current, i];
                    first[i] = first[current];
                }
        }
    }

    private float GetDistance(Vector2 from, Vector2 to, float half)
    {
        return IsClear(from, to, half) ? Vector2.Distance(from, to) : float.PositiveInfinity;
    }

    // Calcula ya los caminos de ese tamaño. En una sala con muchos muros se notaría a mitad de combate
    public void Prepare(float half)
    {
        if (obstacles.Count > 0)
            GetGraph(half);
    }

    // Las esquinas de los muros para ese tamaño. Se calcula una vez por sala: los muros no se mueven
    private Graph GetGraph(float half)
    {
        if (graphs.TryGetValue(half, out Graph graph))
            return graph;

        graph = new Graph();

        foreach (Rect wall in obstacles)
        {
            Rect grown = Grow(wall, half + CornerGap);

            foreach (Vector2 corner in new[] { grown.min, grown.max, new Vector2(grown.xMin, grown.yMax), new Vector2(grown.xMax, grown.yMin) })
                if (IsInside(corner, half) && !Overlaps(corner, half))
                    graph.nodes.Add(corner);
        }

        int count = graph.nodes.Count;
        graph.distances = new float[count, count];

        for (int i = 0; i < count; i++)
            for (int j = 0; j < count; j++)
                graph.distances[i, j] = GetDistance(graph.nodes[i], graph.nodes[j], half);

        graphs[half] = graph;
        return graph;
    }
}
