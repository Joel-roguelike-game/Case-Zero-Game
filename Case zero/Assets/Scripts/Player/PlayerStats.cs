using System;
using System.Collections.Generic;
using UnityEngine;

/*
 * PlayerStats
 * 
 * Contiene todas las estadísticas del jugador.
 * Inicializa valores desde el ScriptableObject de la clase
 * y mantiene los valores runtime durante la partida.
 */
[RequireComponent(typeof(Collider2D))]
public class PlayerStats : MonoBehaviour
{
    
    private Dictionary<SOClassActive, float> activeCooldowns
        = new Dictionary<SOClassActive, float>();
    private Dictionary<SOClassPassive, float> passiveCooldowns
        = new Dictionary<SOClassPassive, float>();
    
    [Header("Clase (ScriptableObject base)")]
    public SOPlayerClass pClass;

    public SOWeapon weaponMelee;
    public SOWeapon weaponRanged;

    // === STATS BASE ===
    public StatValue maxHP;
    public StatValue maxStamina;
    public StatValue caCDmg;
    public StatValue distDmg;
    public StatValue critChance;
    public StatValue critDamage;
    public StatValue moveSpeed;
    public StatValue atkSpeedCaC;
    public StatValue atkSpeedDist;
    public int currentAmmo;
    public int maxAmmo;

    public StatValue parryMultiplier;
    public StatValue stabilityMultiplier;
    public StatValue dodgeSpeed;
    public StatValue staminaRegen;
    public StatValue hpRegen;
    public StatValue lifestealPercent;
    public StatValue lifestealFlat;
    public StatValue caCRange;

    // Multiplica todo el daño del jugador. 1 sin mejoras
    public StatValue allDamage;

    // === FOCUS (HABILIDADES ACTIVAS) ===
    public StatValue maxFocus;
    public StatValue focusRegen;
    public StatValue focusGain;
    public float currentFocus;

    // === PROGRESIÓN ===
    public int level;
    public float xP;
    public int gold;

    // Todo el oro conseguido en la run: gastarlo no lo baja
    public int goldEarned;

    // Oro que cuesta cambiar las cartas de una elección. Vuelve al inicial al elegir una
    public int RerollCost { get; private set; }

    // 0 en el nivel máximo
    public float XpToNextLevel => SOProgression.Current.GetXpToNextLevel(level);

    // Pistas sin elegir. Cada una guarda el nivel desde el que se subió: de él salen sus rarezas
    public Queue<int> PendingClues { get; } = new();

    // Pistas clave elegidas de cada habilidad. Van en orden, así que basta con saber cuántas
    public const int KeyCluesPerAbility = 4;
    public int PassiveUpgrades { get; private set; }
    public int ActiveUpgrades { get; private set; }

    // === RUNTIME ===
    public float currentHp;
    public float currentStamina;

    // Valores base runtime (ya con ítems, nivel, buffs PERMANENTES)
    public float baseCaCDmgRuntime;
    public float baseDistDmgRuntime;

    // staminaRegen se suma cada este tiempo, en segundos
    public const float StaminaRegenInterval = 0.1f;
    public float StaminaPerSecond => staminaRegen.Current / StaminaRegenInterval;

    private float staminaRegenTimer;

    public SOClassPassive classPassive;
    public SOClassActive classActive;

    public float lastActiveTime = -999f;

    private bool classLoaded;

    public PlayerPotions Potions { get; private set; }
    public PlayerItems Items { get; private set; }
    public PlayerEffects Effects { get; private set; }

    /*
     * Carga la clase asignada al iniciar.
     */
    private void Awake()
    {
        Potions = gameObject.AddComponent<PlayerPotions>();
        Items = gameObject.AddComponent<PlayerItems>();
        Effects = gameObject.AddComponent<PlayerEffects>();

        if (pClass != null)
            LoadClass(pClass);
    }

    private void Start()
    {
        gameObject.AddComponent<PlayerAnimator>();
        PlayerHUD.Create(this);
        StatsPanel.Create(this);
        ItemsHUD.Create(this);
    }

    /*
     * Al recargar la escena, los ScriptableObjects y CombatEvents siguen vivos:
     * hay que retirar lo que este jugador haya dejado en ellos.
     */
    private void OnDestroy()
    {
        DeactivateClass();
    }

    /*
     * Detiene y limpia las habilidades de la clase actual: al cambiar de clase, al
     * morir y al destruir al jugador.
     */
    public void DeactivateClass()
    {
        if (!classLoaded)
            return;

        if (classActive != null)
            classActive.Deactivate(this);

        if (classPassive != null)
            classPassive.Deactivate(this);

        // Al destruir al jugador puede haberse destruido antes
        if (Potions != null)
            Potions.Cancel();

        if (Effects != null)
            Effects.Clear();

        // En PlayerStats solo se ejecutan corrutinas de habilidades
        StopAllCoroutines();

        activeCooldowns.Clear();
        passiveCooldowns.Clear();
        classLoaded = false;
    }

    /*
     * Inicializa todas las estadísticas a partir del ScriptableObject
     * de la clase del jugador.
     */
    public void LoadClass(SOPlayerClass data)
    {
        // Limpiar la clase anterior
        DeactivateClass();

        // Antes de crear las estadísticas nuevas: los objetos quitan lo suyo de las actuales
        Items.Clear();

        pClass = data;

        weaponMelee = data.weaponMelee;
        weaponRanged = data.weaponRanged;

        // Inicialización de stats
        maxHP = new StatValue(data.maxHP);
        maxStamina = new StatValue(data.maxStamina);
        caCDmg = new StatValue(data.caCDmg);
        distDmg = new StatValue(data.distDmg);
        critChance = new StatValue(data.critChance);
        critDamage = new StatValue(data.critDamage);
        moveSpeed = new StatValue(data.moveSpeed);
        atkSpeedCaC = new StatValue(data.atkSpeedCaC);
        atkSpeedDist = new StatValue(data.atkSpeedDist);
        currentAmmo = data.actualAmmo;
        parryMultiplier = new StatValue(data.parryMultiplier);
        stabilityMultiplier = new StatValue(data.stabilityMultiplier);
        dodgeSpeed = new StatValue(data.dodgeSpeed);
        staminaRegen = new StatValue(data.staminaRegen);
        hpRegen = new StatValue(data.hpRegen);
        lifestealPercent = new StatValue(data.lifestealPercent);
        lifestealFlat = new StatValue(data.lifestealFlat);
        caCRange = new StatValue(data.caCRange);
        allDamage = new StatValue(1f);

        // Focus
        maxFocus = new StatValue(data.maxFocus);
        focusRegen = new StatValue(data.focusRegen);
        focusGain = new StatValue(data.focusGain);
        currentFocus = maxFocus.Base;

        // Progresión
        level = data.level;
        xP = data.xP;
        gold = data.gold;
        goldEarned = 0;
        PendingClues.Clear();
        PassiveUpgrades = 0;
        ActiveUpgrades = 0;
        RerollCost = SOProgression.Current.rerollCost;
        Potions.Refill();
        ApplyLevel();

        // Vida / stamina inicial
        currentHp = maxHP.Base;
        currentStamina = maxStamina.Base;

        // Guardamos los valores BASE reales de daño
        baseCaCDmgRuntime = caCDmg.Base;
        baseDistDmgRuntime = distDmg.Base;
        
        lastActiveTime = -999f;
        
        classPassive = data.passive;
        classActive = data.active;
        classLoaded = true;

        // Activar pasiva de clase
        if (classPassive != null)
            classPassive.Activate(this);
    }

    // =========================
    // NIVELES Y PISTAS
    // =========================

    /*
     * Da experiencia. Lo que sobra al subir pasa al siguiente nivel, y una cantidad grande
     * puede dar varios.
     */
    public void GainXp(float amount)
    {
        if (currentHp <= 0f)
            return;

        xP += amount;

        while (level < SOProgression.Current.maxLevel && xP >= XpToNextLevel)
        {
            xP -= XpToNextLevel;
            PendingClues.Enqueue(level);
            level++;

            float before = maxHP.Current;
            ApplyLevel();
            currentHp += maxHP.Current - before;
        }

        if (level >= SOProgression.Current.maxLevel)
            xP = 0f;
    }

    // Siempre desde los valores de la clase, así que llamarlo varias veces no acumula
    private void ApplyLevel()
    {
        float damage = SOProgression.Current.GetPlayerDamageMultiplier(level);

        maxHP.SetBase(pClass.maxHP * SOProgression.Current.GetPlayerHealthMultiplier(level));
        caCDmg.SetBase(pClass.caCDmg * damage);
        distDmg.SetBase(pClass.distDmg * damage);
    }

    /*
     * Aplica una pista. La vida y la energía ganadas llegan llenas, como al subir de nivel.
     * La siguiente elección empieza otra vez con el cambio de cartas barato.
     */
    public void ApplyClue(Clue clue)
    {
        float healthBefore = maxHP.Current;
        float staminaBefore = maxStamina.Current;

        clue.ApplyTo(GetStat(clue.Data.stat));

        currentHp += maxHP.Current - healthBefore;
        currentStamina += maxStamina.Current - staminaBefore;
        RerollCost = SOProgression.Current.rerollCost;
    }

    /*
     * Mejora la activa o la pasiva con su siguiente pista clave. Cada habilidad mira cuántas
     * tiene cuando las necesita: solo hace falta avisar a la activa.
     */
    public void ApplyKeyClue(bool active)
    {
        if (!CanUpgrade(active))
            return;

        if (!active)
        {
            PassiveUpgrades++;
            return;
        }

        ActiveUpgrades++;
        classActive.OnUpgraded(this);
    }

    // Si le queda alguna y la siguiente está diseñada
    public bool CanUpgrade(bool active)
    {
        int next = active ? ActiveUpgrades : PassiveUpgrades;
        string[] upgrades = active ? classActive.GetUpgrades() : classPassive.GetUpgrades();
        return next < upgrades.Length && upgrades[next] != null;
    }

    /*
     * Paga un cambio de cartas y encarece el siguiente. Devuelve false si no llega el oro.
     */
    public bool PayReroll()
    {
        if (!SpendGold(RerollCost))
            return false;

        RerollCost *= SOProgression.Current.rerollCostGrowth;
        return true;
    }

    public StatValue GetStat(StatType stat)
    {
        return stat switch
        {
            StatType.MaxHealth => maxHP,
            StatType.MeleeDamage => caCDmg,
            StatType.RangedDamage => distDmg,
            StatType.MaxStamina => maxStamina,
            StatType.StaminaRegen => staminaRegen,
            StatType.MeleeSpeed => atkSpeedCaC,
            StatType.RangedSpeed => atkSpeedDist,
            StatType.CritChance => critChance,
            StatType.CritDamage => critDamage,
            StatType.MoveSpeed => moveSpeed,
            StatType.FocusGain => focusGain,
            StatType.ParryMultiplier => parryMultiplier,
            StatType.StabilityMultiplier => stabilityMultiplier,
            StatType.AllDamage => allDamage,
            _ => throw new ArgumentOutOfRangeException(nameof(stat))
        };
    }

    /*
     * Cambia el arma de su categoría, por ejemplo al evolucionarla. La munición que no
     * quepa en la nueva se pierde.
     */
    public void EquipWeapon(SOWeapon weapon)
    {
        if (weapon.category == WeaponCategory.Melee)
            weaponMelee = weapon;
        else
        {
            weaponRanged = weapon;
            currentAmmo = Mathf.Min(currentAmmo, weapon.maxAmmo);
        }

        GetComponent<WeaponHandler>().RefreshPassives();
    }

    /*
     * Consume stamina si hay suficiente.
     */
    public bool ConsumeStamina(float amount)
    {
        if (currentStamina < amount)
            return false;

        currentStamina -= amount;
        staminaRegenTimer = 0f;
        return true;
    }

    /*
     * Consume focus si hay suficiente. Solo lo gastan las habilidades activas, y justo al
     * lanzarse: por eso avisa de que se ha usado.
     */
    public bool ConsumeFocus(float amount)
    {
        if (currentFocus < amount)
            return false;

        currentFocus -= amount;
        CombatEvents.OnActiveUsed?.Invoke(this, amount);
        return true;
    }

    /*
     * Da focus, multiplicado por la ganancia del jugador, sin pasar del máximo.
     */
    public void GainFocus(float amount)
    {
        RestoreFocus(amount * focusGain.Current);
    }

    // Cantidad exacta, sin la ganancia de focus
    public void RestoreFocus(float amount)
    {
        currentFocus = Mathf.Min(currentFocus + amount, maxFocus.Current);
    }

    /*
     * Da munición sin pasar del máximo del arma. Devuelve false si ya estaba llena.
     */
    public bool GainAmmo(int amount)
    {
        if (currentAmmo >= weaponRanged.maxAmmo)
            return false;

        currentAmmo = Mathf.Min(currentAmmo + amount, weaponRanged.maxAmmo);
        return true;
    }

    // Dura lo que la run: LoadClass lo devuelve al valor inicial de la clase
    public void GainGold(int amount)
    {
        gold += amount;
        goldEarned += amount;
    }

    /*
     * Gasta oro si hay suficiente. Devuelve false si no llega, y no quita nada.
     */
    public bool SpendGold(int amount)
    {
        if (gold < amount)
            return false;

        gold -= amount;
        return true;
    }

    /*
     * Controla la regeneración de stamina.
     */
    public void RegenerateStamina(bool canRegen)
    {
        if (!canRegen)
        {
            staminaRegenTimer = 0f;
            return;
        }

        staminaRegenTimer += Time.deltaTime;

        if (staminaRegenTimer >= StaminaRegenInterval)
        {
            currentStamina += staminaRegen.Current;
            currentStamina = Mathf.Min(
                currentStamina,
                maxStamina.Current
            );

            staminaRegenTimer = 0f;
        }
    }

    /*
     * Regeneración de focus. (no la uso todavia)
     */
    /*private void Update()
    {
        if (focusRegen.Current > 0f)
        {
            currentFocus += focusRegen.Current * Time.deltaTime;
            currentFocus = Mathf.Min(currentFocus, maxFocus.Current);
        }
    }*/

    /*
     * Intenta activar la habilidad activa de la clase
     * respetando el cooldown.
     */
    
    public void TryActivate()
    {
        if (classActive == null || Potions.IsDrinking)
            return;

        classActive.Activar(this);
    }

    public bool IsActiveReady(SOClassActive active)
    {
        if (!activeCooldowns.TryGetValue(active, out float readyTime))
            return true;

        return Time.time >= readyTime;
    }

    // Segundos hasta poder repetir la activa. 0 si está lista
    public float ActiveCooldownLeft =>
        classActive != null && activeCooldowns.TryGetValue(classActive, out float readyTime) ? Mathf.Max(0f, readyTime - Time.time) : 0f;

    public void SetActiveCooldown(SOClassActive active, float duration)
    {
        activeCooldowns[active] = Time.time + duration;
    }
    
    public bool IsPassiveReady(SOClassPassive passive)
    {
        if (!passiveCooldowns.TryGetValue(passive, out float readyTime))
            return true;

        return Time.time >= readyTime;
    }

    public void SetPassiveCooldown(SOClassPassive passive, float duration)
    {
        passiveCooldowns[passive] = Time.time + duration;
    }

}
