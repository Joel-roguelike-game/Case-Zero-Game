using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/*
 * SOEnemyGroups
 *
 * Los grupos de enemigos que pueden salir juntos (Resources/EnemyGroups). Las salas no eligen
 * enemigos sueltos: piden un grupo de un tamaño, y así siempre salen combinaciones pensadas.
 *
 * El tamaño no es cuántos son, sino lo que cuentan: Abomination, Necromancer y Kamikaze
 * valen por 2 (EnemyStats.roomCost). Los grupos que llevan alguno son los pesados, y salen menos.
 *
 * Desde el piso mixedFromFloor, en una oleada de combate no pueden contar todos lo mismo (PickWave).
 *
 * Los que llevan un enemigo propio de una facción solo salen contra ella y con cierta Obsesión.
 */
[CreateAssetMenu(fileName = "EnemyGroups", menuName = "Rooms/Enemy Groups")]
public class SOEnemyGroups : ScriptableObject
{
    private const string AssetName = "EnemyGroups";
    private const int MinPart = 3;

    [Serializable]
    public class Entry
    {
        public GameObject prefab;
        public int count = 1;
    }

    [Serializable]
    public class Group
    {
        public List<Entry> enemies = new();

        [Tooltip("Con 0 sale siempre. Con más, solo contra su facción y desde ese nivel de Obsesión.")]
        public int minObsession;
        public Faction faction;
        [Tooltip("En una oleada grande se juntan varios grupos: de todos los que lo tienen puesto, solo uno.")]
        public bool oncePerWave;

        public bool IsFromFaction => minObsession > 0;
        public bool IsAvailable => !IsFromFaction || (RunManager.Instance.Faction == faction && RunManager.Instance.Obsession >= minObsession);

        public int Size
        {
            get
            {
                int size = 0;

                foreach (Entry entry in enemies)
                    size += GetCost(entry.prefab) * entry.count;

                return size;
            }
        }

        public bool IsHeavy => enemies.Exists(entry => GetCost(entry.prefab) > 1);
    }

    [Tooltip("Probabilidad de que un grupo lleve alguno de los que cuentan como 2.")]
    [Range(0f, 1f)] public float heavyChance = 0.25f;
    [Tooltip("Probabilidad de que un grupo lleve enemigos propios de la facción, si la Obsesión lo permite.")]
    [Range(0f, 1f)] public float factionChance = 0.4f;
    [Tooltip("Desde este piso, los enemigos de una oleada de combate no pueden contar todos lo mismo.")]
    public int mixedFromFloor = 4;
    public List<Group> groups = new();

    private static SOEnemyGroups current;

    public static SOEnemyGroups Current
    {
        get
        {
            if (current == null)
                current = Resources.Load<SOEnemyGroups>(AssetName);

            return current;
        }
    }

    // Por cuántos cuenta un enemigo
    public static int GetCost(GameObject prefab) => prefab.GetComponent<EnemyStats>().roomCost;

    /*
     * Reparte total entre varios grupos, lo más igual posible. Los más grandes van al final: la
     * sala va a más. Ninguno baja de 2, así que con pocos enemigos puede haber menos grupos.
     */
    public static List<int> Split(int total, int parts)
    {
        parts = Mathf.Clamp(parts, 1, Mathf.Max(1, total / 2));
        List<int> sizes = new();

        // Lo que sobra al dividir, uno a cada uno de los últimos
        for (int i = 0; i < parts; i++)
            sizes.Add((total / parts) + (i >= parts - (total % parts) ? 1 : 0));

        return sizes;
    }

    /*
     * Los enemigos de un grupo al azar de ese tamaño. Si es más grande que todos los de la lista,
     * junta varios de MinPart o más, partidos al azar: así una oleada grande casi nunca se repite.
     */
    public List<GameObject> Pick(int size)
    {
        List<GameObject> picked = new();
        HashSet<Group> used = new();
        int largest = 0;

        foreach (Group group in groups)
            largest = Mathf.Max(largest, group.Size);

        while (size > 0)
        {
            // El máximo de Random.Range no entra. Al resto también le queda al menos MinPart
            int part = size > largest ? Random.Range(MinPart, Mathf.Min(largest, size - MinPart) + 1) : size;
            Group group = PickGroup(part, used);

            if (group == null)
            {
                Debug.LogError($"[SOEnemyGroups] No hay ningún grupo de tamaño {part}");
                break;
            }

            used.Add(group);

            foreach (Entry entry in group.enemies)
                for (int i = 0; i < entry.count; i++)
                    picked.Add(entry.prefab);

            size -= part;
        }

        return picked;
    }

    /*
     * Lo mismo, para una oleada de combate. Si todos cuentan 1 y ya toca mezclar, uno pesado al azar
     * ocupa el sitio de dos: sigue contando lo mismo. Se van primero los comunes y, de esos, los más
     * repetidos, para no quitar a los propios de la facción. Con menos de 3 no se puede mezclar.
     */
    public List<GameObject> PickWave(int size)
    {
        List<GameObject> picked = Pick(size);

        if (RunManager.Instance.Floor < mixedFromFloor || size < 3 || picked.Exists(prefab => GetCost(prefab) > 1))
            return picked;

        List<GameObject> common = groups.Where(group => !group.IsFromFaction).SelectMany(group => group.enemies).Select(entry => entry.prefab).Distinct().ToList();
        List<GameObject> heavy = common.FindAll(prefab => GetCost(prefab) == 2);

        for (int i = 0; i < 2; i++)
            picked.Remove(picked.OrderByDescending(common.Contains).ThenByDescending(prefab => picked.Count(other => other == prefab)).First());

        picked.Add(heavy[Random.Range(0, heavy.Count)]);
        return picked;
    }

    // Primero se sortea si es de la facción o pesado y después cuál: añadir grupos no cambia lo raros que son
    private Group PickGroup(int size, HashSet<Group> used)
    {
        bool onceUsed = false;

        foreach (Group group in used)
            onceUsed |= group.oncePerWave;

        List<Group> possible = groups.FindAll(group => group.Size == size && group.IsAvailable && !(group.oncePerWave && onceUsed));
        List<Group> special = possible.FindAll(group => group.IsFromFaction);

        if (special.Count > 0 && Random.value < factionChance)
            return special[Random.Range(0, special.Count)];

        List<Group> heavy = possible.FindAll(group => !group.IsFromFaction && group.IsHeavy);
        List<Group> light = possible.FindAll(group => !group.IsFromFaction && !group.IsHeavy);
        List<Group> options = heavy.Count > 0 && (light.Count == 0 || Random.value < heavyChance) ? heavy : light;
        return options.Count > 0 ? options[Random.Range(0, options.Count)] : null;
    }
}
