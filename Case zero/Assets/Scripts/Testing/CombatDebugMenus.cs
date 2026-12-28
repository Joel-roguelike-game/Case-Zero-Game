#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

/*
 * CombatDebugMenus (TEMPORAL)
 *
 * Pruebas de los ataques del eco de Blade y del cambio de teclas, solo en el editor.
 */
public static partial class CombatDebug
{
    private const string CaseEchoAttacks = "ataques y explosión del eco de Blade";
    private const string CaseBindings = "cambiar teclas";

    private static MenuTest CreateEchoAttackTest() => new MenuTest { name = CaseEchoAttacks,
        prepare = () => PrepareWeapon("Class_Blade", null, TestEchoAttacks),
        help = "Automática (3 s): el eco golpea en círculo, dispara 11 veces por cada 8 y su explosión quita la estabilidad que quitan las dos armas en 1 s." };

    private static MenuTest CreateBindingTest() => new MenuTest { name = CaseBindings, prepare = PrepareBindings,
        help = "Automática: intercambia dos teclas y las deja como estaban. Pruébalo también en Configuración, Controles." };

    /*
     * El eco, a 8 unidades del jugador y con enemigos a los dos lados y encima. El jugador
     * ataca hacia la izquierda, donde no hay nadie: todo lo que reciben viene del eco.
     */
    private static IEnumerator TestEchoAttacks()
    {
        const float distance = 8f;
        string error = null;
        player.transform.position = Vector3.left * distance;
        yield return new WaitForFixedUpdate();

        Vector2 center = Vector2.right * distance;
        List<EnemyCombat> targets = SpawnMeleeTargets(center + (Vector2.left * 2f), center + (Vector2.right * 2f), center + (Vector2.up * 2f));
        CombatEvents.OnDash?.Invoke(player);
        BladeEcho echo = Object.FindFirstObjectByType<BladeEcho>();
        echo.transform.position = player.transform.position + (Vector3)center;
        yield return new WaitForSeconds(0.2f);

        // Golpe en círculo
        Handler.TryMelee(Vector2.left);
        yield return new WaitForSeconds(0.4f);
        float expected = MeleeDamage(player.weaponMelee.damagePercent) * 1.25f;

        foreach (EnemyCombat target in targets)
        {
            List<float> hits = DirectHits(target);

            if (hits.Count != 1 || !Same(hits[0], expected))
                error ??= $"un enemigo recibe [{string.Join(", ", hits)}] del golpe y debería recibir {expected:F1} una vez";
        }

        // Cadencia: se cuentan sus balas en cada frame, porque desaparecen al acertar
        List<float> times = new();
        HashSet<int> echoShots = new();
        runner.StartCoroutine(FireShots(8, times));
        float limit = Time.time + 2f;

        while (Time.time < limit)
        {
            foreach (Projectile projectile in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None))
                if (projectile.isEchoProjectile)
                    echoShots.Add(projectile.GetInstanceID());

            yield return null;
        }

        if (times.Count != 8 || echoShots.Count != 11)
            error ??= $"el eco dispara {echoShots.Count} veces por {times.Count} del jugador y deberían ser 11 por 8";

        // Explosión
        EnemyStats stats = targets[0].GetComponent<EnemyStats>();
        float before = stats.currentStability;
        SOWeapon melee = player.weaponMelee;
        SOWeapon ranged = player.weaponRanged;
        float stability = (melee.stabilityBreak * melee.attackSpeed) + (ranged.stabilityBreak * ranged.pellets * ranged.attackSpeed);

        // Con el doble de velocidad de ataque debe quitar lo mismo
        object source = new object();
        player.atkSpeedCaC.SetFlat(source, player.atkSpeedCaC.Base);
        player.atkSpeedDist.SetFlat(source, player.atkSpeedDist.Base);
        echo.Explode();
        player.atkSpeedCaC.RemoveModifiers(source);
        player.atkSpeedDist.RemoveModifiers(source);
        float lost = before - stats.currentStability;

        if (!Same(lost, stability))
            error ??= $"la explosión quita {lost:F1} de estabilidad y debería quitar {stability:F1}";

        Report(CaseEchoAttacks, error, $"golpea a los 3, 11 disparos por cada 8 y {stability:0.#} de estabilidad");
    }

    /*
     * Set intercambia: repetirlo con la tecla anterior deja las dos como estaban.
     */
    private static void PrepareBindings()
    {
        PrepareRoom();
        PlayerInputActions.GameplayActions map = player.GetComponent<PlayerInputController>().inputActions.Gameplay;
        string potion = ControlBindings.GetPath(GameControl.Potion);
        string ability = ControlBindings.GetPath(GameControl.Ability);
        string error = null;

        ControlBindings.Set(GameControl.Potion, ability);

        if (map.Potion.bindings[0].effectivePath != ability || map.Ability.bindings[0].effectivePath != potion)
            error = $"la poción queda en {map.Potion.bindings[0].effectivePath} y la habilidad, en {map.Ability.bindings[0].effectivePath}";

        ControlBindings.Set(GameControl.Potion, potion);

        if (ControlBindings.GetPath(GameControl.Potion) != potion || ControlBindings.GetPath(GameControl.Ability) != ability)
            error ??= "no se pueden dejar como estaban";

        for (GameControl control = GameControl.Up; control <= GameControl.Stats; control++)
            if (string.IsNullOrWhiteSpace(ControlBindings.GetKeyName(control)))
                error ??= $"{control} no tiene nombre de tecla";

        Report(CaseBindings, error, "se intercambian y vuelven a su sitio");
    }
}
#endif
