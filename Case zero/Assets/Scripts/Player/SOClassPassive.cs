using UnityEngine;

/**Clase abstracta para la pasiva del personaje*/
public abstract class SOClassPassive : ScriptableObject
{
    // Las claves empiezan por el nombre de su script: "BladePassive.name"
    protected string TextKey => GetType().Name;
    public string DisplayName => Texts.Get(TextKey + ".name");
    public string Description => Texts.Get(TextKey + ".description");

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

    // Lo que muestra la barra de la pasiva en el HUD. Sin valor, no hay barra
    public virtual ClassMeter? GetMeter(PlayerStats stats) => null;

    public abstract void Activate(PlayerStats stats);
    public abstract void Deactivate(PlayerStats stats);
}