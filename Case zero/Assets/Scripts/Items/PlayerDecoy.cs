using UnityEngine;

/*
 * PlayerDecoy
 *
 * Copia que deja la Máscara de Liar al esquivar: el dibujo del jugador, quieto, que explota
 * al acabar su tiempo.
 */
public class PlayerDecoy : MonoBehaviour
{
    private static readonly Color CopyColor = new Color(0.7f, 0.4f, 1f, 0.5f);
    private static readonly Color ExplosionColor = new Color(0.7f, 0.4f, 1f);

    private PlayerStats owner;
    private float damagePercent;
    private float radius;
    private float explodeAt;

    public static void Create(PlayerStats owner, float damagePercent, float radius, float delay)
    {
        SpriteRenderer original = owner.GetComponentInChildren<SpriteRenderer>();
        PlayerDecoy decoy = new GameObject("PlayerDecoy").AddComponent<PlayerDecoy>();
        decoy.transform.position = original.transform.position;
        decoy.transform.localScale = original.transform.lossyScale;
        decoy.owner = owner;
        decoy.damagePercent = damagePercent;
        decoy.radius = radius;
        decoy.explodeAt = Time.time + delay;

        SpriteRenderer copy = decoy.gameObject.AddComponent<SpriteRenderer>();
        copy.sprite = original.sprite;
        copy.sharedMaterial = original.sharedMaterial;
        copy.sortingLayerID = original.sortingLayerID;
        copy.sortingOrder = original.sortingOrder - 1;
        copy.color = CopyColor;
    }

    // El daño se mira al explotar: cuentan las mejoras que haya en ese momento
    private void Update()
    {
        if (Time.time < explodeAt)
            return;

        float damage = Mathf.Max(owner.caCDmg.Current, owner.distDmg.Current) * damagePercent / 100f;
        PlayerAttack.Explode(owner, transform.position, radius, damage, ExplosionColor);
        Destroy(gameObject);
    }
}
