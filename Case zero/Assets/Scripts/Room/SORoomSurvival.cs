using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/*
 * SORoomSurvival
 *
 * Sala de supervivencia: hay que aguantar hasta que el contador llegue a 0.
 * - Al entrar se elige una duración y un número de enemigos al azar. Los enemigos se reparten
 *   entre los grupos que caben en ese tiempo: las cortas los traen más juntos.
 * - Llega un grupo de SOEnemyGroups cada pocos segundos, queden o no enemigos del anterior.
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
    }

    [Header("Supervivencia")]
    [Tooltip("Se elige una al azar al entrar en la sala.")]
    public List<Option> options = new();
    [Tooltip("Enemigos de toda la sala, como mínimo (X) y como máximo (Y).")]
    public Vector2Int enemyCount = new Vector2Int(12, 20);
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
        List<int> sizes = SOEnemyGroups.Split(Roll(enemyCount), GetGroupCount(option));
        int groupsCalled = 0;
        room.ShareFocus(sizes.Sum());
        ShowTimeLeft(room, option.duration);
        yield return new WaitForSeconds(startDelay);

        CombatDebug.SurvivalStarted(option.duration);
        float elapsed = 0f;
        float nextGroup = 0f;

        while (elapsed < option.duration)
        {
            if (elapsed >= nextGroup && groupsCalled < sizes.Count)
            {
                nextGroup += option.interval;
                CombatDebug.SurvivalGroup();

                // En su propia corrutina: el contador no espera a que aparezcan
                room.StartCoroutine(room.SpawnGroup(SOEnemyGroups.Current.Pick(sizes[groupsCalled])));
                groupsCalled++;
            }

            if (EnemyCombat.Alive.Count == 0 && !room.IsSpawning)
            {
                // Sin más grupos por llegar, la sala termina ya
                float next = groupsCalled < sizes.Count ? nextGroup : option.duration;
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

    // Los que llegan a aparecer antes del final. El primero sale nada más empezar
    public int GetGroupCount(Option option)
    {
        return Mathf.CeilToInt((option.duration - warningTime) / option.interval);
    }

    private static void ShowTimeLeft(RoomCombat room, float seconds)
    {
        room.SetStatus(Texts.Get("objective.survival", Mathf.CeilToInt(seconds)), Texts.Get("objective.enemies", EnemyCombat.Alive.Count));
    }
}
