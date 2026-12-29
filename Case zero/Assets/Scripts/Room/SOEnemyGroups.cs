using System;
using System.Collections.Generic;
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
        int largest = 0;

        foreach (Group group in groups)
            largest = Mathf.Max(largest, group.Size);

        while (size > 0)
        {
            // El máximo de Random.Range no entra. Al resto también le queda al menos MinPart
            int part = size > largest ? Random.Range(MinPart, Mathf.Min(largest, size - MinPart) + 1) : size;
            Group group = PickGroup(part);

            if (group == null)
            {
                Debug.LogError($"[SOEnemyGroups] No hay ningún grupo de tamaño {part}");
                break;
            }

            foreach (Entry entry in group.enemies)
                for (int i = 0; i < entry.count; i++)
                    picked.Add(entry.prefab);

            size -= part;
        }

        return picked;
    }

    // Primero se sortea si es pesado y después cuál: añadir grupos no cambia lo raros que son
    private Group PickGroup(int size)
    {
        List<Group> heavy = groups.FindAll(group => group.Size == size && group.IsHeavy);
        List<Group> light = groups.FindAll(group => group.Size == size && !group.IsHeavy);
        List<Group> options = heavy.Count > 0 && (light.Count == 0 || Random.value < heavyChance) ? heavy : light;
        return options.Count > 0 ? options[Random.Range(0, options.Count)] : null;
    }
}
