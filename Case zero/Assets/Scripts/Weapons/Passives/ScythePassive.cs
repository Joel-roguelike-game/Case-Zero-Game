using UnityEngine;

/*
 * ScythePassive (Guadaña)
 *
 * Esquivar a través de un enemigo lo hace sangrar.
 */
public class ScythePassive : WeaponPassive
{
    [Tooltip("Daño por segundo, sobre el daño cuerpo a cuerpo del jugador.")]
    public float bleedPercent = 50f;
    public float bleedDuration = 3f;
    [Tooltip("Medio ancho del jugador al atravesar.")]
    public float bodyRadius = 0.5f;

    private PlayerMovement movement;
    private Vector2 lastPosition;
    private bool wasDashing;

    protected override void OnEquip()
    {
        movement = owner.GetComponent<PlayerMovement>();
        lastPosition = owner.transform.position;
    }

    /*
     * Revisa el tramo recorrido en cada frame, incluido el último: el dash puede acabar
     * entre dos frames.
     */
    private void Update()
    {
        Vector2 position = owner.transform.position;

        if (movement.isDashing || wasDashing)
            BleedPath(position - lastPosition);

        wasDashing = movement.isDashing;
        lastPosition = position;
    }

    private void BleedPath(Vector2 path)
    {
        foreach (RaycastHit2D hit in Physics2D.CircleCastAll(lastPosition, bodyRadius, path.normalized, path.magnitude))
            if (hit.collider.TryGetComponent(out EnemyCombat enemy))
                EnemyDotController.Apply(enemy, DotType.Bleed, owner, owner.caCDmg.Current * bleedPercent / 100f, bleedDuration);
    }
}
