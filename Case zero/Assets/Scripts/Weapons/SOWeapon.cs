using UnityEngine;

/*
 Define un arma como ScriptableObject.
 Contiene estadísticas base, categoría, datos de evolución
 y referencias a prefabs y pasivas.
*/
public enum WeaponCategory { Melee, Ranged }

[CreateAssetMenu(fileName = "SOWeapon", menuName = "Weapons/Weapon")]
public class SOWeapon : ScriptableObject
{
    // El asset Weapons_Sword usa la clave "weapon.Sword"
    public string DisplayName => Texts.Get("weapon." + name.Replace("Weapons_", ""));

    [Header("Identidad del arma")]
    public WeaponCategory category;
    public bool isEvolution;

    [Header("Estadísticas base del arma")]
    public float damagePercent = 100f;
    public float flatDamage = 5f;
    public float stabilityBreak = 10f;
    public float attackSpeed = 1f;
    public int maxAmmo = 0;
    [Tooltip("Proyectiles por disparo (armas a distancia).")]
    public int pellets = 1;

    // Estabilidad que quita en un segundo si acierta todo, sin los aumentos del jugador
    public float StabilityPerSecond => stabilityBreak * pellets * attackSpeed;

    [Header("Golpe (armas melee)")]
    public MeleeShape meleeShape = MeleeShape.Cone;
    [Tooltip("Ángulo en grados. Solo para el cono.")]
    [Range(10f, 360f)] public float meleeAngle = 120f;
    [Tooltip("Ancho. Solo para la estocada.")]
    public float meleeWidth = 1f;
    [Tooltip("Alcance desde el centro del jugador. Se multiplica por caCRange.")]
    public float meleeReach = 3.3f;

    // Ningún arma puede abrirse más, tampoco desde el Inspector. La única excepción es la
    // Escopeta automática, que pone la suya en AutoShotgunPassive
    public const float SpreadLimit = 25f;

    [Header("Precisión (armas a distancia)")]
    [Tooltip("Apertura en grados del primer disparo.")]
    [Range(0f, SpreadLimit)] public float minSpread = 0f;
    [Tooltip("Apertura en grados tras disparar seguido.")]
    [Range(0f, SpreadLimit)] public float maxSpread = 0f;
    [Tooltip("Disparos seguidos hasta llegar a la apertura máxima.")]
    public int shotsToMaxSpread = 15;
    [Tooltip("Segundos sin disparar para recuperar toda la precisión.")]
    public float spreadRecoveryTime = 0.8f;

    [Header("Prefab del arma")]
    public GameObject weaponPrefab;

    [Header("Opciones de evolución")]
    public SOWeapon evolveOptionA;
    public SOWeapon evolveOptionB;

    [Header("Datos de evolución")]
    public SOWeapon componentA;
    public SOWeapon componentB;
    [Tooltip("Prefab con el WeaponPassive de esta evolución.")]
    public GameObject evolutionPassivePrefab;
}