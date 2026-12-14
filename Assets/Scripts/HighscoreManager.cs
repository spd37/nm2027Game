using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

[Serializable]
public class HighscoreEntry
{
    public string Name;
    public int Score;
}

[Serializable]
class HighscoreData
{
    public List<HighscoreEntry> Entries = new List<HighscoreEntry>();
}

/// Αποθηκεύει το top 10 σε JSON (JsonUtility, χωρίς εξωτερικές εξαρτήσεις).
public static class HighscoreManager
{
    static string FilePath
    {
        get { return Path.Combine(Application.persistentDataPath, "highscores.json"); }
    }

    public static List<HighscoreEntry> Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var data = JsonUtility.FromJson<HighscoreData>(File.ReadAllText(FilePath));
                if (data != null && data.Entries != null) return data.Entries;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Could not load highscores: " + e.Message);
        }
        return new List<HighscoreEntry>();
    }

    public static void Add(string playerName, int score)
    {
        var list = Load();
        list.Add(new HighscoreEntry { Name = playerName, Score = score });
        list = list.OrderByDescending(e => e.Score).Take(10).ToList();

        try
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(new HighscoreData { Entries = list }));
        }
        catch (Exception e)
        {
            Debug.LogWarning("Could not save highscores: " + e.Message);
        }
    }
}
