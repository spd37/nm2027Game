using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// Βάλε αυτό το script σε ένα άδειο GameObject στη σκηνή "MainMenu".
public class MainMenu : MonoBehaviour
{
    RectTransform _main, _scores, _settings, _instructions;
    Text _nameText, _warning, _scoreText, _fullscreenLabel;
    string _name = "";
    bool _caret;

    void Start()
    {
        GameSettings.Apply();
        Music.Play();
        var canvas = UIFactory.CreateCanvas("MainMenuCanvas");
        var bg = new Color(0.08f, 0.1f, 0.14f);

        // ---------- Main ----------
        _main = UIFactory.MakePanel(canvas.transform, bg);
        UIFactory.MakeCenterLabel(_main, "STEALTH DASH", 110, new Vector2(0, 330));
        _nameText = UIFactory.MakeTextBox(_main, new Vector2(0, 170), new Vector2(420, 70));
        _warning = UIFactory.MakeCenterLabel(_main, "", 26, new Vector2(0, 118));
        _warning.color = new Color(1f, 0.35f, 0.3f);
        UIFactory.MakeButton(_main, "Start Game", new Vector2(0, 60), () => TryStart(false));
        UIFactory.MakeButton(_main, "Difficult", new Vector2(0, -30), () => TryStart(true));
        UIFactory.MakeButton(_main, "Instructions", new Vector2(0, -120), () => Show(_instructions));
        UIFactory.MakeButton(_main, "Highscores", new Vector2(0, -210), () => { RefreshScores(); Show(_scores); });
        UIFactory.MakeButton(_main, "Settings", new Vector2(0, -300), () => Show(_settings));
        UIFactory.MakeButton(_main, "Quit", new Vector2(0, -390), Application.Quit);

        // ---------- Instructions ----------
        _instructions = UIFactory.MakePanel(canvas.transform, bg);
        UIFactory.MakeCenterLabel(_instructions, "INSTRUCTIONS", 70, new Vector2(0, 450));
        UIFactory.MakeLabel(_instructions, InstructionsText, 28, new Vector2(0.5f, 0.5f), new Vector2(0, 20),
                            TextAnchor.MiddleLeft, 1500);
        UIFactory.MakeButton(_instructions, "Back", new Vector2(0, -450), () => Show(_main));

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

        // Όνομα παίκτη: το πληκτρολογείς απευθείας (χωρίς κλικ), το θυμόμαστε για την επόμενη φορά
        _name = PlayerPrefs.GetString("playerName", "");
        RefreshName();
        if (Keyboard.current != null)
            Keyboard.current.onTextInput += OnTextInput;
    }

    void OnDestroy()
    {
        if (Keyboard.current != null)
            Keyboard.current.onTextInput -= OnTextInput;
    }

    void Update()
    {
        bool caret = ((int)(Time.unscaledTime * 2f)) % 2 == 0;
        if (caret != _caret) { _caret = caret; RefreshName(); }
    }

    void OnTextInput(char c)
    {
        if (_main == null || !_main.gameObject.activeInHierarchy) return;

        if (c == '\b')
        {
            if (_name.Length > 0) _name = _name.Substring(0, _name.Length - 1);
        }
        else if (!char.IsControl(c) && _name.Length < 16)
        {
            _name += c;
        }
        _warning.text = "";
        RefreshName();
    }

    void RefreshName()
    {
        if (_name.Length == 0)
        {
            _nameText.text = "Type your name";
            _nameText.color = new Color(0.5f, 0.5f, 0.5f);
        }
        else
        {
            _nameText.text = _name + (_caret ? "|" : "");
            _nameText.color = Color.black;
        }
    }

    const string InstructionsText =
        "GOAL\n" +
        "Reach the green exit before the time runs out.\n\n" +
        "CONTROLS\n" +
        "WASD or Arrow keys = move      Shift = run (uses stamina)\n\n" +
        "DANGER\n" +
        "Guards have a light cone. If a guard sees you or touches you,\n" +
        "your health drains. Health 0 or time 0 = GAME OVER.\n\n" +
        "SCORE\n" +
        "Each level: 100 + 10 per second left + health left.\n\n" +
        "START GAME (3 levels)\n" +
        "Level 1: 1 guard, 45 s     Level 2: 2 guards, 45 s     Level 3: 3 faster guards, 40 s\n\n" +
        "DIFFICULT (3 levels)\n" +
        "Guards CHASE you when they see you or hear you.\n" +
        "The NOISE meter shows how loud you are: standing = silent,\n" +
        "walking = quiet, running = loud. Break line of sight and stay quiet to lose them.\n" +
        "Level 1: 1 guard     Level 2: 2 guards     Level 3: 3 guards";

    void Show(RectTransform panel)
    {
        _main.gameObject.SetActive(panel == _main);
        _scores.gameObject.SetActive(panel == _scores);
        _settings.gameObject.SetActive(panel == _settings);
        _instructions.gameObject.SetActive(panel == _instructions);
    }

    void TryStart(bool hard)
    {
        string playerName = _name.Trim();
        if (playerName.Length == 0)
        {
            _warning.text = "Please type your name first!";
            return;
        }
        PlayerPrefs.SetString("playerName", playerName);
        if (hard) GameManager.Instance.StartHardMode(playerName);
        else GameManager.Instance.StartNewRun(playerName);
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
