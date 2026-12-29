using UnityEngine;

/*
 * Clase abstracta para la activa del personaje.
 *
 * Los ScriptableObjects solo guardan configuración. Si una activa necesita estado,
 * lo guarda por jugador y lo limpia en Deactivate.
 */
public abstract class SOClassActive : ScriptableObject
{
    // Las claves empiezan por el nombre de su script: "BladeActive.name"
    protected string TextKey => GetType().Name;
    public string DisplayName => Texts.Get(TextKey + ".name");
    public string Description => Texts.Get(TextKey + ".description");

    [Header("Coste")]
    public float focusCost = 500f; // coste base
    [Tooltip("Segundos hasta poder repetirla, desde que se activa.")]
    public float cooldown = 10f;

    /*
     * Todos los datos de la habilidad para la ficha completa. Se escriben a partir de los
     * campos: si cambia un número en el asset, la ficha cambia sola. Description es la
     * versión resumida, escrita a mano.
     */
    public abstract string GetDetails(SOPlayerClass c);

    /*
     * Lo que hace cada una de sus 4 pistas clave, en orden. null si aún no está diseñada: el
     * panel la enseña, pero no deja elegirla.
     */
    public abstract string[] GetUpgrades();

    public abstract void Activar(PlayerStats stats);

    // Lo que cuesta ahora: algunas pistas clave lo bajan
    public virtual float GetFocusCost(PlayerStats stats) => focusCost;

    // Al elegir una pista clave suya, por si cambia algo en ese momento
    public virtual void OnUpgraded(PlayerStats stats)
    {
    }

    // Si está en marcha y pulsarla otra vez la termina. El HUD lo avisa
    public virtual bool CanStop(PlayerStats stats) => false;

    // Lo que falta para poder usarla, aparte del focus y el cooldown. null si nada. Lo muestra el HUD
    public virtual string GetMissing(PlayerStats stats) => null;

    /*
     * Limpia lo que la activa tenga en marcha: eventos, efectos sobre enemigos y estado.
     * Se llama al cambiar de clase y al destruir al jugador. PlayerStats detiene
     * después las corrutinas.
     */
    public virtual void Deactivate(PlayerStats stats)
    {
    }
}
