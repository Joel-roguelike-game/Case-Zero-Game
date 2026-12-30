#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/*
 * CombatDebugKeyClues (TEMPORAL)
 *
 * Pruebas de las pistas clave, solo en el editor: cuándo sale el panel, qué deja elegir y lo
 * que cambia cada mejora. Cada habilidad se prueba con todas las suyas puestas a la vez. Los
 * números esperados están escritos aquí, no leídos de los assets.
 */
public static partial class CombatDebug
{
    private const string CaseKeyFlow = "pistas clave: 4 elecciones en una run";
    private const string CaseKeyPanel = "pistas clave: panel de los 5 personajes";
    private const string CaseKeyLeveePassive = "pistas clave: pasiva de Levee";
    private const string CaseKeyLeveeActive = "pistas clave: activa de Levee";
    private const string CaseKeyXenoPassive = "pistas clave: pasiva de Xeno";
    private const string CaseKeyXenoActive = "pistas clave: activa de Xeno";
    private const string CaseKeyBladePassive = "pistas clave: pasiva de Blade";
    private const string CaseKeyBladeActive = "pistas clave: activa de Blade";
    private const string CaseKeyCaelaPassive = "pistas clave: pasiva de Caela";
    private const string CaseKeyCaelaActive = "pistas clave: activa de Caela";
    private const string CaseKeyZhexPassive = "pistas clave: pasiva de Zhex";
    private const string CaseKeyZhexActive = "pistas clave: activa de Zhex";

    private static List<MenuTest> CreateKeyClueTests() => new()
    {
        new MenuTest { name = CaseKeyFlow, prepare = PrepareKeyFlow,
            help = "Automática (8 s): termina los pisos 1, 2, 3, 5 y 7 y elige sola. En el 2 no sale el panel." },
        new MenuTest { name = CaseKeyPanel, prepare = PrepareKeyPanel,
            help = "Manual: sale el panel de cada personaje a mitad de run. Lee que todo quepa y elige una en cada uno." },
        new MenuTest { name = CaseKeyLeveePassive, prepare = () => PrepareWeapon("Class_Levee", null, TestKeyLeveePassive),
            help = "Automática (2 s): un disparo deductor siempre crítico, más fuerte, y que da munición." },
        new MenuTest { name = CaseKeyLeveeActive, prepare = () => PrepareWeapon("Class_Levee", null, TestKeyLeveeActive),
            help = "Automática (8 s): marca a 3 de 4 enemigos. Matar a uno quita la espera." },
        new MenuTest { name = CaseKeyXenoPassive, prepare = () => PrepareWeapon("Class_Xeno", null, TestKeyXenoPassive),
            help = "Automática (3 s): la barra llega a 120, y al usar la activa se queda en 30." },
        new MenuTest { name = CaseKeyXenoActive, prepare = () => PrepareWeapon("Class_Xeno", null, TestKeyXenoActive),
            help = "Automática (8 s): cuesta 400, pega más y pierde vida más despacio." },
        new MenuTest { name = CaseKeyBladePassive, prepare = () => PrepareWeapon("Class_Blade", null, TestKeyBladePassive),
            help = "Automática (5 s): el eco llega más lejos, mata a un enemigo y desaparece a los 4 s." },
        new MenuTest { name = CaseKeyBladeActive, prepare = () => PrepareWeapon("Class_Blade", null, TestKeyBladeActive),
            help = "Automática (3 s): Blade cambia de sitio con su eco y deja otro donde estaba." },
        new MenuTest { name = CaseKeyCaelaPassive, prepare = () => PrepareWeapon("Class_Caela", null, TestKeyCaelaPassive),
            help = "Automática (15 s): un parry a dos ataques da 2 cargas. La primera se pierde a los 12 s." },
        new MenuTest { name = CaseKeyCaelaActive, prepare = () => PrepareWeapon("Class_Caela", null, TestKeyCaelaActive),
            help = "Automática (2 s): espera 1,5 s en Represalia, devuelve 691 y se cura." },
        new MenuTest { name = CaseKeyZhexPassive, prepare = () => PrepareWeapon("Class_Zhex", null, TestKeyZhexPassive),
            help = "Automática (1 s): contagio, Mordisco y una herida que pasa a dos enemigos." },
        new MenuTest { name = CaseKeyZhexActive, prepare = () => PrepareWeapon("Class_Zhex", null, TestKeyZhexActive),
            help = "Automática (8 s): un enemigo sale de la zona y sigue lento. Al acabar, Mordisco a los dos." }
    };

    private static void Upgrade(int passive, int active)
    {
        for (int i = 0; i < passive; i++)
            player.ApplyKeyClue(false);

        for (int i = 0; i < active; i++)
            player.ApplyKeyClue(true);
    }

    // =========================
    // PANEL
    // =========================

    private static void PrepareKeyFlow()
    {
        PrepareRoom();
        UseClass("Class_Levee");
        runner.StartCoroutine(TestKeyFlow());
    }

    private static Button GetKeyRow(string rowName) => GameMenu.Instance.transform.Find("KeyClue/" + rowName).GetComponent<Button>();

    // Las que se pueden pulsar, como "Passive1 Active2"
    private static string GetKeyRows()
    {
        List<string> rows = new();

        foreach (string side in new[] { "Passive", "Active" })
            for (int i = 1; i <= 4; i++)
                if (GetKeyRow(side + i).interactable)
                    rows.Add(side + i);

        return string.Join(" ", rows);
    }

    private static int CountDoors() => Object.FindObjectsByType<RoomDoor>(FindObjectsSortMode.None).Length;

    /*
     * Termina cada piso y pulsa los botones de verdad. Elige activa, pasiva, activa y activa.
     */
    private static IEnumerator TestKeyFlow()
    {
        (int room, string offered, string choice)[] floors =
        {
            (floorEnds[0], "Passive1 Active1", "Active1"),
            (floorEnds[2], "Passive1 Active2", "Passive1"),
            (floorEnds[4], "Passive2 Active2", "Active2"),
            (floorEnds[6], "Passive2 Active3", "Active3")
        };
        string error = null;

        // El piso 2 acaba en jefe: puertas sin panel
        yield return null;
        SetRoomNumber(floorEnds[1]);
        CompleteRoom();
        yield return null;

        if (GameMenu.Instance.Current != GameMenu.MenuScreen.None || CountDoors() == 0)
            error = "al terminar el piso 2 no se abren las puertas directamente";

        foreach (var (room, offered, choice) in floors)
        {
            SetRoomNumber(room);
            CompleteRoom();
            yield return null;

            if (CountDoors() > 0)
                error ??= $"tras la sala {room} las puertas se abren antes de elegir";

            float limit = Time.unscaledTime + 3f;

            while (GameMenu.Instance.Current != GameMenu.MenuScreen.KeyClue && Time.unscaledTime < limit)
                yield return null;

            if (GameMenu.Instance.Current != GameMenu.MenuScreen.KeyClue)
            {
                Report(CaseKeyFlow, $"tras la sala {room} no sale el panel", "");
                yield break;
            }

            if (GetKeyRows() != "")
                error ??= "se puede elegir nada más salir el panel";

            yield return new WaitForSecondsRealtime(0.8f);

            if (GetKeyRows() != offered)
                error ??= $"tras la sala {room} se puede elegir [{GetKeyRows()}] y debería ser [{offered}]";

            GetKeyRow(choice).onClick.Invoke();
            yield return null;

            if (GameMenu.Instance.Current != GameMenu.MenuScreen.None || CountDoors() == 0)
                error ??= $"tras elegir en la sala {room} no se abren las puertas";
        }

        if (player.PassiveUpgrades != 1 || player.ActiveUpgrades != 3)
            error ??= $"acaba con {player.PassiveUpgrades} de pasiva y {player.ActiveUpgrades} de activa, y deberían ser 1 y 3";

        player.LoadClass(player.pClass);

        if (player.PassiveUpgrades + player.ActiveUpgrades != 0)
            error ??= "las mejoras siguen puestas en la run siguiente";

        Report(CaseKeyFlow, error, "sale al terminar los pisos 1, 3, 5 y 7, y solo deja elegir la siguiente de cada lado");
    }

    private static void PrepareKeyPanel()
    {
        PrepareRoom();
        runner.StartCoroutine(TestKeyPanel());
    }

    private static IEnumerator TestKeyPanel()
    {
        string error = null;

        // El menú de pruebas tarda un momento en devolver el control
        yield return new WaitForSecondsRealtime(0.3f);

        foreach (SOPlayerClass c in classes)
        {
            if (c.passive.GetUpgrades().Length != 4 || c.active.GetUpgrades().Length != 4)
                error ??= $"{c.name} no tiene 4 mejoras de cada";

            player.LoadClass(c);
            Upgrade(1, 2);
            bool finished = false;
            GameMenu.Instance.OpenKeyClue(player, () => finished = true);
            yield return new WaitForSecondsRealtime(0.8f);

            if (GetKeyRows() != "Passive2 Active3")
                error ??= $"{c.name} deja elegir [{GetKeyRows()}] y debería ser [Passive2 Active3]";

            while (!finished)
                yield return null;
        }

        player.LoadClass(player.pClass);
        Report(CaseKeyPanel, error, "4 mejoras de pasiva y 4 de activa, y solo se elige la siguiente");
    }

    // =========================
    // LEVEE Y XENO
    // =========================

    // La pistola tiene 400 de máximo: el disparo da 20 y gasta 1
    private static IEnumerator TestKeyLeveePassive()
    {
        Upgrade(4, 0);
        List<EnemyCombat> targets = SpawnMeleeTargets(Vector2.right * 4f, new Vector2(4f, 3f));
        SetCrit(30f);
        ((LeveePassive)player.classPassive).Fill(player);
        yield return new WaitForSeconds(1.2f);

        player.currentAmmo = 100;
        float expected = RangedDamage(40f) * 3.5f * (player.critDamage.Current + 30f) / 100f;
        Handler.TryShoot(Vector2.right);
        yield return new WaitForSeconds(0.2f);

        List<DamageContext> shared = weaponHits.FindAll(hit => hit.target == targets[1]);
        string error = CheckHits("el primero", targets[0], expected);

        if (shared.Count != 1 || !Same(shared[0].damage, expected * 0.4f))
            error ??= $"el otro recibe [{ToText(shared.ConvertAll(hit => hit.damage))}] y debería recibir {expected * 0.4f:F1}";
        else if (player.currentAmmo != 119)
            error ??= $"queda con {player.currentAmmo} balas y deberían ser 119";

        Report(CaseKeyLeveePassive, error, $"{expected:F1} siempre crítico, un 40 % a los cercanos y 20 balas");
    }

    private static IEnumerator TestKeyLeveeActive()
    {
        Upgrade(0, 4);
        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(4f, 0f), new Vector2(-4f, 0f), new Vector2(0f, 3f), new Vector2(0f, -3f));
        yield return null;
        player.TryActivate();

        // Un golpe a cada uno: el marcado recibe un 65 % más
        float normal = RangedDamage(40f);
        List<EnemyCombat> marked = new();
        string error = null;

        foreach (EnemyCombat target in targets)
        {
            weaponHits.Clear();
            HitRanged(target);
            float damage = DirectHits(target)[0];

            if (Same(damage, normal * 1.65f))
                marked.Add(target);
            else if (!Same(damage, normal))
                error ??= $"un enemigo recibe {damage:F1} y debería recibir {normal:F1} o {normal * 1.65f:F1}";

            // Los otros 3, una vez cada uno. Al que está marcado también se le suma su 65 %
            List<DamageContext> shared = weaponHits.FindAll(hit => hit.target != target);
            bool isMarked = marked.Contains(target);

            if (shared.Count != (isMarked ? 3 : 0))
                error ??= $"golpear a un {(isMarked ? "marcado" : "no marcado")} daña {shared.Count} veces a los demás";
            else if (isMarked && shared.Exists(hit => !Same(hit.damage, damage * 0.15f) && !Same(hit.damage, damage * 0.15f * 1.65f)))
                error ??= $"los demás reciben [{ToText(shared.ConvertAll(hit => hit.damage))}] y debería ser un 15 % de {damage:F1}";
        }

        if (marked.Count != 3)
        {
            Report(CaseKeyLeveeActive, $"marca a {marked.Count} enemigos y deberían ser 3", "");
            yield break;
        }

        // Muere el último marcado, no el primero. También la máxima: así no cuenta como perder cuartos
        EnemyStats dying = marked[2].GetComponent<EnemyStats>();
        dying.baseHealth = 1f;
        dying.currentHealth = 1f;
        HitRanged(marked[2]);

        // La barra llena se vacía sola a los 6 s
        yield return new WaitForSeconds(6.3f);
        error ??= CheckStacks("al vaciarse tras matar a un marcado", 0);
        SetCrit(100f);
        HitRanged(marked[0]);
        error ??= CheckStacks("con un crítico justo después", 1);
        Report(CaseKeyLeveeActive, error, "3 marcados, un 65 % más de daño, un 15 % a los demás y sin espera si muere uno");
    }

    private static IEnumerator TestKeyXenoPassive()
    {
        Upgrade(4, 0);
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        XenoPassive passive = (XenoPassive)player.classPassive;
        health.TakeDamage(20f);
        float first = passive.GetArmor(player);
        float firstDamage = player.caCDmg.Current;

        // El máximo es 120. Entre golpes hay 0,5 s de invulnerabilidad
        for (int i = 0; i < 2; i++)
        {
            yield return new WaitForSeconds(1.1f);
            RefillPlayer();
            health.TakeDamage(110f);
        }

        float most = passive.GetArmor(player);
        player.currentHp = 40f;
        player.TryActivate();
        float kept = passive.GetArmor(player);
        string error = null;

        if (!Same(first, 15f) || !Same(firstDamage, 11.5f))
            error = $"20 de daño dan {first:F1} de coraza y deja {firstDamage:F1} de daño, y deberían ser 15 y 11,5";
        else if (!Same(most, 120f))
            error = $"el máximo de coraza es {most:F1} y debería ser 120";
        else if (!Same(kept, 30f) || !Same(player.caCDmg.Current, 16.9f))
            error = $"con la activa conserva {kept:F1} y tiene {player.caCDmg.Current:F1} de daño, y deberían ser 30 y 16,9";
        else if (!Same(player.currentHp, 96f))
            error = $"la activa cura hasta {player.currentHp:F1} y debería ser 96: 20 más un 30 % de 120";

        Report(CaseKeyXenoPassive, error, "un 75 % del daño, máximo 120, un 10 % como daño, y conserva 30");
    }

    private static IEnumerator TestKeyXenoActive()
    {
        Upgrade(0, 4);
        XenoPassive passive = (XenoPassive)player.classPassive;
        player.TryActivate();
        float melee = player.caCDmg.Current;
        float ranged = player.distDmg.Current;
        float focus = player.currentFocus;
        yield return new WaitForSeconds(7.2f);

        float lost = 120f - player.currentHp;
        float armor = passive.GetArmor(player);
        player.TryActivate();
        yield return null;
        yield return null;
        float cooldown = player.ActiveCooldownLeft;
        string error = null;

        if (!Same(melee, 15f) || !Same(ranged, 16f))
            error = $"hace {melee:F1} y {ranged:F1} de daño, y deberían ser 15 y 16";
        else if (!Same(focus, 200f))
            error = $"quedan {focus:F0} de focus y deberían ser 200";
        else if (Mathf.Abs(lost - 6.6f) > 0.6f)
            error = $"en 2,2 s pierde {lost:F1} de vida y deberían ser unos 6,6";
        else if (!Same(armor, lost * 0.5f))
            error = $"gana {armor:F1} de coraza y debería ser la mitad de {lost:F1}";
        else if (cooldown is <= 14f or > 15f)
            error = $"el cooldown es de {cooldown:F1} s y debería ser de 15";

        Report(CaseKeyXenoActive, error, "400 de focus, un 50 y un 60 % más de daño, un 2,5 % por segundo, la mitad a coraza y 15 s");
    }

    // =========================
    // BLADE
    // =========================

    /*
     * El eco, lejos del jugador. La Daga llega a 2,8: al segundo enemigo solo lo alcanza con el
     * metro de más.
     */
    private static IEnumerator TestKeyBladePassive()
    {
        Upgrade(4, 0);
        player.transform.position += Vector3.left * 7f;
        yield return new WaitForFixedUpdate();

        Vector2 center = Vector2.right * 8f;
        List<EnemyCombat> targets = SpawnMeleeTargets(center + (Vector2.right * 2f), center + (Vector2.up * 4f));
        CombatEvents.OnDash?.Invoke(player);
        float start = Time.time;
        BladeEcho echo = Object.FindFirstObjectByType<BladeEcho>();
        echo.transform.position = player.transform.position + (Vector3)center;
        yield return new WaitForSeconds(0.2f);

        AttackContext attack = new AttackContext(Vector2.left, AttackType.Melee, player, AttackSource.Player);
        echo.MimicAttack(attack);
        yield return new WaitForSeconds(0.3f);
        float expected = MeleeDamage(player.weaponMelee.damagePercent) * 1.35f;
        string error = CheckHits("el cercano", targets[0], expected) ?? CheckHits("el lejano", targets[1], expected);

        // El segundo golpe mata al primero
        int ammoGain = Mathf.RoundToInt(player.weaponRanged.maxAmmo * 0.05f);
        targets[0].GetComponent<EnemyStats>().currentHealth = 1f;
        player.currentAmmo = 10;
        player.currentStamina = 10f;
        echo.MimicAttack(attack);
        yield return new WaitForSeconds(0.2f);
        float stamina = player.currentStamina - 10f;

        if (player.currentAmmo != 10 + ammoGain)
            error ??= $"matar con el eco deja {player.currentAmmo} balas y deberían ser {10 + ammoGain}";
        else if (stamina < 14.9f || stamina > 15.1f + (player.StaminaPerSecond * 0.4f))
            error ??= $"matar con el eco da {stamina:F1} de energía y deberían ser 15";

        while (Time.time < start + 3.8f)
            yield return null;

        CombatEvents.OnDash?.Invoke(player);
        int before = CountEchoes();

        while (Time.time < start + 4.2f)
            yield return null;

        int after = CountEchoes();
        CombatEvents.OnDash?.Invoke(player);

        if (before != 1 || after != 0 || CountEchoes() != 1)
            error ??= $"hay {before} ecos a los 3,8 s, {after} a los 4,2 y {CountEchoes()} tras otro dash. Deberían ser 1, 0 y 1";

        Report(CaseKeyBladePassive, error, $"{expected:F1} de daño, 1 m más, {ammoGain} balas y 15 de energía por baja, y 4 s de eco y de espera");
    }

    private static IEnumerator TestKeyBladeActive()
    {
        Upgrade(0, 4);
        float maxFocus = player.maxFocus.Current;
        player.currentFocus = maxFocus;
        EnemyCombat target = SpawnMeleeTargets(new Vector2(0f, 2f))[0];
        EnemyStats targetStats = target.GetComponent<EnemyStats>();
        yield return null;

        // El eco se queda aquí y Blade se aparta
        CombatEvents.OnDash?.Invoke(player);
        Vector3 echoPosition = player.transform.position;
        Vector3 away = echoPosition + (Vector3.right * 5f);
        player.transform.position = away;
        yield return new WaitForSeconds(0.5f);

        targetStats.currentStability = 5f;
        SOWeapon melee = player.weaponMelee;
        SOWeapon ranged = player.weaponRanged;
        float expected = (melee.flatDamage + ranged.flatDamage + ((13f + 11f) * 2.25f * (melee.damagePercent + ranged.damagePercent) / 100f)) * 1.25f;
        player.TryActivate();
        float focus = player.currentFocus;
        yield return null;
        yield return null;

        string error = CheckHits("el enemigo junto al eco", target, expected);
        BladeEcho left = Object.FindFirstObjectByType<BladeEcho>();

        if (!Same(maxFocus, 300f) || !Same(focus, 190f))
            error ??= $"el máximo es {maxFocus:F0} y quedan {focus:F0} de focus, y deberían ser 300 y 190";
        else if (CountEchoes() != 1 || Vector2.Distance(left.transform.position, away) > 0.3f)
            error ??= $"hay {CountEchoes()} ecos, y debería haber uno donde estaba Blade";
        else if (left.RemainingTime < 4f || left.RemainingTime > 4.6f)
            error ??= $"al eco nuevo le quedan {left.RemainingTime:F1} s y deberían ser unos 4,5";

        yield return new WaitForSeconds(1.5f);
        float fast = player.moveSpeed.Current;
        yield return new WaitForSeconds(0.8f);

        if (!Same(fast, 15.6f) || !Same(player.moveSpeed.Current, 12f))
            error ??= $"va a {fast:F1} a los 1,5 s y a {player.moveSpeed.Current:F1} a los 2,3, y deberían ser 15,6 y 12";

        Report(CaseKeyBladeActive, error, $"{expected:F1} de explosión, 40 de focus por la rotura, otro eco y 2 s de velocidad");
    }

    // =========================
    // CAELA Y ZHEX
    // =========================

    private static IEnumerator TestKeyCaelaPassive()
    {
        Upgrade(4, 0);
        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(4f, 1f), new Vector2(4f, -1f), new Vector2(4f, 0f));
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        List<float> waits = new();
        yield return new WaitForSeconds(0.2f);

        float start = Time.time;
        player.GetComponent<PlayerMovement>().TryParry();

        foreach (EnemyCombat target in targets)
            health.TakeDamage(10f, target);

        int first = Caela.GetCharges(player);
        float damage = player.caCDmg.Current;
        float multiplier = player.parryMultiplier.Current;
        yield return WaitForNextParry(start, waits);

        GiveCharges(8, targets[0]);
        float mostDamage = player.distDmg.Current;
        float mostMultiplier = player.parryMultiplier.Current;
        yield return new WaitForSeconds(11.7f);
        int kept = Caela.GetCharges(player);
        yield return new WaitForSeconds(0.6f);
        int left = Caela.GetCharges(player);
        string error = null;

        if (first != 2 || !Same(damage, 15f) || !Same(multiplier, 2.875f))
            error = $"un parry a tres ataques da {first} cargas, daño {damage:F1} y x{multiplier:F3}. Deberían ser 2, 15 y x2,875";
        else if (Mathf.Abs(waits[0] - 0.65f) > 0.1f)
            error = $"tarda {waits[0]:F2} s en poder hacer otro y deberían ser 0,65";
        else if (!Same(mostDamage, 24f) || !Same(mostMultiplier, 4f))
            error = $"con 8 cargas tiene {mostDamage:F1} de daño y x{mostMultiplier:F1}, y deberían ser 24 y x4";
        else if (kept != 8 || left != 7)
            error = $"antes de los 12 s tiene {kept} cargas y después {left}, y deberían ser 8 y 7";

        Report(CaseKeyCaelaPassive, error, "2 cargas por parry, 0,5 s de espera, x4 y el doble de daño con 8, y 12 s hasta perder la primera");
    }

    /*
     * Con 8 cargas tiene 21,6 de cada daño, 43,2 en total, y multiplicador x4. El contraataque
     * hace 43,2 · 4 · 4 y la explosión, 43,2 · 1,75.
     */
    private static IEnumerator TestKeyCaelaActive()
    {
        Upgrade(0, 4);
        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(2.5f, 0f), new Vector2(4.5f, 0f));
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        yield return new WaitForSeconds(0.2f);

        GiveCharges(8, targets[1]);
        targets[1].ConsumeParryAffected();
        player.currentHp = 20f;
        player.TryActivate();
        float focus = player.currentFocus;
        yield return new WaitForSeconds(1.5f);
        health.TakeDamage(10f, targets[0]);
        float hp = player.currentHp;
        List<float> explosion = weaponHits.FindAll(hit => hit.target == targets[1]).ConvertAll(hit => hit.damage);
        string error = CheckHits("quien la golpea", targets[0], 691.2f);

        if (!Same(focus, 150f))
            error = $"quedan {focus:F0} de focus y deberían ser 150";
        else if (explosion.Count != 1 || !Same(explosion[0], 75.6f))
            error ??= $"el de al lado recibe [{ToText(explosion)}] y debería recibir 75,6";
        else if (Mathf.Abs(hp - 34f) > 0.5f)
            error ??= $"contraatacar la deja con {hp:F1} de vida y deberían ser 34";

        Report(CaseKeyCaelaActive, error, "150 de focus, 2 s, devuelve 691, explota por 75,6 y cura 14");
    }

    /*
     * Desde que la bala abre la herida hasta el final pasa menos de un segundo: ninguna llega a
     * hacer daño por su cuenta. Los golpes cuerpo a cuerpo se avisan a mano por eso.
     */
    private static IEnumerator TestKeyZhexPassive()
    {
        Upgrade(4, 0);
        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(3f, 0f), new Vector2(3f, 2f), new Vector2(3f, -2f), new Vector2(3f, 5f));
        List<EnemyCombat> hit = targets.GetRange(0, 3);
        yield return new WaitForSeconds(0.2f);

        yield return FireShots(1, new List<float>());
        yield return new WaitForSeconds(0.15f);
        string error = CheckWounds("con un disparo", targets, ZhexShot, 0f, 0f, 0f);

        Zhex.AddWound(player, targets[0], 100f - Wound(targets[0]));
        CombatEvents.OnMeleeHit?.Invoke(player, hit);
        error ??= CheckWounds("tras el contagio", targets, 100f, 30f, 30f, 0f);

        player.currentHp = 40f;
        Zhex.GainHunger(player, 100f);
        CombatEvents.OnMeleeHit?.Invoke(player, hit);
        error ??=
            CheckWoundHits("el de 100", targets[0], 200f) ??
            CheckWoundHits("el de 30", targets[1], 60f) ??
            CheckWounds("tras el Mordisco", targets, 50f, 15f, 15f, 0f);

        if (!Same(Zhex.GetHunger(player), 20f))
            error ??= $"el Mordisco deja {Zhex.GetHunger(player):F0} de Hambre y debería dejar 20";
        else if (!Same(player.currentHp, 49.6f))
            error ??= $"el Mordisco deja la vida en {player.currentHp:F1} y debería ser 49,6: un 12 % de 80";

        // Hay tres a su alcance, y solo pasan 50 a los dos más cercanos. El que tenía 15 la recibe
        // entera, y el que tenía 30 se queda en el límite, 70: un 40 % más que la del muerto
        Zhex.AddWound(player, targets[1], 15f);
        targets[0].GetComponent<EnemyStats>().currentHealth = 1f;
        PlayerAttack.HitDirect(player, targets[0], 10f);
        error ??= CheckWounds("tras morir el primero", targets.GetRange(1, 3), 70f, 65f, 0f);

        // Ahora solo queda uno a su alcance: 65 más 70, sin límite
        targets[3].transform.position += Vector3.right * 20f;
        targets[1].GetComponent<EnemyStats>().currentHealth = 1f;
        PlayerAttack.HitDirect(player, targets[1], 10f);
        error ??= CheckWounds("con uno solo cerca", targets.GetRange(2, 2), 135f, 0f);
        Report(CaseKeyZhexPassive, error, "guarda el 100 %, contagia un 30 %, el Mordisco deja la mitad y 20 de Hambre, y la plaga va a dos, hasta un 40 % más, o entera a uno");
    }

    // El primero sale de la zona enseguida, y el segundo se queda hasta el final
    private static IEnumerator TestKeyZhexActive()
    {
        Upgrade(0, 4);
        player.TryActivate();
        yield return new WaitForSeconds(0.35f);
        bool created = Object.FindFirstObjectByType<ZhexRitualZone>() != null;
        float focus = player.currentFocus;
        ZhexRitualZone.Clear();

        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(2f, 0f), new Vector2(3f, 1f));
        EnemyStats leaves = targets[0].GetComponent<EnemyStats>();
        EnemyStats stays = targets[1].GetComponent<EnemyStats>();
        yield return new WaitForSeconds(0.2f);

        player.currentHp = 40f;
        ((ZhexActive)player.classActive).Cast(player, player.transform.position + (Vector3.right * 2.5f));
        yield return new WaitForSeconds(0.2f);
        string error = CheckWounds("al tocar la zona", targets, 90f, 90f);
        targets[0].transform.position = player.transform.position + (Vector3.right * 8.5f);
        yield return new WaitForSeconds(2f);
        float outside = leaves.SpeedMultiplier;
        weaponHits.Clear();
        yield return new WaitForSeconds(1.5f);

        // 3,7 s desde que apareció: la zona acabó a los 3
        float ended = leaves.SpeedMultiplier;
        float still = stays.SpeedMultiplier;
        error ??= CheckWounds("al terminar el ritual", targets, 0f, 0f);
        float hp = player.currentHp;
        float hunger = Zhex.GetHunger(player);
        yield return new WaitForSeconds(2.7f);

        if (!created || !Same(focus, 200f))
            error = $"a los 0,35 s la zona {(created ? "" : "no ")}ha salido y quedan {focus:F0} de focus, que deberían ser 200";
        else if (!Same(outside, 0.6f) || !Same(ended, 1f))
            error ??= $"el que sale va a x{outside:F2} a los 2 s y a x{ended:F2} a los 3,5, y deberían ser 0,60 y 1";
        else if (!Same(still, 0.6f) || !Same(stays.SpeedMultiplier, 1f))
            error ??= $"el que se queda va a x{still:F2} al acabar y después a x{stays.SpeedMultiplier:F2}, y deberían ser 0,60 y 1";
        else if (!Same(hp, 46.4f))
            error ??= $"el Mordisco final deja la vida en {hp:F1} y debería ser 46,4";
        else if (hunger < 20f)
            error ??= $"queda {hunger:F0} de Hambre: el Mordisco final no debería gastarla";

        Report(CaseKeyZhexActive, error, "200 de focus, 0,25 s, herida de 90, 3 s más lentos al salir y Mordisco final sin gastar Hambre");
    }
}
#endif
