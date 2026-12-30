using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/*
 * Lo que guarda cada archivo. Para guardar algo más basta con añadir un campo: los
 * archivos antiguos se leen igual y el campo nuevo empieza en su valor por defecto.
 */
[Serializable]
public class SaveData
{
    // Segundos jugados en runs, sin contar pausas ni menús
    public float playTime;
    public int knowledge;

    // Una entrada por personaje que haya conseguido algo
    public List<ClassRecord> classes = new();

    // La mejor de ese personaje. null si no tiene. id es el nombre de su asset, que no cambia nunca
    public Medal? GetMedal(string id)
    {
        ClassRecord record = classes.Find(c => c.id == id);
        return record == null || record.medal == 0 ? null : (Medal)(record.medal - 1);
    }

    // Solo si es mejor que la que tiene. Devuelve true si la cambia
    public bool RaiseMedal(string id, Medal medal)
    {
        Medal? best = GetMedal(id);

        if (best != null && best >= medal)
            return false;

        SetMedal(id, medal);
        return true;
    }

    public void SetMedal(string id, Medal? medal)
    {
        ClassRecord record = classes.Find(c => c.id == id);

        if (record == null)
        {
            record = new ClassRecord { id = id };
            classes.Add(record);
        }

        record.medal = medal == null ? 0 : (int)medal.Value + 1;
    }
}

// Lo que ha conseguido un personaje
[Serializable]
public class ClassRecord
{
    public string id;

    // 0, ninguna. Desde 1, en el orden de Medal. JsonUtility no sabe guardar un valor vacío
    public int medal;
}

/*
 * SaveSystem
 *
 * Tres archivos de guardado independientes, en formato JSON. Uno está en uso: el que
 * elige el jugador en el menú. RunManager le suma cada run al terminar.
 *
 * Se guardan en Application.persistentDataPath, la carpeta que Unity reserva al juego
 * en cada ordenador. Un archivo que no se puede leer no se usa ni se sobrescribe.
 */
public static class SaveSystem
{
    public const int SlotCount = 3;

    // De 1 a SlotCount; 0 si aún no se ha elegido
    public static int CurrentSlot { get; private set; }
    public static SaveData Current { get; private set; }
    public static bool HasSlot => CurrentSlot > 0;

    public static string GetPath(int slot)
    {
        return Path.Combine(Application.persistentDataPath, $"save_{slot}.json");
    }

    public static bool Exists(int slot)
    {
        return File.Exists(GetPath(slot));
    }

    /*
     * Pone un archivo en uso. Si está vacío no crea nada: se crea al terminar una run.
     */
    public static bool Select(int slot)
    {
        if (!TryRead(slot, out SaveData data))
            return false;

        CurrentSlot = slot;
        Current = data;
        return true;
    }

    /*
     * Suma una run terminada al archivo en uso y lo guarda.
     */
    public static void AddRun(float runTime, int knowledge)
    {
        if (!HasSlot)
            return;

        Current.playTime += runTime;
        Current.knowledge += knowledge;
        Write(CurrentSlot, Current);
    }

    /*
     * Un archivo que no existe da datos a cero. Devuelve false si está dañado.
     */
    public static bool TryRead(int slot, out SaveData data)
    {
        data = new SaveData();

        if (!Exists(slot))
            return true;

        try
        {
            data = JsonUtility.FromJson<SaveData>(File.ReadAllText(GetPath(slot)));
            return data != null;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveSystem] No se puede leer el archivo {slot}: {e.Message}");
            data = null;
            return false;
        }
    }

    /*
     * Escribe primero en un archivo aparte y después lo cambia por el bueno. Si el juego
     * se cierra a mitad, el guardado anterior sigue entero.
     */
    public static void Write(int slot, SaveData data)
    {
        string path = GetPath(slot);
        string temporary = path + ".tmp";

        try
        {
            File.WriteAllText(temporary, JsonUtility.ToJson(data, true));

            if (File.Exists(path))
                File.Replace(temporary, path, null);
            else
                File.Move(temporary, path);
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveSystem] No se puede guardar el archivo {slot}: {e.Message}");
        }
    }
}
