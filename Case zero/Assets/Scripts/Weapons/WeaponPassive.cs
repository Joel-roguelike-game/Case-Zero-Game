using UnityEngine;

/*
 * WeaponPassive
 *
 * Base de la pasiva de una evolución. Cada una vive en el prefab evolutionPassivePrefab
 * del arma, y ahí se ajustan sus números. WeaponHandler crea una copia como hija del
 * jugador al equipar el arma y la destruye al quitarla: por eso puede guardar cuentas y
 * tiempos sin mezclarlos con otra run.
 *
 * Los métodos no hacen nada por defecto: cada arma escribe solo los que necesita.
 */
public abstract class WeaponPassive : MonoBehaviour
{
    protected PlayerStats owner;
    protected SOWeapon weapon;
    protected WeaponHandler handler;

    public void Init(PlayerStats player, SOWeapon equipped, WeaponHandler weaponHandler)
    {
        owner = player;
        weapon = equipped;
        handler = weaponHandler;
        OnEquip();
    }

    protected virtual void OnEquip() { }

    // Lo que lee el jugador en el herrero. También se llama en el prefab, sin equipar: solo
    // puede usar los números de la propia pasiva
    public abstract string Details { get; }

    // Mientras sea true, el jugador no puede atacar con ninguna de sus armas
    public virtual bool BlocksAttacks => false;

    // Mientras sea true, el jugador no recupera stamina
    public virtual bool BlocksStaminaRegen => false;

    // --- Animaciones ---

    // El jugador está ocupado con el arma sin atacar, como al cargarla o recargarla
    public virtual bool IsPreparing => false;

    // El último golpe ha sido el especial del arma. Debe estar puesto antes de dar el golpe
    public virtual bool IsSpecialAttack => false;

    // --- Armas melee ---

    // Devuelve true si la pasiva hace el ataque a su manera, en vez del golpe normal
    public virtual bool StartAttack(Vector2 direction) => false;

    // Cambia las medidas o el daño de cada golpe. También vale para los ecos de Blade
    public virtual void PrepareHit(MeleeHit hit) { }

    public virtual void OnMeleeHit(EnemyCombat enemy) { }

    // --- Armas a distancia ---

    public virtual bool CanShoot => true;

    public virtual float AttackSpeed => weapon.attackSpeed;

    // Se llama una vez por disparo, antes de crear sus proyectiles
    public virtual void PrepareShot(Shot shot) { }

    // Se llama por cada proyectil que acierta, después de hacer daño
    public virtual void OnShotHit(Shot shot, EnemyCombat enemy) { }
}
