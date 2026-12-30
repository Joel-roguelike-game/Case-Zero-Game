using System.Collections.Generic;
using UnityEngine;

/*
 * EnemyExplosion
 *
 * La explosión de un enemigo. Marca la zona, espera la mecha y daña una vez a todo lo que toque el
 * círculo: al jugador, que la evita con un dash o un parry, y a los demás enemigos. Los muros tapan.
 *
 * Es un objeto aparte y no parte del enemigo, porque también explota si el jugador lo mata: al
 * morir se apagan todos sus scripts.
 */
public class EnemyExplosion : MonoBehaviour
{
    private static readonly Color ExplosionColor = new Color(1f, 0.35f, 0.1f);

    // El dibujo llena su ancho: así mide lo mismo que la zona que daña
    private const int BurstWidth = 148;
    private const float BurstTime = 0.3f;

    private EnemyCombat source;
    private PlayerHealth player;
    private Collider2D playerBody;
    private float radius;
    private float explodesAt;
    private float playerDamage;
    private float enemyDamage;

    public static EnemyExplosion Create(EnemyCombat source, float radius, float delay, float playerDamage, float enemyDamage)
    {
        EnemyExplosion explosion = new GameObject("EnemyExplosion").AddComponent<EnemyExplosion>();
        explosion.transform.position = source.transform.position;
        explosion.source = source;
        explosion.player = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerHealth>();
        explosion.playerBody = explosion.player.GetComponent<Collider2D>();
        explosion.radius = radius;
        explosion.explodesAt = Time.time + delay;
        explosion.playerDamage = playerDamage;
        explosion.enemyDamage = enemyDamage;

        SpriteRenderer mark = AttackVisuals.CreateSector(explosion.transform, 360f);
        AttackVisuals.Place(mark, explosion.transform.position, Vector2.one * (radius * 2f), 0f);
        mark.color = ExplosionColor;
        AttackVisuals.SetAlpha(mark, 0.25f);
        return explosion;
    }

    private void Update()
    {
        if (Time.time < explodesAt)
            return;

        // Sin él es que se ha cambiado de sala: su cuerpo tarda en desaparecer más que la mecha
        if (source != null && source.gameObject.activeSelf)
            Explode();

        Destroy(gameObject);
    }

    /*
     * Lo que mata cuenta como baja del jugador y da su recompensa. El que explota no la da, salvo
     * si ya lo había matado él.
     */
    private void Explode()
    {
        SpriteBurst.Create(transform.position, "Art/Explosion", BurstWidth, radius * 2f, BurstTime);

        if (playerBody.enabled && Reaches(playerBody.bounds))
            player.TakeDamage(playerDamage, source, this);

        // Copia: al morir salen de Alive
        foreach (EnemyCombat enemy in new List<EnemyCombat>(EnemyCombat.Alive))
            if (enemy != source && Reaches(enemy.GetComponent<Collider2D>().bounds))
                PlayerAttack.HitExact(player.GetComponent<PlayerStats>(), enemy, enemyDamage, ExplosionColor);

        source.health.Kill();
        source.GetComponent<SpriteRenderer>().enabled = false;
    }

    private bool Reaches(Bounds body)
    {
        Vector2 center = transform.position;
        Vector2 nearest = body.ClosestPoint(new Vector3(center.x, center.y, body.center.z));
        return Vector2.Distance(center, nearest) <= radius && RoomMap.Current.CanReach(center, body);
    }
}
