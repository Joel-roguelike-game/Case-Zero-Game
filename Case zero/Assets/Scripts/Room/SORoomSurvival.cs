using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/*
 * SORoomSurvival
 *
 * Sala de supervivencia: hay que aguantar hasta que el contador llegue a 0.
 * - Al entrar se elige una duración al azar. Las cortas traen más enemigos.
 * - Llega un grupo pequeño cada pocos segundos, queden o no enemigos del anterior.
 * - Al matar al último, el contador salta hasta el siguiente grupo.
 * - Al acabar el tiempo mueren todos de golpe, sin dar focus ni contar como bajas.
 * - Si le ha tocado un maletín se juega con los números de upgraded, sin avisar al jugador.
 */
[CreateAssetMenu(fileName = "RoomSurvival", menuName = "Rooms/Survival")]
public class SORoomSurvival : SORoom
{
    [Serializable]
    public class Option
    {
        [Tooltip("Segundos que hay que aguantar.")]
        public float duration = 45f;
        [Tooltip("Segundos entre un grupo de enemigos y el siguiente.")]
        public float interval = 8f;
        public int enemiesPerGroup = 3;
    }

    [Header("Supervivencia")]
    [Tooltip("Se elige una al azar al entrar en la sala.")]
    public List<Option> options = new();
    [Tooltip("Cada enemigo de un grupo se elige al azar de esta lista.")]
    public List<GameObject> enemies = new();
    [Tooltip("La sala más dura que sustituye a esta cuando da un maletín.")]
    public SORoomSurvival upgraded;

    public override IEnumerator Run(RoomCombat room)
    {
        // Solo cambian los números: el nombre de la sala sigue siendo el de la puerta
        if (room.HasExtraCase && upgraded != null)
        {
            yield return upgraded.Run(room);
            yield break;
        }

        Option option = options[Random.Range(0, options.Count)];
        ShowTimeLeft(room, option.duration);
        yield return new WaitForSeconds(startDelay);

        CombatDebug.SurvivalStarted(option.duration);
        float elapsed = 0f;
        float nextGroup = 0f;

        while (elapsed < option.duration)
        {
            // Un grupo que no llegaría a aparecer antes del final no se marca
            if (elapsed >= nextGroup && elapsed + warningTime < option.duration)
            {
                nextGroup += option.interval;
                CombatDebug.SurvivalGroup();

                // En su propia corrutina: el contador no espera a que aparezcan
                room.StartCoroutine(room.SpawnGroup(PickEnemies(option.enemiesPerGroup)));
            }

            if (EnemyCombat.Alive.Count == 0 && !room.IsSpawning)
            {
                // Sin más grupos por llegar, la sala termina ya
                float next = nextGroup + warningTime < option.duration ? nextGroup : option.duration;
                CombatDebug.SurvivalSkipped(next - elapsed);
                elapsed = next;
                continue;
            }

            ShowTimeLeft(room, option.duration - elapsed);
            yield return null;
            elapsed += Time.deltaTime;
        }

        room.KillAll();
        CombatDebug.SurvivalEnded(option.duration);
    }

    private List<GameObject> PickEnemies(int count)
    {
        List<GameObject> picked = new();

        for (int i = 0; i < count; i++)
            picked.Add(enemies[Random.Range(0, enemies.Count)]);

        return picked;
    }

    private static void ShowTimeLeft(RoomCombat room, float seconds)
    {
        room.SetStatus($"Aguanta {Mathf.CeilToInt(seconds)} s", $"Enemigos: {EnemyCombat.Alive.Count}");
    }
}
