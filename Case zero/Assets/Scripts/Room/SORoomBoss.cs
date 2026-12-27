using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * SORoomBoss
 *
 * Sala de jefe: termina al matarlo. Los esbirros que queden mueren con él. Su maletín
 * (alwaysHasCase) da más oro que los demás.
 */
[CreateAssetMenu(fileName = "RoomBoss", menuName = "Rooms/Boss")]
public class SORoomBoss : SORoom
{
    [Header("Jefe")]
    public GameObject bossPrefab;
    [Tooltip("Puesto en su facción: el 1 sale en el piso 2, el 2 en el 4...")]
    public int bossOrder = 1;

    public override string ClearedText => "Jefe derrotado";

    public override IEnumerator Run(RoomCombat room)
    {
        string bossName = bossPrefab.GetComponent<Boss>().bossName;
        room.SetStatus("Derrota al jefe", bossName);
        yield return new WaitForSeconds(startDelay);
        yield return room.SpawnGroup(new List<GameObject> { bossPrefab });

        Boss boss = FindFirstObjectByType<Boss>();

        while (boss != null && !boss.IsDead)
            yield return null;

        room.KillAll();
    }
}
