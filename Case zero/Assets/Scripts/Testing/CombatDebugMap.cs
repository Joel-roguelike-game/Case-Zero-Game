#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

/*
 * CombatDebugMap (TEMPORAL)
 *
 * Pruebas de la sala de Phel y de sus muros, solo en el editor. Las posiciones están medidas desde
 * el centro de la sala y son las del muro en T de la derecha, salvo que se diga otra cosa: su barra
 * va de x 12,25 a 12,75 y de y -2 a 2, y su palo, de x 8,5 a 12,25.
 */
public static partial class CombatDebug
{
    private const string CaseMapFight = "Sala de Phel: 4 enemigos";
    private const string CaseMapShape = "Sala de Phel: tamaño y sitios libres";
    private const string CaseWallBullets = "Muros: balas";
    private const string CaseWallMelee = "Muros: golpes cuerpo a cuerpo";
    private const string CaseWallChase = "Muros: los melee los rodean";
    private const string CaseWallShooter = "Muros: el Shooter busca tenerte a tiro";
    private const string CaseWallAbomination = "Muros: embestida y área de la Abomination";
    private const string CaseWallNecromancer = "Muros: invocaciones del Necromancer";

    private const string PhelLayout = "Layouts/Layout_Phel";
    private static readonly Vector2 commonRoomSize = new Vector2(39.2f, 21.2f);

    private static RoomMap Map => RoomMap.Current;

    private static List<MenuTest> CreateMapTests() => new()
    {
        new MenuTest { name = CaseMapFight, prepare = () => PrepareMap(TestMapFight),
            help = "Un Shooter, un Bruiser, una Abomination y un Necromancer. Escóndete detrás de los muros y mira qué hacen. Acaba al matar a los 4." },
        new MenuTest { name = CaseMapShape, prepare = () => PrepareMap(TestMapShape),
            help = "Automática: mide 42 x 42, y ni enemigos, ni invocados, ni cajas salen encima de un muro. Después vuelve la sala común." },
        new MenuTest { name = CaseWallBullets, prepare = () => PrepareMap(TestWallBullets),
            help = "Automática (4 s): una bala enemiga y una tuya chocan con el muro. Sin él, las dos aciertan." },
        new MenuTest { name = CaseWallMelee, prepare = () => PrepareMap(TestWallMelee),
            help = "Automática (4 s): con el muro en medio, ni el Bruiser ni tú os alcanzáis. Sin él, sí." },
        new MenuTest { name = CaseWallChase, prepare = () => PrepareMap(TestWallChase),
            help = "Automática (hasta 30 s): Bruiser, Trapper y Squishy salen del otro lado del muro, lo rodean sin pisarlo y te golpean. Tu vida se rellena." },
        new MenuTest { name = CaseWallShooter, prepare = () => PrepareMap(TestWallShooter),
            help = "Automática (hasta 15 s): el Shooter empieza detrás de un muro. No dispara hasta verte." },
        new MenuTest { name = CaseWallAbomination, prepare = () => PrepareMap(TestWallAbomination),
            help = "Automática (hasta 45 s): empieza a atacar, te pone detrás del muro y no debe dañarte. Se repite hasta ver los dos ataques." },
        new MenuTest { name = CaseWallNecromancer, prepare = () => PrepareMap(TestWallNecromancer),
            help = "Automática (4 s): un Necromancer pegado al muro invoca muy deprisa. Ninguno sale encima ni al otro lado." }
    };

    private static void PrepareMap(Func<IEnumerator> test)
    {
        PrepareRoom();
        SORoomLayout layout = Resources.Load<SORoomLayout>(PhelLayout);

        if (layout == null)
        {
            Fail($"No se encuentra {PhelLayout}");
            return;
        }

        Map.Apply(layout);
        CombatEvents.OnDamageDealt += RecordHit;
        runner.StartCoroutine(test());
    }

    // =========================
    // AYUDAS
    // =========================

    private static Vector3 InRoom(float x, float y)
    {
        return RunManager.Instance.Combat.area.bounds.center + new Vector3(x, y);
    }

    private static void MovePlayer(float x, float y)
    {
        Vector3 point = InRoom(x, y);
        player.transform.position = new Vector3(point.x, point.y, player.transform.position.z);
        Physics2D.SyncTransforms();
    }

    private static GameObject SpawnAt(string enemyName, float x, float y, bool still = false)
    {
        GameObject enemy = still ? SpawnStillEnemy(enemyName) : SpawnEnemy(enemyName);
        enemy.transform.position = InRoom(x, y);
        Physics2D.SyncTransforms();
        return enemy;
    }

    // Que lo empujen contra un muro durante un frame no cuenta: lo corrige el siguiente paso de la física
    private static bool IsInWall(Transform enemy)
    {
        return Map.Overlaps(enemy.position, RoomMap.GetHalf(enemy) - 0.3f);
    }

    private static EnemyProjectile ShootAtPlayer(GameObject shooter)
    {
        GameObject prefab = shooter.GetComponent<EnemyShooterAI>().projectilePrefab;
        EnemyProjectile bullet = Object.Instantiate(prefab, shooter.transform.position, Quaternion.identity).GetComponent<EnemyProjectile>();
        bullet.Init(player.transform.position - shooter.transform.position, 1f, shooter.GetComponent<EnemyCombat>());
        return bullet;
    }

    // =========================
    // PRUEBAS
    // =========================

    private static IEnumerator TestMapFight()
    {
        MovePlayer(0f, -18f);
        List<GameObject> enemies = new()
        {
            SpawnAt("Shooter", 0f, 15.5f), SpawnAt("Bruiser", -15.5f, 3f),
            SpawnAt("Abomination", 15.5f, 3f), SpawnAt("Necromancer", 0f, 3f)
        };
        bool failed = false;

        while (enemies.Exists(enemy => enemy != null && !enemy.GetComponent<EnemyHealth>().isDead))
        {
            foreach (EnemyCombat enemy in EnemyCombat.Alive)
                if (!failed && IsInWall(enemy.transform))
                {
                    failed = true;
                    Fail($"{CaseMapFight}: {enemy.name} pisa un muro");
                }

            yield return null;
        }

        if (!failed)
            PassCase(CaseMapFight, "ninguno ha pisado un muro");
    }

    private static IEnumerator TestMapShape()
    {
        yield return new WaitForFixedUpdate();
        RoomCombat room = RunManager.Instance.Combat;
        Vector2 size = room.area.bounds.size;
        string error = null;

        if (Vector2.Distance(size, Vector2.one * 42f) > 0.05f)
            error = $"mide {size.x:F1} x {size.y:F1}";
        else if (Map.Obstacles.Count != 8)
            error = $"tiene {Map.Obstacles.Count} muros y deberían ser 8";

        // El jugador, en la entrada, en el centro y pegado a un muro
        foreach (Vector2 place in new[] { new Vector2(0f, -18f), Vector2.zero, new Vector2(11f, 1.5f) })
        {
            MovePlayer(place.x, place.y);

            for (int i = 0; i < 300; i++)
                if (Map.Overlaps(room.FindPosition(new List<Vector2>()), 1.7f))
                    error ??= "un enemigo aparecería a menos de 0,5 de un muro";
        }

        Vector2 beside = InRoom(13.5f, 0f);

        for (int i = 0; i < 300; i++)
        {
            Vector2 point = Map.FindFreePoint(beside, 3f, 0.6f);

            if (Map.Overlaps(point, 0.6f) || Map.Blocks(beside, point))
                error ??= $"un invocado saldría encima o detrás de un muro, en {point}";
        }

        for (int i = 0; i < 20; i++)
        {
            RoomCombat.ClearBlocks();
            room.SpawnBlocks(6);

            if (blocksFailed)
                error ??= "hay cajas mal colocadas";

            yield return null;
        }

        RoomCombat.ClearBlocks();
        MovePlayer(0f, 0f);
        Map.Apply(null);

        if (Vector2.Distance(room.area.bounds.size, commonRoomSize) > 0.05f || Map.Obstacles.Count > 0)
            error ??= "la sala común no vuelve a su forma";

        Report(CaseMapShape, error, "42 x 42, 8 muros y nada encima");
    }

    private static IEnumerator TestWallBullets()
    {
        ResetPlayerForWall();
        MovePlayer(11f, 1.2f);
        GameObject shooter = SpawnAt("Shooter", 15f, 1.2f, true);
        EnemyProjectile bullet = ShootAtPlayer(shooter);
        float farthest = float.PositiveInfinity;
        float limit = Time.time + 1.5f;

        while (bullet != null && Time.time < limit)
        {
            farthest = bullet.transform.position.x - InRoom(0f, 0f).x;
            yield return null;
        }

        string error = bullet != null ? "la bala enemiga no se destruye"
            : farthest < 12.75f ? "la bala enemiga entra en el muro"
            : LostHealth > 0f ? "la bala enemiga te daña a través del muro" : null;

        weaponHits.Clear();
        yield return FireShots(1, new List<float>());

        if (weaponHits.Count > 0)
            error ??= "tu bala atraviesa el muro";

        // Sin muro, para saber que habrían acertado. La sala común es más ancha: siguen dentro
        Map.Apply(null);
        ShootAtPlayer(shooter);
        yield return new WaitForSeconds(0.8f);

        if (LostHealth <= 0f)
            error ??= "sin muro, la bala enemiga tampoco acierta";

        weaponHits.Clear();
        yield return FireShots(1, new List<float>());

        if (weaponHits.Count == 0)
            error ??= "sin muro, tu bala tampoco acierta";

        Report(CaseWallBullets, error, "chocan las dos");
    }

    private static void ResetPlayerForWall()
    {
        // Un arma de una sola bala y sin desvío que pueda fallar a 4 de distancia
        UseClass("Class_Blade");
        RefillPlayer();
    }

    private static IEnumerator TestWallMelee()
    {
        ResetPlayerForWall();
        Equip("Weapons_Spear");
        MovePlayer(11.7f, 1f);
        GameObject bruiser = SpawnAt("Bruiser", 13.45f, 1f);
        EnemyMeleeAttack melee = bruiser.GetComponent<EnemyMeleeAttack>();

        // Tu segundo golpe no debe matarlo ni aturdirlo: después tiene que golpear él
        EnemyStats stats = bruiser.GetComponent<EnemyStats>();
        stats.baseHealth = 100000f;
        stats.currentHealth = stats.baseHealth;
        stats.baseStability = 100000f;
        stats.currentStability = stats.baseStability;

        // No se mueve, pero golpea si cree que puede
        bruiser.GetComponent<EnemyMovement>().enabled = false;
        bool attacked = false;

        for (float t = 0f; t < 1.2f; t += Time.deltaTime)
        {
            attacked |= melee.IsAttacking;
            yield return null;
        }

        string error = attacked ? "el Bruiser empieza a golpear con el muro en medio" : LostHealth > 0f ? "te daña a través del muro" : null;

        weaponHits.Clear();
        Handler.Strike(Vector2.right, Handler.CreateMeleeHit());
        yield return new WaitForSeconds(0.4f);

        if (weaponHits.Count > 0)
            error ??= "tu golpe atraviesa el muro";

        Map.Apply(null);
        weaponHits.Clear();
        Handler.Strike(Vector2.right, Handler.CreateMeleeHit());
        yield return new WaitForSeconds(1.2f);

        if (weaponHits.Count == 0)
            error ??= "sin muro, tu golpe tampoco acierta";
        else if (LostHealth <= 0f)
            error ??= "sin muro, el Bruiser tampoco te golpea";

        Report(CaseWallMelee, error, "ninguno atraviesa el muro");
    }

    private static IEnumerator TestWallChase()
    {
        string error = null;

        foreach (string enemyName in new[] { "Bruiser", "Trapper", "Squishy" })
        {
            RemoveEnemies();
            MovePlayer(11f, 1.2f);
            RefillPlayer();
            GameObject enemy = SpawnAt(enemyName, 14.5f, 0f);
            float limit = Time.time + 10f;

            while (LostHealth <= 0f && Time.time < limit)
            {
                if (IsInWall(enemy.transform))
                    error ??= $"{enemyName} pisa el muro";

                yield return null;
            }

            if (LostHealth <= 0f)
                error ??= $"{enemyName} no te alcanza en 10 s";

            // Para que la invulnerabilidad del golpe no tape al siguiente
            enemy.SetActive(false);
            yield return new WaitForSeconds(1f);
        }

        RemoveEnemies();
        RefillPlayer();
        Report(CaseWallChase, error, "los 3 lo rodean y te golpean");
    }

    private static IEnumerator TestWallShooter()
    {
        MovePlayer(1f, 10.5f);
        RefillPlayer();

        // Al otro lado de la T de arriba
        GameObject shooter = SpawnAt("Shooter", 1f, 15f);
        Vector2 center = player.transform.position;
        string error = null;
        bool moved = false;
        float limit = Time.time + 15f;

        while (LostHealth <= 0f && Time.time < limit)
        {
            bool sees = !Map.Blocks(shooter.transform.position, center);
            moved |= sees;

            if (!moved && Object.FindFirstObjectByType<EnemyProjectile>() != null)
                error ??= "dispara sin verte";

            if (IsInWall(shooter.transform))
                error ??= "pisa el muro";

            yield return null;
        }

        if (LostHealth <= 0f)
            error ??= moved ? "te ve, pero no acierta en 15 s" : "no busca un sitio desde el que verte";

        RemoveEnemies();
        Report(CaseWallShooter, error, "rodea el muro y después dispara");
    }

    /*
     * Empieza viéndote desde arriba. En cuanto carga, pasas al otro lado de la barra, y la embestida
     * apunta hacia ti: debe pararse al tocarla. El ataque sale al azar, así que se repite con otra.
     */
    private static IEnumerator TestWallAbomination()
    {
        string error = null;
        bool dashed = false;
        bool exploded = false;

        for (int round = 0; round < 15 && error == null && !(dashed && exploded); round++)
        {
            RemoveEnemies();
            RefillPlayer();
            MovePlayer(15.5f, 5.5f);
            GameObject enemy = SpawnAt("Abomination", 15.5f, 0.5f);
            float charge = enemy.GetComponent<EnemyAbominationAI>().chargeTime;
            yield return new WaitForSeconds(0.2f);
            MovePlayer(11f, 0.9f);
            Vector3 start = enemy.transform.position;
            yield return new WaitForSeconds(charge + 0.6f);

            float x = enemy.transform.position.x - InRoom(0f, 0f).x;
            bool moved = Vector3.Distance(start, enemy.transform.position) > 0.2f;
            dashed |= moved;
            exploded |= !moved;

            // La barra acaba en 12,75, y la mitad de la Abomination mide 1,25
            if (LostHealth > 0f)
                error = moved ? "la embestida te daña a través del muro" : "el área te daña a través del muro";
            else if (moved && Mathf.Abs(x - 14f) > 0.1f)
                error = $"la embestida para en x {x:F2} y debería ser 14";
        }

        if (!dashed || !exploded)
            error ??= "no ha usado los dos ataques: repite la prueba";

        RemoveEnemies();
        Report(CaseWallAbomination, error, "la embestida se para y el área no pasa");
    }

    private static IEnumerator TestWallNecromancer()
    {
        MovePlayer(-12f, -12f);
        GameObject enemy = SpawnAt("Necromancer", 13.45f, 0f);
        enemy.GetComponent<EnemyNecromancerAI>().summonTime = 0.15f;
        HashSet<EnemyCombat> seen = new() { enemy.GetComponent<EnemyCombat>() };
        string error = null;
        float limit = Time.time + 3f;

        while (Time.time < limit)
        {
            foreach (EnemyCombat summon in EnemyCombat.Alive)
            {
                // Solo al salir: después andan y rodean el muro
                if (seen.Add(summon) && Map.Blocks(enemy.transform.position, summon.transform.position))
                    error ??= "uno sale al otro lado del muro";

                if (IsInWall(summon.transform))
                    error ??= "uno pisa el muro";
            }

            yield return null;
        }

        if (seen.Count < 11)
            error ??= $"solo ha invocado a {seen.Count - 1}";

        RemoveEnemies();
        Report(CaseWallNecromancer, error, $"{seen.Count - 1} invocados, todos en sitios libres");
    }
}
#endif
