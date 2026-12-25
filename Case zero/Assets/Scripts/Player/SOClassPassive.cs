using UnityEngine;

/**Clase abstracta para la pasiva del personaje*/
public abstract class SOClassPassive : ScriptableObject
{
    [Header("Ficha")]
    public string abilityName;
    [TextArea(2, 8)] public string description;

    public abstract void Activate(PlayerStats stats);
    public abstract void Deactivate(PlayerStats stats);
}