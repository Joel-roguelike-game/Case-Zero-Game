using UnityEngine;

/*
 * AutoShotgunPassive (Escopeta automática)
 *
 * Dispara en 60 grados: es la única arma que supera SOWeapon.SpreadLimit. Si un disparo
 * acierta 6 perdigones o más al mismo enemigo, lo quema.
 */
public class AutoShotgunPassive : WeaponPassive
{
    [Tooltip("Apertura en grados.")]
    public float spread = 60f;
    public int pelletsToBurn = 6;
    [Tooltip("Daño por segundo, sobre el daño a distancia del jugador.")]
    public float burnPercent = 50f;
    public float burnDuration = 3f;

    public override string Details =>
        $"Se abre {spread:0.#} grados. Si {pelletsToBurn} perdigones o más dan al mismo enemigo, lo queman: " +
        $"un {burnPercent:0.#} % del daño a distancia por segundo durante {burnDuration:0.#} s.";

    public override void PrepareShot(Shot shot)
    {
        shot.spread = spread;
    }

    public override void OnShotHit(Shot shot, EnemyCombat enemy)
    {
        // Igual, y no mayor: los perdigones siguientes no vuelven a aplicarlo
        if (shot.hits[enemy] == pelletsToBurn)
            EnemyDotController.Apply(enemy, DotType.Burn, owner, owner.distDmg.Current * burnPercent / 100f, burnDuration);
    }
}
