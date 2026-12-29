using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

// Forma de jugar a la que ayuda un objeto
public enum ItemBuild { All, Crit, Rhythm, Focus, Life, Parry, Break, Bleed, Gold }

/*
 * SOItem
 *
 * Un objeto: nombre, build, rareza y estadísticas. Los de Resources/Items salen en los
 * maletines y en el vendedor; para añadir uno basta con dejar ahí su asset.
 *
 * Los que tienen pasiva son una clase hija, en Items/Passives: escribe su texto en
 * PassiveText y solo los métodos que necesite. PlayerItems los llama.
 *
 * Ningún objeto suma daño base (Joel): ese es solo el del personaje y su nivel. Los objetos lo
 * aumentan en %, con StatType, y nunca con SetFlat sobre caCDmg o distDmg.
 *
 * Al sortearlo se hace una copia del asset (CreateCopy). Esa copia es la que
 * lleva el jugador, así que puede guardar datos de la partida sin tocar el original, y los
 * conserva si se deja en el suelo y se vuelve a coger.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Item")]
public class SOItem : ScriptableObject
{
    private const string Folder = "Items";

    [Serializable]
    public class ItemStat
    {
        public StatType stat;
        [Tooltip("En %. El crítico suma puntos, y los multiplicadores de parry y rotura, su valor.")]
        public float value;
    }

    [Header("Objeto")]
    public string itemName = "Objeto";
    public ItemBuild build;
    public Rarity rarity;
    public List<ItemStat> stats = new();

    protected PlayerStats owner;

    // Origen de las mejoras de la pasiva. Las estadísticas del objeto usan el propio objeto:
    // así no se pisan aunque sean de la misma
    protected readonly object bonus = new();

    // Todos los orígenes usados por la pasiva, para quitar sus mejoras al soltar el objeto
    private readonly HashSet<object> sources = new();

    // Con sus números, para que no se queden anticuados. Vacío si no tiene pasiva
    public virtual string PassiveText => "";

    // =========================
    // SORTEO
    // =========================

    /*
     * Un objeto al azar que el jugador no lleve: primero la rareza, según el piso, y después
     * uno cualquiera de ella. Tampoco sale ninguno de excluded. Devuelve null si no queda ninguno.
     */
    public static SOItem Roll(PlayerItems owned, int floor, List<SOItem> excluded = null)
    {
        SOProgression progression = SOProgression.Current;
        Rarity rolled = SOProgression.RollRarity(rarity => progression.GetItemChance(rarity, floor));
        List<SOItem> free = LoadAll().FindAll(item => !owned.Has(item) && (excluded == null || !excluded.Exists(other => other.name == item.name)));
        List<SOItem> options = free.FindAll(item => item.rarity == rolled);

        // Podría llevar todos los de esa rareza
        if (options.Count == 0)
            options = free;

        return options.Count > 0 ? options[Random.Range(0, options.Count)].CreateCopy() : null;
    }

    public static List<SOItem> LoadAll() => Resources.LoadAll<SOItem>(Folder).ToList();

    public SOItem CreateCopy()
    {
        SOItem copy = Instantiate(this);
        copy.name = name;
        return copy;
    }

    // =========================
    // PONER Y QUITAR
    // =========================

    public void Equip(PlayerStats player)
    {
        owner = player;

        foreach (ItemStat stat in stats)
            Modify(stat.stat, this, stat.value);

        OnEquip();
    }

    public void Unequip()
    {
        OnUnequip();
        sources.Add(this);
        sources.Add(bonus);

        foreach (object source in sources)
        {
            owner.Effects.Remove(source);

            foreach (StatType type in Enum.GetValues(typeof(StatType)))
                owner.GetStat(type).RemoveModifiers(source);
        }

        sources.Clear();
        owner = null;
    }

    private void Modify(StatType type, object source, float value)
    {
        if (AddsPoints(type))
            owner.GetStat(type).SetFlat(source, value);
        else
            owner.GetStat(type).SetPercent(source, value / 100f);
    }

    // =========================
    // PARA LAS PASIVAS
    // =========================

    // Mejora mientras dure la condición de la pasiva. Repetirla la sustituye
    protected void SetBonus(StatType type, float value)
    {
        Modify(type, bonus, value);
    }

    /*
     * Mejora con duración, que se ve encima de los objetos. Repetirla la renueva; con otro
     * source se suma a la anterior.
     */
    protected void AddTimedBonus(StatType type, float value, float duration, object source = null)
    {
        source ??= bonus;
        sources.Add(source);
        Modify(type, source, value);

        // Al acabar, el jugador puede haber soltado el objeto
        PlayerStats player = owner;
        player.Effects.Add(source, type, duration, true, () => player.GetStat(type).RemoveModifiers(source));
    }

    protected float HighestDamage => Mathf.Max(owner.caCDmg.Current, owner.distDmg.Current);

    protected virtual void OnEquip() { }
    protected virtual void OnUnequip() { }

    // En cada frame
    public virtual void Tick() { }

    // Cualquier daño del jugador, también el sangrado y las explosiones
    public virtual void OnDamage(DamageContext ctx) { }

    // Golpes con un arma. hadDot: si el enemigo ya tenía un daño con el tiempo
    public virtual void OnHit(DamageContext ctx, bool hadDot) { }
    public virtual void OnKill(EnemyCombat enemy) { }
    public virtual void OnStabilityBroken(EnemyCombat enemy) { }
    public virtual void OnDash() { }
    public virtual void OnParry() { }
    public virtual void OnParrySuccess() { }

    // Con el focus que ha costado
    public virtual void OnActiveUsed(float focus) { }
    public virtual void OnRoomStarted() { }

    // El jugador ha perdido vida y sigue vivo
    public virtual void OnDamaged() { }

    // Golpe mortal. Devuelve true si el objeto lo evita
    public virtual bool PreventDeath() => false;

    // Daño extra contra ese enemigo, en %
    public virtual float GetDamageBonus(EnemyCombat enemy, DamageContext ctx) => 0f;

    // Segundos más con la estabilidad rota
    public virtual float ExtraBrokenTime => 0f;

    // =========================
    // LO QUE LEE EL JUGADOR
    // =========================

    // Las demás estadísticas suben un porcentaje
    public static bool AddsPoints(StatType type)
    {
        return type is StatType.CritChance or StatType.CritDamage or StatType.ParryMultiplier or StatType.StabilityMultiplier;
    }

    public static string GetLabel(StatType type)
    {
        return type switch
        {
            StatType.ParryMultiplier => "Multiplicador de parry",
            StatType.StabilityMultiplier => "Multiplicador de rotura",
            StatType.AllDamage => "Todo el daño",
            _ => SOProgression.Current.clues.Find(clue => clue.stat == type).label
        };
    }

    public static string GetValueText(StatType type, float value)
    {
        string unit = type switch
        {
            StatType.CritChance or StatType.CritDamage => " puntos",
            StatType.ParryMultiplier or StatType.StabilityMultiplier => "",
            _ => " %"
        };

        return $"{(value > 0f ? "+" : "")}{value:0.##}{unit}";
    }

    public string StatsText => string.Join("\n", stats.Select(stat => $"- {GetLabel(stat.stat)}: {GetValueText(stat.stat, stat.value)}"));

    // Provisional, hasta que cada objeto tenga el suyo: el de su primera estadística
    public Sprite Icon => Resources.Load<Sprite>("StatIcons/" + stats[0].stat);
}
