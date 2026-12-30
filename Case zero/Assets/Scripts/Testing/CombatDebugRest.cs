#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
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
    private const string CaseShopClue = "comprar pistas al vendedor";
    private const string CaseShopItems = "objetos del vendedor";
    private const string CaseShopItemsManual = "comprar un objeto al vendedor";
    private const string CaseEnemyAmmo = "munición que sueltan los enemigos";
    private const string CaseBossFocus = "focus por dañar al jefe";
    private const string CaseEchoCooldown = "un eco de Blade cada 5 s";
    private const string CaseClassInfo = "ficha de los personajes";

    private static MenuTest CreateDoctorTest() => new MenuTest { name = CaseRest, prepare = PrepareDoctor,
        help = "Te queda 1 poción. Acércate al doctor (blanco, a la derecha) y pulsa Espacio." };

    private static List<MenuTest> CreateShopTests() => new()
    {
        new MenuTest { name = CaseVendor, prepare = PrepareVendor,
            help = "Tienes 270 de oro y media munición. Acércate al vendedor (azul), pulsa Espacio y compra munición y una pista: quedan 20." },
        new MenuTest { name = CaseShop, prepare = PrepareShop,
            help = "Automática (1 s): compra por 100 y por 200, y no llega para 400." },
        new MenuTest { name = CaseShopClue, prepare = PrepareShopClue,
            help = "Automática (5 s): no toques nada. Compra 3 pistas por 150, 200 y 250, y no llega para otra." },
        new MenuTest { name = CaseShopItems, prepare = PrepareShopItems,
            help = "Automática (6 s): no toques nada. Compra los tres, y otro con los huecos llenos: cancelar no cobra." },
        new MenuTest { name = CaseShopItemsManual, prepare = PrepareShopItemsManual,
            help = "Piso 8, 3000 de oro y un hueco libre. Pon el ratón sobre cada objeto para ver qué hace y compra dos: el segundo te pide cuál cambias." },
        new MenuTest { name = CaseEnemyAmmo, prepare = PrepareEnemyAmmo,
            help = "Automática (2 s): mata a 3 enemigos. Solo uno debe soltar munición." }
    };

    private static MenuTest CreateBossFocusTest() => new MenuTest { name = CaseBossFocus,
        prepare = () => PrepareBoss(8f, TestBossFocus),
        help = "Automática (1 s): golpes de un 1 % de su vida. Cada uno da de 2 a 8 de focus." };

    private static MenuTest CreateEchoTest() => new MenuTest { name = CaseEchoCooldown, prepare = PrepareEcho,
        help = "Automática (6 s): no esquives. Intenta dejar varios ecos seguidos." };

    private static MenuTest CreateClassInfoTest() => new MenuTest { name = CaseClassInfo, prepare = PrepareClassInfo,
        help = "Automática: los 5 tienen todos los textos, 4 pistas por habilidad y medalla, y nada se sale de su recuadro en las dos versiones de la ficha." };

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
        player.gold = 270;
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

    private static void PrepareShopClue()
    {
        PrepareRoom();
        UseClass("Class_Levee");
        StartRoom("Room_Rest");
        runner.StartCoroutine(TestShopClue());
    }

    // Pulsa los botones de verdad, como haría el jugador
    private static IEnumerator TestShopClue()
    {
        yield return null;
        GameMenu menu = GameMenu.Instance;
        Vendor vendor = Object.FindFirstObjectByType<Vendor>();
        Button buy = menu.transform.Find("Shop/Clue").GetComponent<Button>();
        Button card = menu.transform.Find("ClueSelect/Card1").GetComponent<Button>();
        string error = null;

        player.gold = 650;
        int gold = player.gold;
        menu.OpenShop(vendor);

        foreach (int cost in new[] { 150, 200, 250 })
        {
            // Recién abierta no vende, para que un doble clic no compre dos
            buy.onClick.Invoke();

            if (player.gold != gold)
                error ??= "vende nada más abrirse la tienda";

            yield return new WaitForSecondsRealtime(0.5f);

            if (!buy.interactable || buy.transform.Find("Price/Now").GetComponent<TextMeshProUGUI>().text != cost.ToString())
                error ??= $"el botón debería pedir {cost} y poderse pulsar";

            buy.onClick.Invoke();
            gold -= cost;

            if (player.gold != gold || menu.Current != GameMenu.MenuScreen.ClueSelect)
            {
                Report(CaseShopClue, $"tras pagar {cost} quedan {player.gold} de oro, deberían quedar {gold}, y la pantalla es {menu.Current}", "");
                yield break;
            }

            // Las cartas tardan medio segundo en responder
            yield return new WaitForSecondsRealtime(0.8f);
            float[] before = GetClueStats();
            card.onClick.Invoke();
            float[] after = GetClueStats();
            int changed = 0;

            for (int i = 0; i < before.Length; i++)
                if (after[i] > before[i])
                    changed++;

            if (changed != 1)
                error ??= $"la pista cambia {changed} estadísticas y debería cambiar 1";
            else if (menu.Current != GameMenu.MenuScreen.Shop)
                error ??= $"tras elegir sale {menu.Current} y debería volver a la tienda";
        }

        yield return new WaitForSecondsRealtime(0.5f);

        if (buy.interactable || vendor.BuyClue() || player.gold != 50 || vendor.CluePrice != 300)
            error ??= $"la cuarta cuesta {vendor.CluePrice} y debería costar 300 y no venderse con 50 de oro";
        else if (vendor.AmmoPrice != 100)
            error ??= $"comprar pistas deja la munición en {vendor.AmmoPrice} y debería seguir en 100";

        menu.transform.Find("Shop/Back").GetComponent<Button>().onClick.Invoke();

        if (menu.Current != GameMenu.MenuScreen.None)
            error ??= $"al volver sale {menu.Current} y debería seguir la partida";

        // Otra sala de descanso
        RoomCombat.ClearInteractables();
        yield return null;
        StartRoom("Room_Rest");
        yield return null;
        int price = Object.FindFirstObjectByType<Vendor>().CluePrice;

        if (price != 150)
            error ??= $"en otra sala empieza en {price} y debería empezar en 150";

        player.gold = 0;
        Report(CaseShopClue, error, "150, 200 y 250; en otra sala, 150");
    }

    // Cinco o seis objetos al azar en los huecos y el vendedor del piso 8
    private static void PrepareItemShop(int items, int gold)
    {
        PrepareRoom();
        SetRoomNumber(floorEnds[7] - 1);

        for (int i = 0; i < items; i++)
            player.Items.TryAdd(SOItem.Roll(player.Items, 1));

        player.gold = gold;
        StartRoom("Room_Rest");
    }

    private static void PrepareShopItemsManual() => PrepareItemShop(5, 3000);

    // Vendor avisa después de cada compra
    private static void CheckItemBought(Vendor.Offer offer)
    {
        if (!offer.isSold || !player.Items.Has(offer.item))
            Fail($"Vendedor: cobra {offer.item.DisplayName} y no lo da");
        else if (player.Items.IsFull && Object.FindFirstObjectByType<ItemPickup>() != null)
            PassCase(CaseShopItemsManual, $"{offer.item.DisplayName} por {offer.Price} de oro, y el cambiado queda en el suelo");
    }

    private static void PrepareShopItems()
    {
        PrepareItemShop(0, 0);
        runner.StartCoroutine(TestShopItems());
    }

    // Pulsa los botones de verdad, como haría el jugador
    private static IEnumerator TestShopItems()
    {
        int[] prices = { 50, 100, 250, 500, 1000 };
        yield return null;
        GameMenu menu = GameMenu.Instance;
        Vendor vendor = Object.FindFirstObjectByType<Vendor>();
        string error = vendor.Offers.Count != 3 ? $"ofrece {vendor.Offers.Count} objetos y deberían ser 3" : null;
        HashSet<string> names = new();
        int total = 0;

        foreach (Vendor.Offer offer in vendor.Offers)
        {
            total += offer.Price;

            if (!names.Add(offer.item.name))
                error ??= $"repite {offer.item.DisplayName}";
            else if (offer.Price != prices[(int)offer.item.rarity])
                error ??= $"{offer.item.DisplayName} cuesta {offer.Price} y debería costar {prices[(int)offer.item.rarity]}";

            if (total > offer.Price && offer.item.rarity < vendor.Offers[names.Count - 2].item.rarity)
                error ??= "no van de menor a mayor rareza";

            player.gold = offer.Price - 1;

            if (vendor.BuyItem(offer) || player.gold != offer.Price - 1)
                error ??= "vende sin oro suficiente";
        }

        // Los tres, uno detrás de otro
        player.gold = total + 10;
        menu.OpenShop(vendor);
        yield return new WaitForSecondsRealtime(0.5f);

        for (int i = 0; i < vendor.Offers.Count; i++)
        {
            Button buy = FindItemButton(i);
            buy.onClick.Invoke();

            if (!player.Items.Has(vendor.Offers[i].item) || buy.interactable)
                error ??= $"el objeto {i + 1} no se compra, o se puede volver a comprar";
        }

        if (player.gold != 10 || player.Items.Items.Count != 3)
            error ??= $"tras comprar los tres quedan {player.gold} de oro, y deberían ser 10";

        // Con los 6 huecos llenos, en otra sala
        while (!player.Items.IsFull)
            player.Items.TryAdd(SOItem.Roll(player.Items, 1));

        menu.transform.Find("Shop/Back").GetComponent<Button>().onClick.Invoke();
        RoomCombat.ClearInteractables();
        yield return null;
        StartRoom("Room_Rest");
        yield return null;
        vendor = Object.FindFirstObjectByType<Vendor>();
        Vendor.Offer wanted = vendor.Offers[0];
        SOItem old = player.Items.Items[0];
        player.gold = wanted.Price;
        menu.OpenShop(vendor);
        yield return new WaitForSecondsRealtime(0.5f);
        FindItemButton(0).onClick.Invoke();

        if (menu.Current != GameMenu.MenuScreen.ItemReplace || player.gold != wanted.Price)
            error ??= "con los huecos llenos no pregunta cuál se cambia, o cobra antes de elegir";

        yield return new WaitForSecondsRealtime(0.7f);
        menu.transform.Find("ItemReplace/Leave").GetComponent<Button>().onClick.Invoke();

        if (menu.Current != GameMenu.MenuScreen.Shop || player.gold != wanted.Price || wanted.isSold)
            error ??= "al cancelar no vuelve a la tienda, o cobra";

        yield return new WaitForSecondsRealtime(0.5f);
        FindItemButton(0).onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.7f);
        menu.transform.Find("ItemReplace/Slot1").GetComponent<Button>().onClick.Invoke();
        ItemPickup left = Object.FindFirstObjectByType<ItemPickup>();

        if (player.gold != 0 || player.Items.Items[0] != wanted.item || left == null || left.Item != old)
            error ??= $"al cambiarlo quedan {player.gold} de oro, o el que había no está en el suelo";
        else if (menu.Current != GameMenu.MenuScreen.Shop)
            error ??= $"al cambiarlo sale {menu.Current} y debería volver a la tienda";

        menu.transform.Find("Shop/Back").GetComponent<Button>().onClick.Invoke();
        player.Items.Clear();
        Report(CaseShopItems, error, "3 distintos con su precio, y con los huecos llenos se cambia uno");
    }

    private static Button FindItemButton(int index)
    {
        return GameMenu.Instance.transform.Find("Shop/Item" + (index + 1)).GetComponent<Button>();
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

    // El jefe de prueba tiene 900 de vida. Sin llegar al 80 %, que es su primer umbral
    private static IEnumerator TestBossFocus(Boss boss)
    {
        const float onePercent = 9f;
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

        if (min < 2f || max > 8f || min == max)
            error ??= $"un 1 % da entre {min:F0} y {max:F0}, y debería variar entre 2 y 8";

        float four = FocusFromHit(boss, onePercent * 4f);

        if (four < 8f || four > 32f)
            error ??= $"un golpe del 4 % da {four:F0} y debería dar de 8 a 32";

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
            string[] texts = { c.Description, c.passive.DisplayName, c.passive.Description, c.active.DisplayName, c.active.Description,
                c.passive.GetDetails(c), c.active.GetDetails(c) };

            if (System.Array.Exists(texts, string.IsNullOrWhiteSpace))
                error ??= $"a {c.name} le falta algún texto";
            else if (c.passive.GetUpgrades().Length != PlayerStats.KeyCluesPerAbility || c.active.GetUpgrades().Length != PlayerStats.KeyCluesPerAbility)
                error ??= $"{c.name} no tiene 4 pistas en cada habilidad";
        }

        foreach (Medal medal in System.Enum.GetValues(typeof(Medal)))
            if (Medals.GetSprite(medal) == null)
                error ??= $"falta el dibujo de la medalla {medal}";

        error ??= FindDetailsOverflow();

        Report(CaseClassInfo, error, $"{classes.Count} personajes con todos los textos, y todos caben");
    }

    // Escribe la ficha de cada personaje en las dos versiones y busca un texto que no quepa
    private static string FindDetailsOverflow()
    {
        ClassDetails details = GameMenu.Instance.GetComponentInChildren<ClassDetails>(true);
        details.gameObject.SetActive(true);
        string error = null;

        for (int version = 0; version < 2; version++)
        {
            // Dos veces: queda como estaba
            GameSettings.ToggleClassSummary();

            foreach (SOPlayerClass c in classes)
            {
                details.Open(c, Medal.Bronze);

                foreach (TextMeshProUGUI text in details.GetComponentsInChildren<TextMeshProUGUI>())
                {
                    text.ForceMeshUpdate();

                    if (text.isTextOverflowing)
                        error ??= $"en la ficha de {c.name}, versión {(GameSettings.ClassSummary ? "resumida" : "extendida")}, no cabe {text.transform.parent.name}/{text.name}";
                }
            }
        }

        details.gameObject.SetActive(false);
        return error;
    }
}
#endif
