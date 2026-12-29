using UnityEngine;

/*
 * ObsessionEffects
 *
 * Aplica las desventajas de la Obsesión actual (ObsessionInfo tiene sus valores):
 * - I: cada golpe recibido ralentiza al jugador.
 * - II: además, le rompe las alas: PlayerMovement encarece y acorta el dash.
 * - III: además, crea un torrente cerca de él cada pocos segundos.
 *
 * Los torrentes solo salen en salas con enemigos sin completar, y los que queden desaparecen al
 * completarla. Lo crea RunManager, en su mismo objeto.
 */
public class ObsessionEffects : MonoBehaviour
{
    private const int PositionAttempts = 30;

    private RunManager run;
    private PlayerHealth player;
    private bool wasActive;
    private float nextTorrent;

    private void Awake()
    {
        run = GetComponent<RunManager>();
        player = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerHealth>();
    }

    private void OnEnable()
    {
        CombatEvents.OnPlayerDamaged += OnPlayerDamaged;
    }

    // CombatEvents es estático: sin esto seguiría llamando a este objeto tras recargar
    private void OnDisable()
    {
        CombatEvents.OnPlayerDamaged -= OnPlayerDamaged;
    }

    /*
     * Un golpe nuevo empieza la cuenta otra vez. PlayerEffects quita la lentitud al acabar; las alas
     * las cuenta PlayerMovement, y aquí solo se muestran.
     */
    private void OnPlayerDamaged(PlayerStats stats, float damage)
    {
        if (run.Obsession < 1)
            return;

        stats.moveSpeed.SetPercent(this, -ObsessionInfo.SlowPart);
        stats.Effects.Add(this, StatType.MoveSpeed, ObsessionInfo.SlowTime, false, () => stats.moveSpeed.RemoveModifiers(this));

        if (run.Obsession < 2)
            return;

        stats.GetComponent<PlayerMovement>().BreakWings(ObsessionInfo.WingsTime);
        stats.Effects.Add(this, StatType.MaxStamina, ObsessionInfo.WingsTime, false);
    }

    private bool TorrentsActive => run.Obsession >= 3 && run.RunStarted && !run.IsChangingRoom && !player.IsDead &&
                                   !run.Combat.IsCleared && run.Combat.room is not SORoomSafe;

    private void Update()
    {
        bool active = TorrentsActive;

        if (active != wasActive)
        {
            wasActive = active;
            nextTorrent = Time.time + ObsessionInfo.TorrentInterval;

            if (!active)
                ObsessionTorrent.Clear();
        }

        if (!active || Time.time < nextTorrent)
            return;

        nextTorrent = Time.time + ObsessionInfo.TorrentInterval;
        ObsessionTorrent.Create(FindPosition(), player);
    }

    // Al azar alrededor del jugador, dentro de la sala y fuera de los muros
    private Vector2 FindPosition()
    {
        Vector2 center = player.transform.position;

        for (int i = 0; i < PositionAttempts; i++)
        {
            Vector2 point = center + (Random.insideUnitCircle * ObsessionInfo.TorrentRange);

            if (RoomMap.Current.IsFree(point, 0f))
                return point;
        }

        return center;
    }
}
