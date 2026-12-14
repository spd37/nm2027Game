using UnityEngine;
using UnityEngine.SceneManagement;

/// Κρατά όνομα παίκτη, σκορ και τρέχον επίπεδο ανάμεσα στις σκηνές.
/// Δημιουργείται αυτόματα όταν χρειαστεί (δεν χρειάζεται να μπει σε σκηνή).
public class GameManager : MonoBehaviour
{
    public const int LevelCount = 3;
    static GameManager _instance;

    public static GameManager Instance
    {
        get
        {
            if (_instance == null)
            {
                var go = new GameObject("GameManager");
                _instance = go.AddComponent<GameManager>();
                DontDestroyOnLoad(go);
            }
            return _instance;
        }
    }

    public string PlayerName = "Player";
    public int TotalScore;
    public int CurrentLevel = 1;
    public bool HardMode;   // true = ειδικό επίπεδο "Difficult" όπου ο φρουρός κυνηγάει

    public void StartNewRun(string playerName)
    {
        PlayerName = string.IsNullOrWhiteSpace(playerName) ? "Player" : playerName.Trim();
        TotalScore = 0;
        CurrentLevel = 1;
        HardMode = false;
        SceneManager.LoadScene("Level1");
    }

    public void StartHardMode(string playerName)
    {
        PlayerName = string.IsNullOrWhiteSpace(playerName) ? "Player" : playerName.Trim();
        TotalScore = 0;
        CurrentLevel = 1;
        HardMode = true;
        SceneManager.LoadScene("Level1");   // ξεκινά από το Level1 – τα επόμενα επίπεδα φορτώνονται κανονικά (Level2, Level3)
    }

    public void NextLevel()
    {
        CurrentLevel++;
        SceneManager.LoadScene("Level" + CurrentLevel);
    }
}

/// Αποθήκευση ρυθμίσεων (ένταση ήχου, fullscreen) με PlayerPrefs.
public static class GameSettings
{
    public static float Volume
    {
        get { return PlayerPrefs.GetFloat("volume", 1f); }
        set { PlayerPrefs.SetFloat("volume", value); AudioListener.volume = value; }
    }

    public static bool Fullscreen
    {
        get { return PlayerPrefs.GetInt("fullscreen", 1) == 1; }
        set { PlayerPrefs.SetInt("fullscreen", value ? 1 : 0); Screen.fullScreen = value; }
    }

    public static void Apply()
    {
        AudioListener.volume = Volume;
        Screen.fullScreen = Fullscreen;
    }
}
