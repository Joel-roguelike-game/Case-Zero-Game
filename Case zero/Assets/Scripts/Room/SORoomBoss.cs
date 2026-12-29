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
    public Faction faction;
    [Tooltip("Puesto en su facción: el 1 sale en el piso 2, el 2 en el 4...")]
    public int bossOrder = 1;
    [Tooltip("Segundos mínimos entre una caja con munición y la siguiente. Solo sale si al jugador le queda poca.")]
    public float ammoInterval = 60f;
    [Tooltip("Parte de la munición máxima que lleva esa caja, como mínimo (X) y como máximo (Y).")]
    public Vector2 timedAmmo = new Vector2(0.1f, 0.25f);

    public override string ClearedText => Texts.Get("objective.bossDefeated");

    public override IEnumerator Run(RoomCombat room)
    {
        float nextAmmo = Time.time + ammoInterval;
        Boss prefab = bossPrefab.GetComponent<Boss>();
        room.SetStatus(Texts.Get("objective.boss"), prefab.DisplayName);
        yield return new WaitForSeconds(startDelay);
        yield return room.SpawnGroup(new List<GameObject> { bossPrefab });

        Boss boss = FindFirstObjectByType<Boss>();

        while (boss != null && !boss.IsDead)
        {
            // Otra vez, por si se cambia de idioma en plena pelea
            room.SetStatus(Texts.Get("objective.boss"), prefab.DisplayName);

            // Con munición de sobra la caja espera, y sale en cuanto haga falta
            if (Time.time >= nextAmmo && room.PlayerNeedsAmmo)
            {
                nextAmmo = Time.time + ammoInterval;
                room.AddAmmoBlocks(1, Random.Range(timedAmmo.x, timedAmmo.y));
            }

            yield return null;
        }

        room.KillAll();
    }
}
