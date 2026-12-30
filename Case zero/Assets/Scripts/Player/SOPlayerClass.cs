using System;
using System.Collections.Generic;
using UnityEngine;

// Cómo se ve una clase con un arma
[Serializable]
public class WeaponArt
{
    public SOWeapon weapon;
    public SOCharacterArt art;
}

[CreateAssetMenu(fileName = "SOPlayerClass", menuName = "Classes/Player Class")]
/*Crea las estadisticas del jugador en un ScriptableObject*/
public class SOPlayerClass : ScriptableObject
{
    private const string NamePrefix = "Class_";

    // El asset Class_Blade usa las claves "class.Blade.name" y "class.Blade.description"
    private string TextKey => "class." + name.Replace(NamePrefix, "");
    public string DisplayName => Texts.Get(TextKey + ".name");
    public string Description => Texts.Get(TextKey + ".description");

    // Cómo se juega, en dos palabras
    public string Style => Texts.Get(TextKey + ".style");

    [Tooltip("Puesto en la elección de personaje, empezando por 0.")]
    public int menuOrder = 99;
    [Tooltip("Foto de la elección de personaje. Vacía, sale su inicial.")]
    public Sprite portrait;
    [Tooltip("Sus animaciones. Vacío, se ve como un cuadrado.")]
    public SOCharacterArt art;
    [Tooltip("Sus animaciones con cada evolución. Una que no esté usa las de las armas base.")]
    public List<WeaponArt> weaponArts = new();

    [Header("Stats Base")]
    public SOWeapon weaponMelee;
    public SOWeapon weaponRanged;

    [Header("Stats Base")]
    public float maxHP = 100f;
    public float maxStamina = 50f;
    public float caCDmg = 10f;
    public float distDmg = 10f;
    public float critChance = 10f;
    public float critDamage = 150f;
    public float moveSpeed = 10f;
    public float atkSpeedCaC = 1f;
    public float atkSpeedDist = 1f;
    public int actualAmmo = 20;

    [Header("Focus")]
    public float maxFocus = 500f;
    public float focusRegen = 0f;
    [Tooltip("Multiplica todo el focus que se consigue.")]
    public float focusGain = 1f;

    [Header("Modificadores Base")]
    public float parryMultiplier = 2f;
    public float stabilityMultiplier = 1.5f;
    public float dodgeSpeed = 1f;
    public float staminaRegen = 0f;
    public float hpRegen = 0f;
    public float lifestealPercent = 0f;
    public float lifestealFlat = 0f;
    public float caCRange = 1f;

    [Header("XP / Oro Base")]
    public int level = 1;
    public int xP = 0;
    public int gold = 0;

    public SOClassPassive passive;
    public SOClassActive active;
}