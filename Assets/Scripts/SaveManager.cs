using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using Object = UnityEngine.Object;

//SaveManager.SaveGame();
//SaveManager.LoadGame();

// Wat wordt waar opgeslagen:
// - save.json:   alles wat in een variabele van DayManager / CoinManager / SeedManager leeft
//                (dag, coins, seeds, grondstoffen, plots, composter, kansen op regen/storm/shiny)
// - PlayerPrefs: unlocks, aankopen, streaks, kippen, eieren, feeders, processor en shop stock
//                (die scripts lezen en schrijven dat zelf al rechtstreeks)
// SaveGame() schrijft beide tegelijk weg, zodat ze altijd bij elkaar passen.
//
// Er wordt opgeslagen: aan het eind van de nacht, bij elke scenewissel en wanneer de app
// naar de achtergrond gaat of afsluit (zie DayManager).

public static class SaveManager
{
    private static string SavePath => Application.persistentDataPath + "/save.json";
    private static string BackupPath => Application.persistentDataPath + "/save_backup.json"; // de vorige save
    private static string TempPath => Application.persistentDataPath + "/save_new.json";      // wordt nu geschreven

    // ================= SAVE =================

    public static void SaveGame()
    {
        if (DayManager.Instance == null || CoinManager.Instance == null || SeedManager.Instance == null)
            return;

        // Tijdens de nacht is de nieuwe dag nog niet af, DayManager slaat zelf op als alles verwerkt is
        if (DayManager.Instance.isEndingDay)
            return;

        SaveData data = new SaveData();

        DayManager.Instance.SaveTo(data);
        CoinManager.Instance.SaveTo(data);
        SeedManager.Instance.SaveTo(data);

        WriteSafely(JsonUtility.ToJson(data, true));
        PlayerPrefs.Save();

        Debug.Log("Saved game");
    }

    // Eerst helemaal in een nieuw bestand schrijven en dan pas omwisselen.
    // Valt de telefoon halverwege uit, dan is er altijd nog een hele save over.
    private static void WriteSafely(string json)
    {
        try
        {
            using (var stream = new FileStream(TempPath, FileMode.Create))
            using (var writer = new StreamWriter(stream))
            {
                writer.Write(json);
                writer.Flush();
                stream.Flush(true); // echt op de opslag, niet alleen in het geheugen
            }

            if (File.Exists(SavePath))
            {
                if (File.Exists(BackupPath)) File.Delete(BackupPath);
                File.Move(SavePath, BackupPath);
            }
            File.Move(TempPath, SavePath);
        }
        catch (Exception e)
        {
            Debug.LogError("Saving failed: " + e.Message); // bv. opslag vol, de vorige save blijft staan
        }
    }

    // ================= LOAD =================

    public static void LoadGame()
    {
        SaveData data = Read(SavePath) ?? Read(BackupPath);
        if (data == null) return;

        DayManager.Instance.LoadFrom(data);
        CoinManager.Instance.LoadFrom(data);
        SeedManager.Instance.LoadFrom(data);

        Debug.Log("Loaded game");
    }

    // null als het bestand er niet is of beschadigd is
    private static SaveData Read(string path)
    {
        if (!File.Exists(path)) return null;

        try
        {
            return JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Could not read {path}: {e.Message}");
            return null;
        }
    }

    // ================= DELETE =================

    public static void DeleteSave()
    {
        foreach (string path in new[] { SavePath, BackupPath, TempPath })
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    // ================= RESET =================

    // Alles wissen en vanaf dag 1 beginnen
    public static void ResetAllProgress()
    {
        DeleteSave();
        PlayerPrefs.DeleteAll();
        SoundSettings.Save(); // geluid uit blijft geluid uit

        // Deze managers blijven tussen scenes bestaan, weghalen zodat ze bij de herstart vers beginnen
        if (DayManager.Instance != null) Object.Destroy(DayManager.Instance.gameObject);
        if (CoinManager.Instance != null) Object.Destroy(CoinManager.Instance.gameObject);
        if (SeedManager.Instance != null) Object.Destroy(SeedManager.Instance.gameObject);

        SceneManager.LoadScene(0); // Herstart game
    }
}
