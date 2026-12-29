using UnityEngine;

/*
 * ObsessionTorrent
 *
 * Torrente de luz de la Obsesión III. Marca su círculo, cae y daña al jugador mientras siga dentro.
 * El ritmo de los golpes lo pone la invulnerabilidad del jugador tras cada uno, así que intentarlo
 * en cada frame no hace más daño. No daña a los enemigos.
 */
public class ObsessionTorrent : MonoBehaviour
{
    private static readonly Color TorrentColor = new Color(1f, 0.85f, 0.35f);

    private PlayerHealth player;
    private PlayerStats stats;
    private Collider2D body;
    private SpriteRenderer visual;
    private float fallsAt;

    public bool IsFalling => Time.time >= fallsAt;

    public static ObsessionTorrent Create(Vector2 position, PlayerHealth player)
    {
        ObsessionTorrent torrent = new GameObject("ObsessionTorrent").AddComponent<ObsessionTorrent>();
        torrent.transform.position = position;
        torrent.player = player;
        torrent.stats = player.GetComponent<PlayerStats>();
        torrent.body = player.GetComponent<Collider2D>();
        torrent.fallsAt = Time.time + ObsessionInfo.TorrentWarning;
        torrent.visual = AttackVisuals.CreateSector(torrent.transform, 360f);
        torrent.visual.color = TorrentColor;
        torrent.Draw();
        return torrent;
    }

    public static void Clear()
    {
        foreach (ObsessionTorrent torrent in FindObjectsByType<ObsessionTorrent>(FindObjectsSortMode.None))
            Destroy(torrent.gameObject);
    }

    private void Update()
    {
        if (Time.time >= fallsAt + ObsessionInfo.TorrentTime)
        {
            Destroy(gameObject);
            return;
        }

        Draw();

        if (IsFalling && body.enabled && Touches(body.bounds))
            player.TakeDamage(stats.maxHP.Current * ObsessionInfo.TorrentDamage, null, this);
    }

    // El aviso crece hasta su tamaño, muy claro. Al caer se ve entero y mucho más fuerte
    private void Draw()
    {
        float progress = 1f - Mathf.Clamp01((fallsAt - Time.time) / ObsessionInfo.TorrentWarning);
        float radius = ObsessionInfo.TorrentRadius * Mathf.Lerp(0.4f, 1f, progress);
        AttackVisuals.Place(visual, transform.position, Vector2.one * (radius * 2f), 0f);
        AttackVisuals.SetAlpha(visual, IsFalling ? 0.65f : 0.25f);
    }

    private bool Touches(Bounds bounds)
    {
        Vector2 center = transform.position;
        Vector2 nearest = bounds.ClosestPoint(new Vector3(center.x, center.y, bounds.center.z));
        return Vector2.Distance(center, nearest) <= ObsessionInfo.TorrentRadius;
    }
}
