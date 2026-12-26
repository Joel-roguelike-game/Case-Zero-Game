using System;
using UnityEngine;

/*
 * AutoRiflePassive (Fusil automático)
 *
 * Cada segundo disparando seguido sube un nivel de daño, cadencia y precisión. Se
 * pierden todos tras 0,5 s sin disparar.
 */
public class AutoRiflePassive : WeaponPassive
{
    [Serializable]
    public struct Level
    {
        public float damagePercent;
        public float attackSpeed;
        [Tooltip("Precisión en %. Con 100 la bala va recta.")]
        public float accuracy;
    }

    [Tooltip("El primero es el inicial, y cada segundo se pasa al siguiente.")]
    public Level[] levels;
    public float resetTime = 0.5f;
    [Tooltip("Grados de apertura por cada 1 % de precisión que falta.")]
    public float degreesPerPercent = 0.6f;

    private float firingSince;
    private float lastShotTime = -999f;
    private int level;

    public override string Details =>
        $"Al disparar seguido mejora cada segundo: del {levels[0].damagePercent:0.#} al {levels[^1].damagePercent:0.#} % de daño, " +
        $"de {levels[0].attackSpeed:0.#} a {levels[^1].attackSpeed:0.#} disparos por segundo y del {levels[0].accuracy:0.#} al {levels[^1].accuracy:0.#} % de precisión. " +
        $"Lo pierde tras {resetTime:0.#} s sin disparar.";

    public override float AttackSpeed => levels[level].attackSpeed;

    public override void PrepareShot(Shot shot)
    {
        if (Time.time - lastShotTime > resetTime)
            firingSince = Time.time;

        lastShotTime = Time.time;
        level = Mathf.Min(Mathf.FloorToInt(Time.time - firingSince), levels.Length - 1);
        shot.damagePercent = levels[level].damagePercent;
        shot.spread = (100f - levels[level].accuracy) * degreesPerPercent;
    }
}
