using UnityEngine;

/*
 * ObsessionInfo
 *
 * Números y textos de la Obsesión, que sube al seguir contra la misma facción. Los usan quien la
 * aplica (ObsessionEffects, PlayerMovement y RunManager) y quien la explica: así lo que se lee
 * siempre es lo que ocurre.
 *
 * Las desventajas son las de los Ángeles Caídos. Se acumulan: la III las tiene todas.
 */
public static class ObsessionInfo
{
    public const int Max = 3;

    // I: cada golpe ralentiza
    public const float SlowPart = 0.3f;
    public const float SlowTime = 0.5f;

    // II: Alas rotas. WingsCost multiplica la energía del dash y WingsDistance, lo que recorre
    public const float WingsTime = 3f;
    public const float WingsCost = 2f;
    public const float WingsDistance = 0.5f;

    // III: torrentes
    public const float TorrentInterval = 2f;
    public const float TorrentRange = 8f;
    public const float TorrentRadius = 1.5f;
    public const float TorrentWarning = 1f;
    public const float TorrentTime = 2f;
    public const float TorrentDamage = 0.1f;

    public static readonly Color MainColor = new Color(0.75f, 0.08f, 0.1f);
    private const string TitleColor = "#FF5A5A";

    // El enemigo propio que empieza a salir con cada nivel (SOEnemyGroups)
    private static readonly string[] Enemies = { "Fallen Gladiator", "Fallen Guardian", "Fallen Divinity" };

    public static string GetRoman(int level) => new string('I', level);

    public static string GetTitle(int level) => $"<color={TitleColor}>Obsesión {GetRoman(level)}</color>";

    // Cada nivel sustituye al anterior, no se suman
    public static float GetXpBonus(int level) => level switch
    {
        <= 0 => 0f,
        1 => 0.25f,
        2 => 0.5f,
        _ => 1f
    };

    public static string GetBenefits(int level) => $"- Ganas un {GetXpBonus(level) * 100f:0.#} % más de experiencia.";

    // Una por línea, con guion
    public static string GetDrawbacks(int level)
    {
        string text = $"- Cada golpe que recibes te ralentiza un {SlowPart * 100f:0.#} % durante {SlowTime:0.##} s.";

        if (level >= 2)
            text += $"\n- Alas rotas: durante {WingsTime:0.#} s después de un golpe, esquivar gasta x{WingsCost:0.#} de energía y recorre un {(1f - WingsDistance) * 100f:0.#} % menos.";

        if (level >= 3)
            text += $"\n- En las salas con enemigos caen torrentes a tu alrededor. Avisan {TorrentWarning:0.##} s antes y quitan un {TorrentDamage * 100f:0.#} % de tu vida máxima.";

        return $"{text}\n- Aparecen enemigos propios de la facción: {string.Join(", ", Enemies, 0, Mathf.Min(level, Enemies.Length))}.";
    }

    // Lo que se lee en la pausa y en el icono. Vacío sin Obsesión
    public static string GetSummary(int level)
    {
        return level <= 0 ? "" : $"<size=130%>{GetTitle(level)}</size>\n{GetBenefits(level)}\n{GetDrawbacks(level)}";
    }
}
