using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/*
 * SORoomCrimeScene
 *
 * Escena del crimen: una sala enorme con los enemigos ya colocados y dormidos, por grupos, en las
 * zonas de su forma. Cada grupo despierta cuando ve al jugador o cuando le hacen daño a uno de los
 * suyos (EnemySleep). Los Necromancer no duermen: invocan desde el principio. No se ve a los que
 * están lejos (CrimeDarkness). Termina al matarlos a todos. RunManager la ofrece una vez por piso.
 */
[CreateAssetMenu(fileName = "RoomCrimeScene", menuName = "Rooms/Crime Scene")]
public class SORoomCrimeScene : SORoom
{
    private const int PositionAttempts = 200;

    // Hueco entre dos enemigos, y entre uno y un muro o una caja
    private const float EnemyGap = 0.5f;
    private const float WallGap = 0.3f;

    // Si en el centro de la zona hay una caja, se colocan en corro a esta distancia de ella
    private const float RingRadius = 4f;

    public override IEnumerator Run(RoomCombat room)
    {
        List<List<EnemyCombat>> groups = new();
        room.ShareFocus(room.Map.Layout.zones.Sum(zone => zone.enemies));

        // Todavía con la pantalla en negro: al entrar ya están ahí
        foreach (SORoomLayout.Zone zone in room.Map.Layout.zones)
        {
            List<EnemyCombat> group = CreateGroup(room, zone, SOEnemyGroups.Current.Pick(zone.enemies));
            EnemySleep.Sleep(group.FindAll(enemy => enemy.GetComponent<EnemyNecromancerAI>() == null));
            groups.Add(group);
        }

        CrimeDarkness.Create(room);
        CombatDebug.CrimeSceneStarted(room, groups);

        while (EnemyCombat.Alive.Count > 0)
        {
            // Mientras duermen todos no hay combate: las pasivas no pierden cargas
            if (EnemyCombat.AwakeCount > 0)
                CombatClock.Resume();
            else
                CombatClock.Pause();

            room.SetStatus(Texts.Get("objective.crimeScene"), Texts.Get("objective.enemies", EnemyCombat.Alive.Count));
            yield return null;
        }
    }

    private static List<EnemyCombat> CreateGroup(RoomCombat room, SORoomLayout.Zone zone, List<GameObject> prefabs)
    {
        List<EnemyCombat> group = new();
        Vector2 center = zone.center + (Vector2)room.area.bounds.center;
        List<Vector2> boxes = room.GetMarkedBlocks();
        bool isRing = boxes.Exists(box => Vector2.Distance(box, center) < 1f);

        for (int i = 0; i < prefabs.Count; i++)
        {
            float half = RoomMap.GetHalf(prefabs[i].transform);
            Vector2 position = isRing
                ? center + (GetDirection(i * 2f * Mathf.PI / prefabs.Count) * RingRadius)
                : FindPosition(room, zone, center, half, group, boxes);

            group.Add(room.CreateEnemy(prefabs[i], position));
            room.Map.Prepare(half);
        }

        return group;
    }

    /*
     * Un sitio al azar de la zona sin pisar un muro, el sitio de una caja ni a otro del grupo. Si no
     * lo encuentra, el libre más separado de los demás que haya probado.
     */
    private static Vector2 FindPosition(RoomCombat room, SORoomLayout.Zone zone, Vector2 center, float half, List<EnemyCombat> group, List<Vector2> boxes)
    {
        Vector2 best = room.Map.PushOut(center, half + WallGap);
        float bestGap = float.NegativeInfinity;

        for (int i = 0; i < PositionAttempts; i++)
        {
            Vector2 point = center + new Vector2(Random.Range(-zone.extents.x, zone.extents.x), Random.Range(-zone.extents.y, zone.extents.y));

            if (!room.Map.IsFree(point, half + WallGap) || room.Map.Blocks(center, point))
                continue;

            Rect body = new Rect(point - (Vector2.one * (half + WallGap)), Vector2.one * ((half + WallGap) * 2f));

            if (boxes.Exists(box => BreakableBlock.GetArea(box).Overlaps(body)))
                continue;

            float gap = GetGap(point, half, group);

            if (gap >= EnemyGap)
                return point;

            if (gap > bestGap)
            {
                bestGap = gap;
                best = point;
            }
        }

        return best;
    }

    // Hueco hasta el más cercano del grupo
    private static float GetGap(Vector2 point, float half, List<EnemyCombat> group)
    {
        float gap = float.PositiveInfinity;

        foreach (EnemyCombat other in group)
            gap = Mathf.Min(gap, Vector2.Distance(point, other.transform.position) - half - RoomMap.GetHalf(other.transform));

        return gap;
    }

    private static Vector2 GetDirection(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
}
