using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

public enum Language { Spanish, English }

/*
 * Texts
 *
 * Todos los textos que lee el jugador. No están en el código ni en los assets, sino en archivos
 * de texto: Resources/Texts/es para el español y Resources/Texts/en para el inglés. Da igual en
 * qué archivo de la carpeta esté cada uno: se leen todos juntos.
 *
 * Cada texto tiene una clave, y se pide con Get. {0}, {1}... son los huecos donde el juego pone
 * sus números, en el orden de args. Si falta en el idioma elegido, sale en español: así se puede
 * traducir poco a poco.
 *
 * Formato de los archivos:
 * - clave = texto
 * - Una línea que empieza por | sigue el texto anterior en otro renglón.
 * - Una línea que empieza por # es una nota.
 * - *Entre asteriscos* va una palabra clave, que sale destacada.
 */
public static class Texts
{
    private const string Folder = "Texts/";

    // Solo color: la negrita ocuparía más sitio
    private const string KeywordStart = "<color=#FFD27F>";
    private const string KeywordEnd = "</color>";
    private static readonly Regex keyword = new(@"\*([^*]+)\*");

    // En el orden de Language. Cada idioma se llama a sí mismo en su propio idioma
    private static readonly string[] folders = { "es", "en" };
    private static readonly string[] names = { "Español", "English" };

    private static readonly NumberFormat format = new();
    private static readonly HashSet<string> missing = new();
    private static Dictionary<string, string> spanish;
    private static Dictionary<string, string> current;

    // Sube con cada cambio de idioma: quien guarda un texto escrito sabe así cuándo repetirlo
    public static int Version { get; private set; }

    public static string LanguageName => names[(int)GameSettings.Language];

    // Claves pedidas que no están en ningún archivo, para el comprobador
    public static IReadOnlyCollection<string> Missing => missing;

    // =========================
    // PEDIR UN TEXTO
    // =========================

    /*
     * El texto de esa clave. Con args, los pone en sus huecos. Si no existe, devuelve la clave
     * entre corchetes: se ve en pantalla cuál falta.
     */
    public static string Get(string key, params object[] args)
    {
        if (!TryFind(key, out string text))
        {
            if (missing.Add(key))
                Debug.LogWarning($"[Texts] No existe el texto \"{key}\"");

            return $"[{key}]";
        }

        if (args.Length == 0)
            return text;

        try
        {
            return string.Format(format, text, args);
        }
        catch (FormatException)
        {
            Debug.LogWarning($"[Texts] \"{key}\" tiene mal los huecos. Solo puede usar de {{0}} a {{{args.Length - 1}}}: {text}");
            return text;
        }
    }

    // Sin palabras destacadas, para lo que se dibuja apagado
    public static string RemoveHighlight(string text) => text.Replace(KeywordStart, "").Replace(KeywordEnd, "");

    public static bool Has(string key) => TryFind(key, out _);

    private static bool TryFind(string key, out string text)
    {
        if (current == null)
            Load();

        // Una clave vacía en otro idioma es que aún no se ha traducido
        return (current.TryGetValue(key, out text) && (text != "" || current == spanish)) || spanish.TryGetValue(key, out text);
    }

    // =========================
    // LEER LOS ARCHIVOS
    // =========================

    // La llama GameSettings al cambiar de idioma. Los archivos se leen al pedir el primer texto
    public static void Reload()
    {
        current = null;
        missing.Clear();
        Version++;
    }

    private static void Load()
    {
        spanish = ReadFolder(Language.Spanish);
        current = GameSettings.Language == Language.Spanish ? spanish : ReadFolder(GameSettings.Language);
    }

    private static Dictionary<string, string> ReadFolder(Language language)
    {
        Dictionary<string, string> texts = new();

        foreach (TextAsset file in Resources.LoadAll<TextAsset>(Folder + folders[(int)language]))
            ReadFile(file, texts);

        return texts;
    }

    private static void ReadFile(TextAsset file, Dictionary<string, string> texts)
    {
        string key = null;
        StringBuilder text = new();

        void Save()
        {
            if (key == null)
                return;

            string styled = keyword.Replace(text.ToString(), KeywordStart + "$1" + KeywordEnd);

            if (styled.Contains('*'))
                Debug.LogWarning($"[Texts] \"{key}\", en {file.name}, tiene un * sin cerrar");

            if (!texts.TryAdd(key, styled))
                Debug.LogWarning($"[Texts] \"{key}\" está repetida, la segunda vez en {file.name}. Se usa la primera");
        }

        foreach (string raw in file.text.TrimStart('\uFEFF').Split('\n'))
        {
            string line = raw.Trim();

            if (line == "" || line[0] == '#')
                continue;

            if (line[0] == '|')
            {
                // Tras "clave =", la primera línea no añade un renglón vacío
                if (text.Length > 0)
                    text.Append('\n');

                text.Append(line.Substring(1).Trim());
                continue;
            }

            int equals = line.IndexOf('=');

            if (equals < 0)
            {
                Debug.LogWarning($"[Texts] En {file.name} hay una línea sin clave. ¿Le falta la | del principio?: {line}");
                continue;
            }

            Save();
            key = line.Substring(0, equals).Trim();
            text.Clear().Append(line.Substring(equals + 1).Trim());
        }

        Save();
    }

    /*
     * Los números con decimales se escriben con dos como mucho, sin tener que decirlo en cada
     * hueco. Un hueco con su propio formato, como {0:0}, usa ese.
     */
    private class NumberFormat : IFormatProvider, ICustomFormatter
    {
        public object GetFormat(Type type) => type == typeof(ICustomFormatter) ? this : null;

        public string Format(string style, object value, IFormatProvider provider)
        {
            if (value is not IFormattable number)
                return value?.ToString() ?? "";

            return number.ToString(value is float && string.IsNullOrEmpty(style) ? "0.##" : style, CultureInfo.CurrentCulture);
        }
    }
}
