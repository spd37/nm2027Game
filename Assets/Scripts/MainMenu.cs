using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// Βάλε αυτό το script σε ένα άδειο GameObject στη σκηνή "MainMenu".
public class MainMenu : MonoBehaviour
{
    RectTransform _main, _scores, _settings;
    InputField _nameInput;
    Text _scoreText, _fullscreenLabel;

    void Start()
    {
        GameSettings.Apply();
        Music.Play();
        var canvas = UIFactory.CreateCanvas("MainMenuCanvas");
        var bg = new Color(0.08f, 0.1f, 0.14f);

        // ---------- Main ----------
        _main = UIFactory.MakePanel(canvas.transform, bg);
        UIFactory.MakeCenterLabel(_main, "STEALTH DASH", 110, new Vector2(0, 330));
        _nameInput = UIFactory.MakeInput(_main, "Enter your name", new Vector2(0, 170));
        _nameInput.text = GameManager.Instance.PlayerName == "Player" ? "" : GameManager.Instance.PlayerName;
        UIFactory.MakeButton(_main, "Start Game", new Vector2(0, 50), StartGame);
        UIFactory.MakeButton(_main, "Difficult", new Vector2(0, -50), () => GameManager.Instance.StartHardMode(_nameInput.text));
        UIFactory.MakeButton(_main, "Highscores", new Vector2(0, -150), () => { RefreshScores(); Show(_scores); });
        UIFactory.MakeButton(_main, "Settings", new Vector2(0, -250), () => Show(_settings));
        UIFactory.MakeButton(_main, "Quit", new Vector2(0, -350), Application.Quit);

        // ---------- Highscores ----------
        _scores = UIFactory.MakePanel(canvas.transform, bg);
        UIFactory.MakeCenterLabel(_scores, "HIGHSCORES", 80, new Vector2(0, 400));
        _scoreText = UIFactory.MakeCenterLabel(_scores, "", 42, new Vector2(0, 40));
        UIFactory.MakeButton(_scores, "Back", new Vector2(0, -430), () => Show(_main));

        // ---------- Settings ----------
        _settings = UIFactory.MakePanel(canvas.transform, bg);
        UIFactory.MakeCenterLabel(_settings, "SETTINGS", 80, new Vector2(0, 300));
        UIFactory.MakeCenterLabel(_settings, "Volume", 40, new Vector2(0, 150));
        UIFactory.MakeSlider(_settings, new Vector2(0, 80), GameSettings.Volume, v => GameSettings.Volume = v);
        var fsButton = UIFactory.MakeButton(_settings, "", new Vector2(0, -40), ToggleFullscreen);
        _fullscreenLabel = fsButton.GetComponentInChildren<Text>();
        UpdateFullscreenLabel();
        UIFactory.MakeButton(_settings, "Back", new Vector2(0, -250), () => Show(_main));

        Show(_main);
    }

    void Show(RectTransform panel)
    {
        _main.gameObject.SetActive(panel == _main);
        _scores.gameObject.SetActive(panel == _scores);
        _settings.gameObject.SetActive(panel == _settings);
    }

    void StartGame()
    {
        GameManager.Instance.StartNewRun(_nameInput.text);
    }

    void RefreshScores()
    {
        var list = HighscoreManager.Load();
        _scoreText.text = list.Count == 0
            ? "No scores yet"
            : string.Join("\n", list.Select((e, i) => (i + 1) + ".  " + e.Name + "  -  " + e.Score));
    }

    void ToggleFullscreen()
    {
        GameSettings.Fullscreen = !GameSettings.Fullscreen;
        UpdateFullscreenLabel();
    }

    void UpdateFullscreenLabel()
    {
        _fullscreenLabel.text = "Fullscreen: " + (GameSettings.Fullscreen ? "ON" : "OFF");
    }
}
