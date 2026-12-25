using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public enum GameControl { Up, Down, Left, Right, Melee, Ranged, Dodge, Parry, Ability, Potion, Interact, Stats }

/*
 * ControlBindings
 *
 * Teclas del jugador. Las de fábrica están en PlayerInput.inputactions; los cambios se
 * guardan en PlayerPrefs y se aplican encima, sin tocar ese archivo.
 *
 * Escape no se puede cambiar: así siempre se puede abrir el menú y arreglar las demás.
 */
public static class ControlBindings
{
    private const string KeyPrefix = "Controls.";
    private const string KeyboardPath = "<Keyboard>/";
    private const string MousePath = "<Mouse>/";

    private static readonly GameControl[] all = (GameControl[])Enum.GetValues(typeof(GameControl));

    // Las que no se pueden usar: Escape abre el menú y las de Windows salen del juego
    private static readonly HashSet<string> forbiddenKeys = new() { "escape", "leftMeta", "rightMeta", "printScreen" };

    // Las que no están aquí usan el nombre que les da el teclado del jugador
    private static readonly Dictionary<string, string> keyNames = new()
    {
        { "space", "Espacio" }, { "tab", "Tab" }, { "shift", "Shift" }, { "ctrl", "Ctrl" }, { "alt", "Alt" },
        { "enter", "Enter" }, { "numpadEnter", "Enter num." }, { "backspace", "Retroceso" }, { "capsLock", "Bloq Mayús" },
        { "upArrow", "Flecha arriba" }, { "downArrow", "Flecha abajo" },
        { "leftArrow", "Flecha izquierda" }, { "rightArrow", "Flecha derecha" },
        { "delete", "Supr" }, { "insert", "Insert" }, { "home", "Inicio" }, { "end", "Fin" },
        { "pageUp", "Re Pág" }, { "pageDown", "Av Pág" },
        { "leftButton", "Clic izquierdo" }, { "rightButton", "Clic derecho" }, { "middleButton", "Clic central" },
        { "backButton", "Ratón 4" }, { "forwardButton", "Ratón 5" }
    };

    // Los controles del jugador de la escena: cambian en cada recarga
    private static PlayerInputActions actions;

    // Sube con cada cambio: quien muestra una tecla sabe así cuándo volver a escribirla
    public static int Version { get; private set; }

    /*
     * Aplica las teclas guardadas a unos controles recién creados.
     */
    public static void Register(PlayerInputActions inputActions)
    {
        actions = inputActions;

        foreach (GameControl control in all)
        {
            string saved = PlayerPrefs.GetString(KeyPrefix + control, "");

            if (saved != "")
                Apply(control, saved);
        }

        Version++;
    }

    /*
     * Cambia una tecla. Si ya la usa otra acción, se intercambian: así ninguna se queda sin
     * tecla ni hay dos con la misma.
     */
    public static void Set(GameControl control, string path)
    {
        string previous = GetPath(control);

        foreach (GameControl other in all)
            if (other != control && GetPath(other) == path)
                Save(other, previous);

        Save(control, path);
        PlayerPrefs.Save();
        Version++;
    }

    public static void Reset()
    {
        foreach (GameControl control in all)
            Clear(control);

        PlayerPrefs.Save();
        Version++;
    }

    // Volver a la de fábrica no deja nada guardado
    private static void Save(GameControl control, string path)
    {
        GetBinding(control, out InputAction action, out int index);

        if (path == action.bindings[index].path)
        {
            Clear(control);
            return;
        }

        PlayerPrefs.SetString(KeyPrefix + control, path);
        Apply(control, path);
    }

    private static void Clear(GameControl control)
    {
        PlayerPrefs.DeleteKey(KeyPrefix + control);
        GetBinding(control, out InputAction action, out int index);
        action.RemoveBindingOverride(index);
    }

    private static void Apply(GameControl control, string path)
    {
        GetBinding(control, out InputAction action, out int index);
        action.ApplyBindingOverride(index, path);
    }

    // Moverse es una sola acción: el índice 0 es el conjunto y cada dirección va detrás
    private static void GetBinding(GameControl control, out InputAction action, out int index)
    {
        PlayerInputActions.GameplayActions map = actions.Gameplay;
        index = control <= GameControl.Right ? (int)control + 1 : 0;

        action = control switch
        {
            GameControl.Melee => map.MeleeAttack,
            GameControl.Ranged => map.RangedAttack,
            GameControl.Dodge => map.Dodge,
            GameControl.Parry => map.Parry,
            GameControl.Ability => map.Ability,
            GameControl.Potion => map.Potion,
            GameControl.Interact => map.Interact,
            GameControl.Stats => map.Stats,
            _ => map.Move
        };
    }

    // La ruta que se está usando, la de fábrica o la cambiada. Por ejemplo, <Keyboard>/q
    public static string GetPath(GameControl control)
    {
        GetBinding(control, out InputAction action, out int index);
        return action.bindings[index].effectivePath;
    }

    // =========================
    // NOMBRES
    // =========================

    public static string GetLabel(GameControl control) => control switch
    {
        GameControl.Up => "Mover arriba",
        GameControl.Down => "Mover abajo",
        GameControl.Left => "Mover a la izquierda",
        GameControl.Right => "Mover a la derecha",
        GameControl.Melee => "Ataque cuerpo a cuerpo",
        GameControl.Ranged => "Ataque a distancia",
        GameControl.Dodge => "Esquivar",
        GameControl.Parry => "Parry",
        GameControl.Ability => "Habilidad",
        GameControl.Potion => "Beber poción",
        GameControl.Interact => "Interactuar",
        _ => "Ver estadísticas"
    };

    public static string GetKeyName(GameControl control)
    {
        string path = GetPath(control);
        string key = path.Substring(path.IndexOf('/') + 1);

        if (keyNames.TryGetValue(key, out string keyName))
            return keyName;

        // El nombre interno es el de un teclado inglés: la Ñ, por ejemplo, es "semicolon"
        InputControl keyControl = path.StartsWith(KeyboardPath) ? Keyboard.current?.TryGetChildControl(key) : null;
        return keyControl != null ? keyControl.displayName.ToUpper() : key.ToUpper();
    }

    // =========================
    // LEER UNA TECLA NUEVA
    // =========================

    /*
     * Ruta de la tecla o el botón que se acaba de pulsar, o null si no hay ninguno que valga.
     */
    public static string ReadPressedPath()
    {
        if (Keyboard.current != null)
            foreach (KeyControl key in Keyboard.current.allKeys)
                if (key != null && key.wasPressedThisFrame && !forbiddenKeys.Contains(key.name))
                    return KeyboardPath + MergeSides(key.name);

        if (Mouse.current == null)
            return null;

        ButtonControl[] buttons =
        {
            Mouse.current.leftButton, Mouse.current.rightButton, Mouse.current.middleButton,
            Mouse.current.backButton, Mouse.current.forwardButton
        };

        foreach (ButtonControl button in buttons)
            if (button.wasPressedThisFrame)
                return MousePath + button.name;

        return null;
    }

    // Shift, Ctrl y Alt valen a los dos lados del teclado, como en los controles de fábrica
    private static string MergeSides(string key) => key switch
    {
        "leftShift" or "rightShift" => "shift",
        "leftCtrl" or "rightCtrl" => "ctrl",
        "leftAlt" or "rightAlt" => "alt",
        _ => key
    };
}
