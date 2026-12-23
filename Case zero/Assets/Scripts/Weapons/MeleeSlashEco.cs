using UnityEngine;

/// <summary>
/// Melee exclusivo de los ecos
/// NO dispara eventos
/// NO genera loops
/// Replica EXACTAMENTE el melee del jugador pero desde el eco
/// </summary>
public class MeleeSlashEco : MonoBehaviour
{
    private PlayerStats sourcePlayer;
    private Transform echoTransform;
    private Vector2 direction;
    private float damageMultiplier;

    private float duration = 1f;
    private float timer;
    private bool hasHit;

    private static readonly Color HitboxColor = new Color(0.6f, 0.8f, 1f, 0.25f);
    private SpriteRenderer hitbox;

    /// <summary>
    /// Inicializa el melee del eco
    /// </summary>
    public void Init(PlayerStats player, Transform echo, Vector2 dir, float dmgMult)
    {
        sourcePlayer = player;
        echoTransform = echo;
        direction = dir.normalized;
        damageMultiplier = dmgMult;

        SetupTransform();
        hitbox = AttackVisuals.ShowCollider(GetComponent<BoxCollider2D>(), HitboxColor);
    }

    private void SetupTransform()
    {
        // Rotación (idéntica al melee normal)
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle - 45f);

        // Escala según rango melee del jugador
        float range = sourcePlayer.caCRange.Current*2;
        transform.localScale = new Vector3(range, range, 1f);

        // Posicionamiento desde el ECO (NO el jugador)
        Collider2D ecoCol = echoTransform.GetComponent<Collider2D>();
        Collider2D slashCol = GetComponent<Collider2D>();

        if (ecoCol && slashCol)
        {
            Vector2 edge = ecoCol.bounds.ClosestPoint(
                ecoCol.bounds.center + (Vector3)direction * 10f
            );

            float extent = Mathf.Max(
                slashCol.bounds.extents.x,
                slashCol.bounds.extents.y
            );

            transform.position = edge + direction * extent;
        }
        else
        {
            transform.position = echoTransform.position;
        }
    }

    private void Update()
    {
        timer += Time.deltaTime;

        if (hitbox != null)
            AttackVisuals.SetAlpha(hitbox, HitboxColor.a * Mathf.Clamp01(1f - (timer / duration)));

        if (timer >= duration)
            Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D col)
    {
        if (hasHit) return;

        EnemyCombat enemy = col.GetComponent<EnemyCombat>();
        if (!enemy) return;

        hasHit = true;

        PlayerAttack.HitWithWeapon(sourcePlayer, enemy, AttackType.Melee, damageMultiplier);
    }
}
