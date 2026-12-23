// Projectile.cs
using UnityEngine;

public class Projectile : MonoBehaviour
{
    public float speed = 100f;
    public Vector2 direction;
    public float lifeTime = 3f;

    public PlayerStats owner;
    public bool isEchoProjectile = false;

    private float timer;
    private bool hasHit;

    private void Start()
    {
        // Solo el jugador dispara evento
        if (!isEchoProjectile && owner != null)
        {
            AttackContext ctx = new AttackContext(direction, AttackType.Ranged, owner, AttackSource.Player);
            CombatEvents.OnPlayerAttack?.Invoke(owner, ctx);
        }
    }

    private void Update()
    {
        transform.position += (Vector3)direction * speed * Time.deltaTime;
        timer += Time.deltaTime;
        if (timer >= lifeTime)
            Destroy(gameObject);
    }

    public void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHit) return;

        EnemyCombat enemy = other.GetComponentInParent<EnemyCombat>();
        if (!enemy || enemy.health.isDead) return;

        hasHit = true;

        CombatDebug.BeforeHit(isEchoProjectile ? CombatDebug.EchoRanged : CombatDebug.Ranged, owner, enemy);
        PlayerAttack.HitWithWeapon(owner, enemy, AttackType.Ranged, isEchoProjectile ? 1.25f : 1f);
        Destroy(gameObject);
    }

}