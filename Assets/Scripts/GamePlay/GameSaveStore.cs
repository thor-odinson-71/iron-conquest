using UnityEngine;
using System.IO;

internal static class GameSaveStore
{
    // Path and serialization remain compatible with existing saved games.
    private static string SavePath => Path.Combine(Application.persistentDataPath, "savegame.json");

    public static bool Exists() => File.Exists(SavePath);

    public static void Save(SaveGameData data)
    {
        File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
        Debug.Log($"Spiel gespeichert: {SavePath}");
    }

    public static SaveGameData Load()
    {
        if (!Exists())
        {
            Debug.LogWarning("Kein Spielstand vorhanden.");
            return null;
        }
        Debug.Log("Spielstand an : " + SavePath);
        return JsonUtility.FromJson<SaveGameData>(File.ReadAllText(SavePath));
    }
}
