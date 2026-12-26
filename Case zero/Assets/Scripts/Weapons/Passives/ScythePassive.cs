using UnityEngine;

/*
 * ScythePassive (Guadaña)
 *
 * Esquivar a través de un enemigo lo hace sangrar, y el siguiente ataque cuerpo a cuerpo
 * es un giro de 360 grados. Solo ese: para otro giro hay que volver a hacer sangrar.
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

    private bool spinReady;
    // Un dash prepara un giro como máximo, aunque se gaste antes de que termine
    private bool spinGiven;

    public override string Details =>
        $"Atravesar enemigos con el dash los hace sangrar: un {bleedPercent:0.#} % del daño cuerpo a cuerpo por segundo durante {bleedDuration:0.#} s. " +
        "Después, tu siguiente ataque es un giro completo.";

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

        if (movement.isDashing && !wasDashing)
            spinGiven = false;

        if (movement.isDashing || wasDashing)
            BleedPath(position - lastPosition);

        wasDashing = movement.isDashing;
        lastPosition = position;
    }

    /*
     * El giro se da aquí y no en PrepareHit, que también llaman los ecos de Blade: así no
     * lo gastan ni lo copian.
     */
    public override bool StartAttack(Vector2 direction)
    {
        if (!spinReady)
            return false;

        spinReady = false;
        MeleeHit hit = handler.CreateMeleeHit();
        hit.angle = 360f;
        handler.Strike(direction, hit);
        return true;
    }

    private void BleedPath(Vector2 path)
    {
        foreach (RaycastHit2D hit in Physics2D.CircleCastAll(lastPosition, bodyRadius, path.normalized, path.magnitude))
            if (hit.collider.TryGetComponent(out EnemyCombat enemy) && !enemy.health.isDead)
                Bleed(enemy);
    }

    private void Bleed(EnemyCombat enemy)
    {
        EnemyDotController.Apply(enemy, DotType.Bleed, owner, owner.caCDmg.Current * bleedPercent / 100f, bleedDuration);

        if (spinGiven)
            return;

        spinGiven = true;
        spinReady = true;
    }
}
