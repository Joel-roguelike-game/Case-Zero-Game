#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * CombatDebugWeapons (TEMPORAL)
 *
 * Pruebas de las 5 armas melee base y de las 10 evoluciones, solo en el editor.
 * - F3 y F4: pasan a la siguiente arma melee o a distancia, para probarlas a mano.
 *
 * Los números esperados están escritos aquí, y no se leen de los assets: si alguien
 * cambia un asset sin querer, la prueba falla.
 */
public static partial class CombatDebug
{
    private const string CaseShapes = "forma, alcance y daño de las 5 armas melee";
    private const string CaseStamina = "energía de cada arma: 15 / cadencia";
    private const string CaseAttackSlow = "atacar frena al andar un 20 %";
    private const string CaseKatana = "Katana: dash que daña y no recibe daño";
    private const string CaseClaymore = "Claymore: estocada cargada al máximo";
    private const string CaseClaymoreCancel = "Claymore: esquiva y parry cancelan";
    private const string CaseScythe = "Guadaña: sangrado y giro de 360º";
    private const string CaseHalberd = "Alabarda: más daño con la punta";
    private const string CaseChakram = "Chakrams: un golpe y 3 rebotes";
    private const string CaseAutoRifle = "Fusil automático: mejora al disparar";
    private const string CaseAutoShotgun = "Escopeta automática: quema con 6";
    private const string CaseSniper = "Francotirador: atraviesa enemigos";
    private const string CaseShredder = "Destrozadora: hasta 3 virotes";
    private const string CaseMagnum = "Magnum: 6 balas y disparo dorado";

    // Un método y no una lista: C# no garantiza qué archivo de una clase partial crea antes
    // sus variables estáticas, y menuTests la necesita ya creada
    private static List<MenuTest> CreateWeaponTests() => new()
    {
        new MenuTest { name = CaseShapes, prepare = () => PrepareWeapon("Class_Levee", null, TestShapes),
            help = "Automática: un golpe con cada arma. Mira la forma: conos y estocadas." },
        new MenuTest { name = CaseAttackSlow, prepare = () => PrepareWeapon("Class_Levee", null, TestAttackSlow),
            help = "Automática (3 s): al golpear y al disparar andas un 20 % más lento durante 0,5 s. El dash no cambia." },
        new MenuTest { name = CaseStamina, prepare = () => PrepareWeapon("Class_Levee", null, TestStamina),
            help = "Automática (12 s): un golpe con cada arma melee y mira cuánta energía gasta." },
        new MenuTest { name = CaseKatana, prepare = () => PrepareWeapon("Class_Blade", "Katana", TestKatana),
            help = "Automática: dash, golpe normal y otro dash tras 2 segundos." },
        new MenuTest { name = CaseClaymore, prepare = () => PrepareWeapon("Class_Levee", "Claymore", TestClaymore, true),
            help = "Mantén el clic derecho 3 segundos, hasta que la línea sea dorada, apunta al enemigo y suelta." },
        new MenuTest { name = CaseClaymoreCancel, prepare = () => PrepareWeapon("Class_Levee", "Claymore", TestClaymoreCancel),
            help = "Automática (6 s): dos cargas canceladas, sin golpe, y una normal que sí golpea." },
        new MenuTest { name = CaseScythe, prepare = () => PrepareWeapon("Class_Caela", "Scythe", TestScythe),
            help = "Automática (8 s): atraviesa a un enemigo dos veces, gira 360 grados y da un golpe normal." },
        new MenuTest { name = CaseHalberd, prepare = () => PrepareWeapon("Class_Caela", "Halberd", TestHalberd),
            help = "Automática: un golpe a 4 enemigos. El borde dorado hace más daño." },
        new MenuTest { name = CaseChakram, prepare = () => PrepareWeapon("Class_Blade", "Chakram", TestChakram),
            help = "Automática: golpea a uno y el chakram rebota en otros 3." },
        new MenuTest { name = CaseAutoRifle, prepare = () => PrepareWeapon("Class_Levee", "AutoRifle", TestAutoRifle),
            help = "Automática (5 s): dispara seguido y mira cómo suben el daño y la cadencia." },
        new MenuTest { name = CaseAutoShotgun, prepare = () => PrepareWeapon("Class_Blade", "AutoShotgun", TestAutoShotgun),
            help = "Automática (5 s): quema al enemigo cercano y no al lejano. Los números son naranjas." },
        new MenuTest { name = CaseSniper, prepare = () => PrepareWeapon("Class_Caela", "Sniper", TestSniper),
            help = "Automática: una bala atraviesa a 3 enemigos." },
        new MenuTest { name = CaseShredder, prepare = () => PrepareWeapon("Class_Xeno", "Shredder", TestShredder),
            help = "Automática (10 s): 4 disparos, 3 virotes clavados, y espera a que se suelten." },
        new MenuTest { name = CaseMagnum, prepare = () => PrepareWeapon("Class_Levee", "Magnum", TestMagnum),
            help = "Automática (9 s): la sexta bala es dorada y después recarga 3 segundos." }
    };

    private const string WeaponFolder = "Assets/Scripts/Weapons/Weapons/";

    // Daño del jugador durante la prueba, en orden
    private static readonly List<DamageContext> weaponHits = new();
    private static readonly object noCritSource = new();

    // =========================
    // PREPARACIÓN
    // =========================

    /*
     * Sin críticos, para poder comparar el daño. Con manual, el jugador conserva los
     * controles. weaponFile sin valor deja las armas de la clase.
     */
    private static void PrepareWeapon(string className, string weaponFile, Func<IEnumerator> test, bool manual = false)
    {
        PrepareRoom();
        UseClass(className);

        if (weaponFile != null && !Equip("Evolutions/Weapons_" + weaponFile))
            return;

        player.critChance.SetFixed(noCritSource, 0f);
        CombatEvents.OnDamageDealt += RecordHit;
        runner.StartCoroutine(RunWeaponTest(test(), manual));
    }

    private static IEnumerator RunWeaponTest(IEnumerator test, bool manual)
    {
        // El menú devuelve los controles al cerrarse: se quitan un momento después
        yield return new WaitForSeconds(0.3f);
        SetPlayerControls(manual);
        yield return test;
        SetPlayerControls(true);
        player.critChance.RemoveModifiers(noCritSource);
        StopRecording();
    }

    // También al recargar la escena o empezar otra prueba, que cortan esta a medias
    private static void StopRecording()
    {
        CombatEvents.OnDamageDealt -= RecordHit;
        weaponHits.Clear();
    }

    private static void RecordHit(PlayerStats source, DamageContext ctx)
    {
        weaponHits.Add(ctx);
    }

    private static bool Equip(string file)
    {
        SOWeapon weapon = UnityEditor.AssetDatabase.LoadAssetAtPath<SOWeapon>($"{WeaponFolder}{file}.asset");

        if (weapon == null)
        {
            Fail($"No se encuentra el arma {file}");
            return false;
        }

        player.EquipWeapon(weapon);

        if (weapon.category == WeaponCategory.Ranged)
            player.currentAmmo = weapon.maxAmmo;

        return true;
    }

    /*
     * Recorre todas las armas de la categoría, primero las base.
     */
    private static void NextWeapon(WeaponCategory category)
    {
        List<SOWeapon> weapons = new();

        foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:SOWeapon"))
        {
            SOWeapon weapon = UnityEditor.AssetDatabase.LoadAssetAtPath<SOWeapon>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));

            if (weapon.category == category)
                weapons.Add(weapon);
        }

        weapons.Sort((a, b) => a.isEvolution != b.isEvolution
            ? a.isEvolution.CompareTo(b.isEvolution)
            : string.CompareOrdinal(a.DisplayName, b.DisplayName));

        SOWeapon current = category == WeaponCategory.Melee ? player.weaponMelee : player.weaponRanged;
        SOWeapon next = weapons[(weapons.IndexOf(current) + 1) % weapons.Count];
        player.EquipWeapon(next);

        if (category == WeaponCategory.Ranged)
            player.currentAmmo = next.maxAmmo;

        Info($"Arma: {next.DisplayName}");

        if (currentTest == null)
            testText.text = $"{player.weaponMelee.DisplayName} y {player.weaponRanged.DisplayName}\n<size=75%>F3: arma melee   F4: arma a distancia</size>";
    }

    // =========================
    // AYUDAS
    // =========================

    private static WeaponHandler Handler => player.GetComponent<WeaponHandler>();

    private static float MeleeDamage(float percent)
    {
        return player.weaponMelee.flatDamage + (player.caCDmg.Current * percent / 100f);
    }

    private static float RangedDamage(float percent)
    {
        return player.weaponRanged.flatDamage + (player.distDmg.Current * percent / 100f);
    }

    private static bool Same(float a, float b)
    {
        return Mathf.Abs(a - b) < 0.05f;
    }

    // Golpes directos: sin quemaduras, sangrados ni el estallido de Levee
    private static List<float> DirectHits(EnemyCombat enemy)
    {
        return weaponHits.FindAll(hit => hit.target == enemy && hit.triggersOnHit).ConvertAll(hit => hit.damage);
    }

    private static List<DamageContext> DotHits(EnemyCombat enemy)
    {
        return weaponHits.FindAll(hit => hit.target == enemy && hit.textColor.HasValue);
    }

    // Devuelve el fallo, o null si el enemigo ha recibido justo esos golpes
    private static string CheckHits(string enemyName, EnemyCombat enemy, params float[] expected)
    {
        List<float> hits = DirectHits(enemy);
        bool same = hits.Count == expected.Length;

        for (int i = 0; same && i < expected.Length; i++)
            same = Same(hits[i], expected[i]);

        return same ? null : $"{enemyName} recibe [{ToText(hits)}] y debería recibir [{ToText(expected)}]";
    }

    private static string CheckDot(string enemyName, EnemyCombat enemy, int ticks, float damage, DotType type)
    {
        List<DamageContext> hits = DotHits(enemy);

        if (hits.Count != ticks)
            return $"{enemyName} recibe {hits.Count} veces el daño con el tiempo y deberían ser {ticks}";

        foreach (DamageContext hit in hits)
            if (!Same(hit.damage, damage) || hit.textColor.Value != StatusDot.GetColor(type))
                return $"{enemyName}: daño con el tiempo de {hit.damage:F1} y debería ser {damage:F1}, o el color no es el suyo";

        return null;
    }

    private static string ToText(IEnumerable<float> values)
    {
        List<string> texts = new();

        foreach (float value in values)
            texts.Add(value.ToString("F1"));

        return string.Join(" / ", texts);
    }

    private static void Report(string scenario, string error, string detail)
    {
        if (error != null)
            Fail($"{scenario}: {error}");
        else
            PassCase(scenario, detail);
    }

    // Dispara a la derecha en cuanto el arma lo permite, y apunta cuándo sale cada bala
    private static IEnumerator FireShots(int count, List<float> times)
    {
        float limit = Time.time + 12f;

        for (int fired = 0; fired < count && Time.time < limit;)
        {
            if (Handler.TryShoot(Vector2.right))
            {
                fired++;
                times.Add(Time.time);
            }

            yield return null;
        }

        // Para que llegue la última bala
        yield return new WaitForSeconds(0.2f);
    }

    // =========================
    // ARMAS BASE
    // =========================

    /*
     * Cinco enemigos por golpe: uno justo dentro del alcance y otro justo fuera, uno en
     * diagonal, uno arriba y uno detrás. Cada forma alcanza a un grupo distinto.
     */
    private static IEnumerator TestShapes()
    {
        (string file, float reach, float percent, bool diagonal, bool above)[] expected =
        {
            ("Sword", 3.3f, 75f, true, false),
            ("Dagger", 2.805f, 72f, false, false),
            ("Maze", 3.63f, 189f, true, true),
            ("Sickle", 2.97f, 115.5f, true, false),
            ("Spear", 3.96f, 108.375f, false, false)
        };

        List<EnemyCombat> targets = SpawnMeleeTargets(Vector2.right * 5f, Vector2.right * 7f,
            new Vector2(1.5f, 1.5f), new Vector2(0f, 2.2f), new Vector2(-2f, 0f));
        string error = null;

        foreach (var weapon in expected)
        {
            if (!Equip("Weapons_" + weapon.file))
                yield break;

            // Hasta su borde, y no hasta su centro: miden 1
            Vector3 center = player.transform.position;
            targets[0].transform.position = center + (Vector3.right * (weapon.reach + 0.3f));
            targets[1].transform.position = center + (Vector3.right * (weapon.reach + 0.8f));
            yield return new WaitForSeconds(0.3f);

            weaponHits.Clear();
            Handler.Strike(Vector2.right, Handler.CreateMeleeHit());
            yield return new WaitForSeconds(0.4f);

            float damage = MeleeDamage(weapon.percent);
            float[] hit = { damage };
            float[] none = { };
            string weaponError =
                CheckHits("el del límite", targets[0], hit) ??
                CheckHits("el de fuera del alcance", targets[1], none) ??
                CheckHits("el de la diagonal", targets[2], weapon.diagonal ? hit : none) ??
                CheckHits("el de arriba", targets[3], weapon.above ? hit : none) ??
                CheckHits("el de detrás", targets[4], none);

            if (weaponError != null)
                error = $"{player.weaponMelee.DisplayName}, {weaponError}";
        }

        Report(CaseShapes, error, "las 5 golpean solo dentro de su forma, con su daño");
    }

    /*
     * La Claymore va la última: con ella se comprueba también que sin energía no se ataca.
     */
    private static IEnumerator TestStamina()
    {
        (string file, float cost)[] expected =
        {
            ("Weapons_Sword", 7.5f), ("Weapons_Dagger", 6f), ("Weapons_Maze", 20f),
            ("Weapons_Sickle", 10f), ("Weapons_Spear", 12f),
            ("Evolutions/Weapons_Katana", 5f), ("Evolutions/Weapons_Scythe", 15f),
            ("Evolutions/Weapons_Halberd", 12f), ("Evolutions/Weapons_Chakram", 7.5f),
            ("Evolutions/Weapons_Claymore", 30f)
        };
        string error = null;

        foreach (var weapon in expected)
        {
            if (!Equip(weapon.file))
                yield break;

            yield return null;
            float limit = Time.time + 4f;

            while (!MeleeWithFullStamina(Vector2.right) && Time.time < limit)
                yield return null;

            float spent = player.maxStamina.Current - player.currentStamina;

            if (!Same(spent, weapon.cost))
                error = $"{player.weaponMelee.DisplayName} gasta {spent:F1} y debería gastar {weapon.cost:F1}";
        }

        yield return new WaitForSeconds(2.2f);
        player.currentStamina = 29.9f;
        bool attacksWithout = Handler.TryMelee(Vector2.right);
        player.currentStamina = 30f;
        bool attacksWith = Handler.TryMelee(Vector2.right);

        if (attacksWithout || !attacksWith)
            error = $"la Claymore ataca con 29,9 de energía: {attacksWithout}; con 30: {attacksWith}. Debería ser False y True";

        Report(CaseStamina, error, "las 10 gastan lo suyo, y sin energía no se ataca");
    }

    /*
     * Mira la velocidad al andar sin moverse: es la que usa PlayerMovement. La estadística, que
     * también usa el dash, no cambia.
     */
    private static IEnumerator TestAttackSlow()
    {
        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        yield return new WaitForSeconds(1f);
        float speed = player.moveSpeed.Current;
        string error = !Same(movement.WalkSpeed, speed) ? "va lento sin haber atacado" : null;

        foreach (bool melee in new[] { true, false })
        {
            string attack = melee ? "golpear" : "disparar";
            player.currentAmmo = player.weaponRanged.maxAmmo;

            if (!(melee ? MeleeWithFullStamina(Vector2.right) : Handler.TryShoot(Vector2.right)))
                error ??= $"no puede {attack}";

            if (!Same(movement.WalkSpeed, speed * 0.8f))
                error ??= $"al {attack} anda a {movement.WalkSpeed:F2} y debería ser a {speed * 0.8f:F2}";
            else if (!Same(player.moveSpeed.Current, speed))
                error ??= $"{attack} cambia la estadística, y con ella el dash";

            yield return new WaitForSeconds(0.4f);

            if (!Same(movement.WalkSpeed, speed * 0.8f))
                error ??= $"tras {attack}, la lentitud dura menos de 0,5 s";

            yield return new WaitForSeconds(0.6f);

            if (!Same(movement.WalkSpeed, speed))
                error ??= $"tras {attack}, la lentitud no se quita";
        }

        Report(CaseAttackSlow, error, $"de {speed:F1} a {speed * 0.8f:F1} durante 0,5 s, y el dash igual");
    }

    // Devuelve false mientras el arma no puede atacar todavía
    private static bool MeleeWithFullStamina(Vector2 direction)
    {
        player.currentStamina = player.maxStamina.Current;
        return Handler.TryMelee(direction);
    }

    // =========================
    // EVOLUCIONES MELEE
    // =========================

    private static IEnumerator TestKatana()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(1.2f, 0f), new Vector2(1.9f, 0f), new Vector2(5f, 0f));
        yield return new WaitForSeconds(0.2f);

        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        float start = player.transform.position.x;
        float hp = player.currentHp;
        Handler.TryMelee(Vector2.right);
        yield return null;
        bool attacksInDash = Handler.TryMelee(Vector2.right) || Handler.TryShoot(Vector2.right);

        // Golpe directo, además del contacto con los dos enemigos que atraviesa
        player.GetComponent<PlayerHealth>().TakeDamage(1f);

        while (movement.IsLunging)
            yield return null;

        float moved = player.transform.position.x - start;
        bool damaged = player.currentHp < hp;

        // Sigue protegido 0,2 s más, y después ya no
        yield return new WaitForSeconds(0.15f);
        player.GetComponent<PlayerHealth>().TakeDamage(1f);
        bool damagedAfter = player.currentHp < hp;
        yield return new WaitForSeconds(0.25f);
        hp = player.currentHp;
        player.GetComponent<PlayerHealth>().TakeDamage(1f);
        bool vulnerable = player.currentHp < hp;

        Handler.TryMelee(Vector2.right);
        yield return new WaitForSeconds(2.2f);
        Handler.TryMelee(Vector2.right);
        yield return new WaitForSeconds(0.5f);

        float dash = MeleeDamage(300f);
        string error =
            CheckHits("el primero", targets[0], dash) ??
            CheckHits("el segundo", targets[1], dash) ??
            CheckHits("el tercero", targets[2], MeleeDamage(100f), dash);

        if (attacksInDash)
            error = "se puede atacar durante el dash";
        else if (damaged)
            error = "el jugador recibe daño durante el dash";
        else if (damagedAfter)
            error = "el jugador recibe daño justo después del dash";
        else if (!vulnerable)
            error = "la invulnerabilidad del dash dura demasiado";
        else if (Mathf.Abs(moved - 3f) > 0.3f)
            error = $"el dash avanza {moved:F2} y debería avanzar 3";

        Report(CaseKatana, error, $"avanza {moved:F1}, hace {dash:F1} y se recupera tras 2 s");
    }

    /*
     * A mano: la pasiva depende de mantener y soltar el botón. Avisa de cada carga
     * incompleta y termina con una completa.
     */
    private static IEnumerator TestClaymore()
    {
        EnemyCombat target = SpawnMeleeTargets(new Vector2(5.5f, 0f))[0];
        float slowest = 1f;
        int seen = 0;

        while (true)
        {
            slowest = Mathf.Min(slowest, player.moveSpeed.Current / player.moveSpeed.Base);
            List<float> hits = DirectHits(target);

            if (hits.Count > seen)
            {
                seen = hits.Count;
                float percent = (hits[seen - 1] - player.weaponMelee.flatDamage) / player.caCDmg.Current * 100f;

                if (percent < 849f)
                    Info($"Claymore: daño del {percent:F0} %. Falta carga para llegar al 850 %");
                else
                {
                    string error = null;

                    if (percent > 851f)
                        error = $"daño del {percent:F0} %, por encima del máximo";
                    else if (!Same(slowest, 0.6f))
                        error = $"al cargar la velocidad queda al {slowest * 100f:F0} % y debería ser al 60 %";
                    else if (!Same(player.moveSpeed.Current, player.moveSpeed.Base))
                        error = "la velocidad no se recupera al soltar";

                    Report(CaseClaymore, error, $"daño del {percent:F0} % y velocidad al {slowest * 100f:F0} % mientras carga");
                    yield break;
                }
            }

            yield return null;
        }
    }

    /*
     * Lanza los eventos de la esquiva y del parry, que es lo que escucha la pasiva. Que no
     * empiece otra carga con el botón pulsado solo se puede ver a mano.
     */
    private static IEnumerator TestClaymoreCancel()
    {
        EnemyCombat target = SpawnMeleeTargets(new Vector2(2f, 0f))[0];
        yield return new WaitForSeconds(0.2f);

        string error = null;

        foreach (bool dash in new[] { true, false })
        {
            string action = dash ? "la esquiva" : "el parry";
            float limit = Time.time + 4f;

            while (!MeleeWithFullStamina(Vector2.right) && Time.time < limit)
                yield return null;

            bool slowed = Same(player.moveSpeed.Current / player.moveSpeed.Base, 0.6f);

            if (dash)
                CombatEvents.OnDash?.Invoke(player);
            else
                CombatEvents.OnParry?.Invoke(player);

            if (!slowed)
                error = $"no empieza a cargar antes de {action}";
            else if (!Same(player.moveSpeed.Current, player.moveSpeed.Base))
                error = $"{action} no quita la lentitud de la carga";

            yield return new WaitForSeconds(0.4f);

            if (DirectHits(target).Count > 0)
                error = $"{action} no cancela el golpe";
        }

        // Sin cancelar: con los controles quitados, suelta el golpe al momento
        float lastLimit = Time.time + 4f;

        while (!MeleeWithFullStamina(Vector2.right) && Time.time < lastLimit)
            yield return null;

        yield return new WaitForSeconds(0.5f);
        error ??= CheckHits("tras cancelar dos veces, el enemigo", target, MeleeDamage(400f));
        Report(CaseClaymoreCancel, error, "las dos cancelan sin golpear, y después se puede volver a atacar");
    }

    /*
     * La segunda pasada, a 1,5 s, renueva el sangrado: 1 daño antes y 3 después. Al final,
     * de espaldas a los dos enemigos: el giro les da y el golpe siguiente no.
     */
    private static IEnumerator TestScythe()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(2.5f, 0f), new Vector2(2.5f, 3f));
        yield return new WaitForSeconds(0.2f);

        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        health.StartSkillInvulnerability(0.5f);
        movement.Lunge(Vector2.right, 5f, 0.2f);
        yield return new WaitForSeconds(1.5f);
        health.StartSkillInvulnerability(0.5f);
        movement.Lunge(Vector2.left, 5f, 0.2f);
        yield return new WaitForSeconds(4.3f);

        MeleeWithFullStamina(Vector2.left);
        yield return new WaitForSeconds(1.2f);
        MeleeWithFullStamina(Vector2.left);
        yield return new WaitForSeconds(0.5f);

        float damage = player.caCDmg.Current * 0.5f;
        float spin = MeleeDamage(297f);
        string error =
            CheckDot("el atravesado", targets[0], 4, damage, DotType.Bleed) ??
            CheckDot("el de al lado", targets[1], 0, 0f, DotType.Bleed) ??
            CheckHits("el atravesado", targets[0], spin) ??
            CheckHits("el de al lado", targets[1], spin);

        Report(CaseScythe, error, $"{damage:F1} por segundo, repetirlo lo renueva, y un solo giro de {spin:F1}");
    }

    private static IEnumerator TestHalberd()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(1.5f, 0f), new Vector2(3.4f, 0f), new Vector2(4.8f, 0f), new Vector2(5.8f, 0f));
        yield return new WaitForSeconds(0.2f);
        Handler.TryMelee(Vector2.right);
        yield return new WaitForSeconds(0.5f);

        string error =
            CheckHits("el cercano", targets[0], MeleeDamage(225f)) ??
            CheckHits("el que toca las dos zonas", targets[1], MeleeDamage(325f)) ??
            CheckHits("el de la punta", targets[2], MeleeDamage(325f)) ??
            CheckHits("el de fuera", targets[3]);

        Report(CaseHalberd, error, $"cerca {MeleeDamage(225f):F1} y con la punta {MeleeDamage(325f):F1}");
    }

    /*
     * Los dos primeros están dentro del golpe, pero solo recibe el más cercano. El orden
     * de los rebotes es del más próximo al siguiente más próximo, y sobra uno.
     */
    private static IEnumerator TestChakram()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(2f, 0f), new Vector2(2.6f, 0f), new Vector2(4.5f, 2f), new Vector2(6f, 3f), new Vector2(6f, -1f));
        yield return new WaitForSeconds(0.2f);
        Handler.TryMelee(Vector2.right);
        yield return new WaitForSeconds(1.5f);

        float hit = MeleeDamage(175f);
        string error =
            CheckHits("el golpeado", targets[0], hit) ??
            CheckHits("el primer rebote", targets[1], hit / 2f) ??
            CheckHits("el segundo rebote", targets[2], hit / 2f) ??
            CheckHits("el tercer rebote", targets[3], hit / 2f) ??
            CheckHits("el que sobra", targets[4]);

        Report(CaseChakram, error, $"golpe de {hit:F1} y 3 rebotes de {hit / 2f:F1}");
    }

    // =========================
    // EVOLUCIONES A DISTANCIA
    // =========================

    private static IEnumerator TestAutoRifle()
    {
        EnemyCombat target = SpawnMeleeTargets(new Vector2(5f, 0f))[0];
        yield return new WaitForSeconds(0.2f);

        int shots = 0;
        float end = Time.time + 3.5f;

        while (Time.time < end)
        {
            if (Handler.TryShoot(Vector2.right))
                shots++;

            yield return null;
        }

        yield return new WaitForSeconds(0.8f);
        yield return FireShots(1, new List<float>());

        // Los niveles, en orden y sin repetir
        List<float> levels = new();

        foreach (float damage in DirectHits(target))
        {
            float percent = Mathf.Round((damage - player.weaponRanged.flatDamage) / player.distDmg.Current * 100f);

            if (levels.Count == 0 || levels[^1] != percent)
                levels.Add(percent);
        }

        string text = ToText(levels);
        string error = null;

        // 4,5 + 4,8 + 5,1 + 2,75 disparos en 3,5 s. Cada disparo espera al siguiente frame
        if (text != ToText(new[] { 45f, 50f, 55f, 60f, 45f }))
            error = $"el daño pasa por [{text}] y debería ir de 45 a 60 y volver a 45";
        else if (shots < 15 || shots > 19)
            error = $"{shots} disparos en 3,5 s, y deberían ser unos 17";

        Report(CaseAutoRifle, error, $"daño {text} %, {shots} disparos en 3,5 s");
    }

    private static IEnumerator TestAutoShotgun()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(2.1f, 0f), new Vector2(0f, 8f));
        targets[0].transform.localScale = new Vector3(2.5f, 2.5f, 1f);
        yield return new WaitForSeconds(0.2f);

        Handler.TryShoot(Vector2.right);
        yield return new WaitForSeconds(0.7f);
        Handler.TryShoot(Vector2.up);
        yield return new WaitForSeconds(3.8f);

        int near = DirectHits(targets[0]).Count;
        int far = DirectHits(targets[1]).Count;
        float pellet = RangedDamage(10f);
        float burn = player.distDmg.Current * 0.5f;
        string error =
            CheckDot("el cercano", targets[0], 3, burn, DotType.Burn) ??
            CheckDot("el lejano", targets[1], far >= 6 ? 3 : 0, burn, DotType.Burn);

        if (near != 12)
            error = $"al cercano le dan {near} proyectiles y deberían ser los 12";
        else if (!DirectHits(targets[0]).TrueForAll(damage => Same(damage, pellet)))
            error = $"los proyectiles no hacen {pellet:F1}: [{ToText(DirectHits(targets[0]))}]";

        Report(CaseAutoShotgun, error, $"12 proyectiles de {pellet:F1} y quemadura de {burn:F1}. Al lejano le dan {far}");
    }

    private static IEnumerator TestSniper()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(3f, 0f), new Vector2(5f, 0f), new Vector2(7f, 0f));
        yield return new WaitForSeconds(0.2f);
        yield return FireShots(1, new List<float>());

        string error =
            CheckHits("el primero", targets[0], RangedDamage(275f)) ??
            CheckHits("el segundo", targets[1], RangedDamage(400f)) ??
            CheckHits("el tercero", targets[2], RangedDamage(400f));

        Report(CaseSniper, error, $"{RangedDamage(275f):F1} al primero y {RangedDamage(400f):F1} a los demás");
    }

    /*
     * Cada disparo se beneficia de los virotes ya clavados, no del suyo.
     */
    private static IEnumerator TestShredder()
    {
        EnemyCombat target = SpawnMeleeTargets(new Vector2(3f, 0f))[0];
        EnemyStats stats = target.GetComponent<EnemyStats>();
        yield return new WaitForSeconds(0.2f);

        List<float> times = new();
        yield return FireShots(1, times);
        float oneBolt = stats.SpeedMultiplier;
        yield return FireShots(3, times);
        float fullBolts = stats.SpeedMultiplier;
        yield return new WaitForSeconds(6.2f);
        float noBolts = stats.SpeedMultiplier;
        yield return FireShots(1, times);

        float damage = RangedDamage(180f);
        string error = CheckHits("el enemigo", target, damage, damage * 1.05f, damage * 1.1f, damage * 1.15f, damage);

        if (!Same(oneBolt, 0.9f) || !Same(fullBolts, 0.7f) || !Same(noBolts, 1f))
            error = $"velocidad {oneBolt:F2}, {fullBolts:F2} y {noBolts:F2}, y debería ser 0,90, 0,70 y 1,00";

        Report(CaseShredder, error, $"daño {ToText(DirectHits(target))} y velocidad hasta el {fullBolts * 100f:F0} %");
    }

    private static IEnumerator TestMagnum()
    {
        EnemyCombat target = SpawnMeleeTargets(new Vector2(3f, 0f))[0];
        yield return new WaitForSeconds(0.2f);

        List<float> times = new();
        yield return FireShots(7, times);

        // Un tercio de 300 es 100: el siguiente es dorado seguro
        player.critChance.SetFixed(noCritSource, 300f);
        yield return FireShots(1, times);

        float normal = RangedDamage(150f);
        float golden = RangedDamage(200f) * (player.critDamage.Current + 30f) / 100f;
        string error = CheckHits("el enemigo", target, normal, normal, normal, normal, normal, golden, normal, golden);

        if (times.Count == 8 && times[6] - times[5] < 2.99f)
            error = $"tras la sexta bala solo espera {times[6] - times[5]:F1} s";

        Report(CaseMagnum, error, $"normal {normal:F1}, dorado {golden:F1}");
    }
}
#endif
