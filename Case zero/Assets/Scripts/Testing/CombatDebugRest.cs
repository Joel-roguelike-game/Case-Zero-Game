#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

/*
 * CombatDebugRest (TEMPORAL)
 *
 * Pruebas del doctor, la tienda, la munición de los enemigos, el focus de los jefes, el
 * eco de Blade y la ficha de personaje, solo en el editor.
 */
public static partial class CombatDebug
{
    private const string CaseRest = "recargar pociones con el doctor";
    private const string CaseVendor = "comprar munición al vendedor";
    private const string CaseShop = "precio de la munición";
    private const string CaseEnemyAmmo = "munición que sueltan los enemigos";
    private const string CaseBossFocus = "focus por dañar al jefe";
    private const string CaseEchoCooldown = "un eco de Blade cada 5 s";
    private const string CaseClassInfo = "ficha de los personajes";

    private static MenuTest CreateDoctorTest() => new MenuTest { name = CaseRest, prepare = PrepareDoctor,
        help = "Te queda 1 poción. Acércate al doctor (blanco, a la derecha) y pulsa Espacio." };

    private static List<MenuTest> CreateShopTests() => new()
    {
        new MenuTest { name = CaseVendor, prepare = PrepareVendor,
            help = "Tienes 120 de oro y media munición. Acércate al vendedor (azul), pulsa Espacio y compra: quedan 20." },
        new MenuTest { name = CaseShop, prepare = PrepareShop,
            help = "Automática (1 s): compra por 100 y por 200, y no llega para 400." },
        new MenuTest { name = CaseEnemyAmmo, prepare = PrepareEnemyAmmo,
            help = "Automática (2 s): mata a 3 enemigos. Solo uno debe soltar munición." }
    };

    private static MenuTest CreateBossFocusTest() => new MenuTest { name = CaseBossFocus,
        prepare = () => PrepareBoss(8f, TestBossFocus),
        help = "Automática (1 s): golpes de un 1 % de su vida. Cada uno da de 2 a 10 de focus." };

    private static MenuTest CreateEchoTest() => new MenuTest { name = CaseEchoCooldown, prepare = PrepareEcho,
        help = "Automática (6 s): no esquives. Intenta dejar varios ecos seguidos." };

    private static MenuTest CreateClassInfoTest() => new MenuTest { name = CaseClassInfo, prepare = PrepareClassInfo,
        help = "Automática: los 5 tienen descripción, pasiva y activa. Mira en el lobby que se lean bien las dos versiones de la ficha." };

    // =========================
    // DOCTOR Y VENDEDOR
    // =========================

    private static void PrepareDoctor()
    {
        PrepareRoom();

        // Dos pociones gastadas sin esperar a beberlas
        for (int i = 0; i < 2; i++)
        {
            player.currentHp = 1f;
            player.Potions.TryDrink();
            player.Potions.Cancel();
        }

        player.currentHp = player.maxHP.Current;
        StartRoom("Room_Rest");

        if (player.Potions.Count != 1)
            Fail($"Descanso: quedan {player.Potions.Count} pociones al entrar y debería quedar 1");
    }

    private static void CheckPotionsRefilled()
    {
        if (player.Potions.Count != 3)
            Fail($"Doctor: deja {player.Potions.Count} pociones y deberían ser 3");
        else
            PassCase(CaseRest, "3 pociones, gratis");
    }

    private static void PrepareVendor()
    {
        PrepareRoom();
        player.gold = 120;
        player.currentAmmo = player.weaponRanged.maxAmmo / 2;
        StartRoom("Room_Rest");
    }

    // Vendor avisa después de cada compra
    private static void CheckAmmoBought(int goldBefore, int price, int ammoBefore, int amount)
    {
        int max = player.weaponRanged.maxAmmo;
        int expected = Mathf.Min(max, ammoBefore + Mathf.RoundToInt(max * 0.2f));

        if (player.gold != goldBefore - price || player.currentAmmo != expected)
            Fail($"Vendedor: por {price}, el oro pasa de {goldBefore} a {player.gold} y la munición, de {ammoBefore} a {player.currentAmmo}. Debería ser {expected}");
        else if (GameMenu.Instance.Current == GameMenu.MenuScreen.Shop)
            PassCase(CaseVendor, $"+{amount} de munición por {price} de oro");
    }

    private static void PrepareShop()
    {
        PrepareRoom();
        StartRoom("Room_Rest");
        runner.StartCoroutine(TestShop());
    }

    private static IEnumerator TestShop()
    {
        yield return null;
        Vendor vendor = Object.FindFirstObjectByType<Vendor>();
        int max = player.weaponRanged.maxAmmo;
        int part = Mathf.RoundToInt(max * 0.2f);
        string error = null;

        player.gold = 350;
        player.currentAmmo = 0;

        if (!vendor.BuyAmmo() || player.gold != 250 || player.currentAmmo != part)
            error ??= $"la primera compra deja {player.gold} de oro y {player.currentAmmo} balas";

        if (!vendor.BuyAmmo() || player.gold != 50 || player.currentAmmo != part * 2)
            error ??= $"la segunda compra deja {player.gold} de oro y {player.currentAmmo} balas";

        if (vendor.BuyAmmo() || player.gold != 50 || vendor.AmmoPrice != 400)
            error ??= $"la tercera cuesta {vendor.AmmoPrice} y se vende con 50 de oro";

        player.gold = 1000;
        player.currentAmmo = max;

        if (vendor.BuyAmmo() || player.gold != 1000)
            error ??= "cobra con la munición llena";

        // Otra sala de descanso
        RoomCombat.ClearInteractables();
        yield return null;
        StartRoom("Room_Rest");
        yield return null;
        int price = Object.FindFirstObjectByType<Vendor>().AmmoPrice;

        if (price != 100)
            error ??= $"en otra sala empieza en {price} y debería empezar en 100";

        player.gold = 0;
        Report(CaseShop, error, "100, 200 y 400; en otra sala, 100");
    }

    // =========================
    // MUNICIÓN DE LOS ENEMIGOS
    // =========================

    private static void PrepareEnemyAmmo()
    {
        PrepareRoom();
        runner.StartCoroutine(TestEnemyAmmo());
    }

    private static IEnumerator TestEnemyAmmo()
    {
        string error = null;

        foreach (string enemyName in enemyNames)
        {
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}{enemyName}.prefab");
            float chance = prefab.GetComponent<EnemyStats>().ammoDropChance;

            if (!Mathf.Approximately(chance, 0.1f))
                error ??= $"{enemyName} suelta munición el {chance * 100f:F0} % de las veces y debería ser el 10 %";
        }

        List<int> always = new();
        List<int> never = new();
        List<int> summoned = new();
        yield return KillForAmmo(true, 1f, always);
        yield return KillForAmmo(true, 0f, never);
        yield return KillForAmmo(false, 1f, summoned);

        // Medio punto de margen por el redondeo
        float limit = (player.weaponRanged.maxAmmo * 0.05f) + 0.51f;

        if (always.Count != 1 || always[0] < 1 || always[0] > limit)
            error ??= $"debería haber un montón de {limit:F0} como mucho y hay {always.Count}: {string.Join(", ", always)}";
        else if (never.Count > 0 || summoned.Count > 0)
            error ??= $"la sueltan un enemigo sin munición ({never.Count}) o un invocado ({summoned.Count})";

        Report(CaseEnemyAmmo, error, "un 10 % de las veces, hasta el 5 % de la máxima");
    }

    private static IEnumerator KillForAmmo(bool givesRewards, float chance, List<int> dropped)
    {
        GameObject obj = SpawnStillEnemy("Squishy");
        yield return new WaitForSeconds(0.3f);
        EnemyStats stats = obj.GetComponent<EnemyStats>();
        EnemyCombat enemy = obj.GetComponent<EnemyCombat>();
        enemy.givesRewards = givesRewards;
        stats.currentHealth = 1f;
        stats.goldDropChance = 0f;
        stats.ammoDropChance = chance;
        PlayerAttack.HitWithWeapon(player, enemy, AttackType.Ranged);

        foreach (AmmoPickup pickup in Object.FindObjectsByType<AmmoPickup>(FindObjectsSortMode.None))
        {
            dropped.Add(pickup.Amount);
            Object.Destroy(pickup.gameObject);
        }

        yield return null;
    }

    // =========================
    // FOCUS DEL JEFE
    // =========================

    // El jefe de prueba tiene 1500 de vida. Sin llegar al 80 %, que es su primer umbral
    private static IEnumerator TestBossFocus(Boss boss)
    {
        const float onePercent = 15f;
        string error = null;
        float min = float.MaxValue;
        float max = 0f;

        if (!Same(FocusFromHit(boss, onePercent / 2f), 0f))
            error = "da focus con medio 1 %";

        if (FocusFromHit(boss, onePercent / 2f) < 2f)
            error ??= "dos golpes de medio 1 % no dan focus";

        for (int i = 0; i < 14; i++)
        {
            float gained = FocusFromHit(boss, onePercent);
            min = Mathf.Min(min, gained);
            max = Mathf.Max(max, gained);
        }

        if (min < 2f || max > 10f || min == max)
            error ??= $"un 1 % da entre {min:F0} y {max:F0}, y debería variar entre 2 y 10";

        float four = FocusFromHit(boss, onePercent * 4f);

        if (four < 8f || four > 40f)
            error ??= $"un golpe del 4 % da {four:F0} y debería dar de 8 a 40";

        FinishBossTest(boss, CaseBossFocus, error, $"14 golpes del 1 % dan entre {min:F0} y {max:F0}");
        yield break;
    }

    private static float FocusFromHit(Boss boss, float damage)
    {
        player.currentFocus = 0f;
        HitBoss(boss, damage);
        return player.currentFocus;
    }

    // =========================
    // PERSONAJES
    // =========================

    private static void PrepareEcho()
    {
        PrepareRoom();
        UseClass("Class_Blade");
        runner.StartCoroutine(TestEcho());
    }

    private static int CountEchoes() => Object.FindObjectsByType<BladeEcho>(FindObjectsSortMode.None).Length;

    private static IEnumerator TestEcho()
    {
        string error = null;
        yield return null;
        CombatEvents.OnDash?.Invoke(player);
        CombatEvents.OnDash?.Invoke(player);

        if (CountEchoes() != 1)
            error = $"dos esquivas seguidas dejan {CountEchoes()} ecos";

        yield return new WaitForSeconds(4.7f);
        CombatEvents.OnDash?.Invoke(player);

        if (CountEchoes() != 1)
            error ??= "deja otro antes de los 5 s";

        yield return new WaitForSeconds(0.5f);

        if (CountEchoes() != 0)
            error ??= "el eco dura más de 5 s";

        CombatEvents.OnDash?.Invoke(player);

        if (CountEchoes() != 1)
            error ??= "a los 5 s no deja otro";

        UseClass("Class_Levee");
        Report(CaseEchoCooldown, error, "solo uno, y otro a los 5 s");
    }

    private static void PrepareClassInfo()
    {
        PrepareRoom();
        string error = null;

        foreach (SOPlayerClass c in classes)
        {
            string[] texts = { c.description, c.passive.abilityName, c.passive.description, c.active.abilityName, c.active.description,
                c.passive.GetDetails(c), c.active.GetDetails(c) };

            if (System.Array.Exists(texts, string.IsNullOrWhiteSpace))
                error ??= $"a {c.name} le falta algún texto";
        }

        Report(CaseClassInfo, error, $"{classes.Count} personajes con todos los textos");
    }
}
#endif
