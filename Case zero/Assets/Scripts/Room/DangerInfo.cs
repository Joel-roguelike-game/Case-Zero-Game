using UnityEngine;

/*
 * DangerInfo
 *
 * El Peligro es la dificultad de la run, de I a V. Se elige en el tablón de la sala inicial. Aquí
 * están sus números, los niveles de los enemigos, sus textos y qué medalla pide y da cada uno. Quien
 * los aplica los pide con Current: EnemyStats, los proyectiles, los tiempos de cada ataque y RunManager.
 */
public static class DangerInfo
{
    // Cuánto suma cada cosa: 0.2 es un 20 % más
    public class Level
    {
        public readonly float health;
        public readonly float damage;
        public readonly float speed;
        public readonly float projectileSpeed;
        public readonly float attackSpeed;
        public readonly float knowledge;

        // Nivel de los enemigos en cada piso, del primero (X) al último (Y), y el del jefe de los pares
        public readonly Vector2Int[] enemyLevels;
        public readonly int[] bossLevels;

        public Level(float health, float damage, float speed, float projectileSpeed, float attackSpeed, float knowledge, Vector2Int[] enemyLevels, int[] bossLevels)
        {
            this.health = health;
            this.damage = damage;
            this.speed = speed;
            this.projectileSpeed = projectileSpeed;
            this.attackSpeed = attackSpeed;
            this.knowledge = knowledge;
            this.enemyLevels = enemyLevels;
            this.bossLevels = bossLevels;
        }
    }

    /*
     * Vida, daño, velocidad, proyectiles, velocidad de ataque y conocimiento. Debajo, los niveles de
     * los 8 pisos y los de los 4 jefes. Son las tablas de Joel.
     */
    private static readonly Level[] levels =
    {
        new(0f, 0f, 0f, 0f, 0f, 0f,
            new Vector2Int[] { new(1, 3), new(3, 5), new(5, 7), new(7, 9), new(9, 11), new(11, 13), new(13, 15), new(15, 17) },
            new[] { 6, 10, 14, 18 }),
        new(0.2f, 0.15f, 0f, 0f, 0f, 0.25f,
            new Vector2Int[] { new(2, 4), new(4, 6), new(6, 8), new(8, 10), new(10, 12), new(12, 14), new(14, 16), new(16, 18) },
            new[] { 8, 12, 16, 20 }),
        new(0.5f, 0.3f, 0.15f, 0f, 0f, 0.5f,
            new Vector2Int[] { new(3, 5), new(5, 7), new(7, 9), new(9, 11), new(11, 13), new(13, 16), new(16, 19), new(19, 21) },
            new[] { 9, 13, 18, 22 }),
        new(0.75f, 0.5f, 0.25f, 0.3f, 0f, 0.75f,
            new Vector2Int[] { new(4, 6), new(6, 8), new(8, 10), new(10, 13), new(13, 15), new(15, 18), new(18, 20), new(21, 23) },
            new[] { 10, 15, 20, 25 }),
        new(1f, 0.7f, 0.35f, 0.5f, 0.25f, 1f,
            new Vector2Int[] { new(5, 7), new(7, 10), new(10, 13), new(13, 16), new(16, 20), new(20, 23), new(23, 26), new(26, 28) },
            new[] { 12, 18, 25, 30 })
    };

    public static readonly Color MainColor = new Color(0.45f, 0.16f, 0.72f);
    private const string TitleColor = "#C08CFF";
    private static readonly string[] romans = { "I", "II", "III", "IV", "V" };

    public static int Max => levels.Length;

    // El de la run. Sin elegir todavía, el I
    public static Level Current => Get(RunManager.Instance != null ? RunManager.Instance.Danger : 1);

    // De 1 a Max
    public static Level Get(int danger) => levels[Mathf.Clamp(danger, 1, Max) - 1];

    /*
     * Acorta un tiempo de ataque, como un aviso o una espera. Atacar un 25 % más rápido es dividirlo
     * entre 1,25. Cada enemigo la usa en su Awake, con los suyos: los avisos y sus dibujos ya leen
     * esos mismos campos.
     */
    public static void Quicken(ref float seconds) => seconds /= 1f + Current.attackSpeed;
    public static void Quicken(ref Vector2 seconds) => seconds /= 1f + Current.attackSpeed;

    // =========================
    // MEDALLAS
    // =========================

    // La que da completar una run con ese Peligro
    public static Medal GetMedal(int danger) => (Medal)(danger - 1);

    // Hasta qué Peligro puede elegir un personaje: el siguiente al de su mejor medalla
    public static int GetUnlocked(Medal? best) => best == null ? 1 : Mathf.Min((int)best.Value + 2, Max);

    // =========================
    // TEXTOS
    // =========================

    public static string GetRoman(int danger) => romans[danger - 1];
    public static string GetTitle(int danger) => Texts.Get("danger.title", GetRoman(danger));

    // Lo que se lee en el icono de la partida
    public static string GetSummary(int danger) => $"<size=130%><color={TitleColor}>{GetTitle(danger)}</color></size>\n{GetEffects(danger)}";

    // Una línea por cada cosa que cambia
    public static string GetEffects(int danger)
    {
        Level level = Get(danger);

        if (danger <= 1)
            return Texts.Get("danger.normal");

        string text = Texts.Get("danger.levels", level.enemyLevels[0].x, level.enemyLevels[^1].y, level.bossLevels[^1]) + "\n" +
                      Texts.Get("danger.stats", level.health * 100f, level.damage * 100f);

        if (level.speed > 0f)
            text += "\n" + Texts.Get("danger.speed", level.speed * 100f);

        if (level.projectileSpeed > 0f)
            text += "\n" + Texts.Get("danger.projectiles", level.projectileSpeed * 100f);

        if (level.attackSpeed > 0f)
            text += "\n" + Texts.Get("danger.attackSpeed", level.attackSpeed * 100f);

        return $"{text}\n\n{Texts.Get("danger.knowledge", level.knowledge * 100f)}";
    }
}
