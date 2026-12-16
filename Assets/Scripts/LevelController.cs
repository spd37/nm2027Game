using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// Βάλε αυτό το script σε ένα άδειο GameObject σε κάθε σκηνή Level1, Level2, Level3.
/// Το επίπεδο καθορίζεται από το όνομα της σκηνής ("Level1", "Level2", "Level3").
/// Χτίζει αρένα, παίκτη, φρουρούς, κάμερα και HUD από κώδικα.
public class LevelController : MonoBehaviour
{
    struct Def
    {
        public float Time;
        public float GuardSpeed;
        public float ChaseSpeed;   // 0 = οι φρουροί δεν κυνηγάνε
        public (Vector3 center, Vector3 size)[] Walls;
        public Vector3[][] Guards;
    }

    static Vector3 P(float x, float z) { return new Vector3(x, 0f, z); }
    static (Vector3, Vector3) W(float cx, float cz, float sx, float sz)
    {
        return (new Vector3(cx, 1.5f, cz), new Vector3(sx, 3f, sz));
    }

    static readonly Def[] Defs =
    {
        // Level 1
        new Def {
            Time = 45f, GuardSpeed = 3f,
            Walls = new[] { W(-5, 6, 2, 12), W(5, -6, 2, 12) },
            Guards = new[] { new[] { P(0, -8), P(0, 8) } }
        },
        // Level 2
        new Def {
            Time = 45f, GuardSpeed = 3.5f,
            Walls = new[] { W(-10, -6, 2, 12), W(0, 6, 2, 12), W(10, -6, 2, 12) },
            Guards = new[] { new[] { P(-5, -8), P(-5, 8) }, new[] { P(5, 8), P(5, -8) } }
        },
        // Level 3
        new Def {
            Time = 40f, GuardSpeed = 4f,
            Walls = new[] { W(-10, -6, 2, 12), W(0, 6, 2, 12), W(10, -6, 2, 12) },
            Guards = new[] { new[] { P(-5, -8), P(-5, 8) }, new[] { P(5, 8), P(5, -8) }, new[] { P(15, -8), P(15, 8) } }
        },
        // Difficult 1-3 (οι φρουροί ΚΥΝΗΓΑΝΕ) – αντιστοιχούν στα Level1-3
        new Def {
            Time = 50f, GuardSpeed = 3f, ChaseSpeed = 5.5f,
            Walls = new[] { W(-5, 6, 2, 12), W(5, -6, 2, 12) },
            Guards = new[] { new[] { P(0, -8), P(0, 8) } }
        },
        new Def {
            Time = 50f, GuardSpeed = 3.5f, ChaseSpeed = 6f,
            Walls = new[] { W(-10, -6, 2, 12), W(0, 6, 2, 12), W(10, -6, 2, 12) },
            Guards = new[] { new[] { P(-5, -8), P(-5, 8) }, new[] { P(5, 8), P(5, -8) } }
        },
        new Def {
            Time = 45f, GuardSpeed = 4f, ChaseSpeed = 6.5f,
            Walls = new[] { W(-10, -6, 2, 12), W(0, 6, 2, 12), W(10, -6, 2, 12) },
            Guards = new[] { new[] { P(-5, -8), P(-5, 8) }, new[] { P(5, 8), P(5, -8) }, new[] { P(15, -8), P(15, 8) } }
        },
    };

    static readonly Vector3 StartPos = new Vector3(-17f, 1.1f, 4f);
    static readonly Vector3 ExitPos = new Vector3(17f, 0f, 4f);

    int _level;
    float _timeLeft;
    bool _ended;
    SimplePlayer _player;
    Camera _cam;
    readonly List<Guard> _guards = new List<Guard>();

    Text _timeText, _levelText, _scoreText, _banner;
    RectTransform _hpFill, _stFill;
    Image[] _vu;   // VU meter θορύβου (μόνο στο Difficult)
    RectTransform _pausePanel;
    bool _paused;
    Material _baseMat;
    string _shaderName = "?";
    int _colliderCount;
    Text _debugText;
    readonly Dictionary<Color, Material> _mats = new Dictionary<Color, Material>();
    Transform _hud;

    void Start()
    {
        Time.timeScale = 1f;
        var digits = SceneManager.GetActiveScene().name.Replace("Level", "");
        if (!int.TryParse(digits, out _level)) _level = 1;
        _level = Mathf.Clamp(_level, 1, GameManager.LevelCount);
        GameManager.Instance.CurrentLevel = _level;
        Music.Play();

        // Στο Difficult χρησιμοποιούνται οι ορισμοί 4-6 (με φρουρούς που κυνηγάνε)
        var def = Defs[(GameManager.Instance.HardMode ? GameManager.LevelCount : 0) + _level - 1];
        _timeLeft = def.Time;

        BuildLevel(def);
        BuildHud();
        Physics.SyncTransforms();   // τα colliders των τοίχων να είναι έτοιμα από το πρώτο frame
    }

    // ---------------------------------------------------------------- build
    void BuildLevel(Def def)
    {
        // Φωτισμός ορισμένος από κώδικα: στο build δεν υπάρχει "αυτόματος" ambient φωτισμός του editor,
        // οπότε οι τοίχοι έβγαιναν μαύροι/αόρατοι.
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.6f, 0.6f, 0.66f);

        if (FindAnyObjectByType<Light>() == null)
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        _cam = Camera.main;
        if (_cam == null)
        {
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            _cam = camGo.GetComponent<Camera>();
        }
        _cam.clearFlags = CameraClearFlags.SolidColor;
        _cam.backgroundColor = new Color(0.05f, 0.06f, 0.09f);

        // Δάπεδο + εξωτερικοί τοίχοι
        Cube("Floor", null, new Vector3(0, -0.5f, 0), new Vector3(40, 1, 24), new Color(0.32f, 0.35f, 0.4f), true);
        var wallColor = new Color(0.5f, 0.5f, 0.6f);
        Cube("Border", null, new Vector3(0, 1.5f, 12.5f), new Vector3(41, 3, 1), wallColor, true);
        Cube("Border", null, new Vector3(0, 1.5f, -12.5f), new Vector3(41, 3, 1), wallColor, true);
        Cube("Border", null, new Vector3(20.5f, 1.5f, 0), new Vector3(1, 3, 25), wallColor, true);
        Cube("Border", null, new Vector3(-20.5f, 1.5f, 0), new Vector3(1, 3, 25), wallColor, true);

        foreach (var w in def.Walls)
            Cube("Wall", null, w.center, w.size, new Color(0.78f, 0.5f, 0.36f), true);
        Pathfinder.Build(def.Walls, 0.6f);   // για τους φρουρούς που κυνηγάνε

        // Έξοδος (πράσινη πλάκα)
        Cube("Exit", null, ExitPos + new Vector3(0, 0.1f, 0), new Vector3(3, 0.2f, 3), new Color(0.2f, 0.9f, 0.3f), false);

        // Μοντέλα (αν υπάρχει CharacterSet στο Resources), αλλιώς κάψουλα/κύβοι
        var set = Resources.Load<CharacterSet>("CharacterSet");
        bool models = set != null && set.WalkClip != null;

        // Παίκτης
        var p = new GameObject("Player");
        p.transform.position = StartPos;
        var cc = p.AddComponent<CharacterController>();
        cc.height = 2f;
        cc.radius = 0.5f;
        _player = p.AddComponent<SimplePlayer>();
        if (models && set.PlayerModel != null)
        {
            _player.Visual = CharacterVisual.Attach(set.PlayerModel, p.transform, new Vector3(0f, -1f, 0f), set.WalkClip, set.IdleClip);
        }
        else
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.transform.SetParent(p.transform, false);
            Paint(body, new Color(0.25f, 0.5f, 1f));
            Destroy(body.GetComponent<Collider>());
        }

        // Φρουροί
        int i = 0;
        foreach (var waypoints in def.Guards)
        {
            var g = new GameObject("Guard " + (++i));
            g.transform.position = waypoints[0];
            var guard = g.AddComponent<Guard>();
            guard.Init(waypoints, def.GuardSpeed, _player, def.ChaseSpeed);
            _guards.Add(guard);
            if (models && set.GuardModel != null)
            {
                guard.Visual = CharacterVisual.Attach(set.GuardModel, g.transform, Vector3.zero, set.WalkClip, set.IdleClip);
            }
            else
            {
                Cube("Body", g.transform, new Vector3(0, 1f, 0), new Vector3(1, 2, 1), new Color(0.85f, 0.2f, 0.2f), false);
                Cube("Nose", g.transform, new Vector3(0, 1.5f, 0.55f), new Vector3(0.4f, 0.4f, 0.6f), Color.yellow, false);
            }
        }
    }

    GameObject Cube(string name, Transform parent, Vector3 pos, Vector3 scale, Color color, bool collider)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Paint(go, color);
        if (!collider) Destroy(go.GetComponent<Collider>());
        else _colliderCount++;
        return go;
    }

    /// Χρωματίζει ένα αντικείμενο. Στο build το προεπιλεγμένο υλικό των primitives βγαίνει ροζ (magenta),
    /// γι' αυτό χρησιμοποιούμε shader που ξέρουμε ότι υπάρχει στο build.
    void Paint(GameObject go, Color color)
    {
        var rend = go.GetComponent<Renderer>();
        if (_baseMat == null)
        {
            _baseMat = FindBaseMaterial();
            _shaderName = _baseMat != null ? _baseMat.shader.name : "NONE (default)";
            Debug.Log("Arena shader: " + _shaderName);
        }
        if (_baseMat == null)
        {
            rend.material.color = color;   // τελευταία λύση
            return;
        }

        Material mat;
        if (!_mats.TryGetValue(color, out mat))
        {
            mat = new Material(_baseMat);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            _mats[color] = mat;
        }
        rend.sharedMaterial = mat;
    }

    Material FindBaseMaterial()
    {
        // 1) Υλικό που έφτιαξες εσύ: Assets/Resources/ArenaMaterial (προαιρετικό)
        var custom = Resources.Load<Material>("ArenaMaterial");
        if (custom != null) return custom;

        // 2) Δανειζόμαστε το shader από τα μοντέλα των χαρακτήρων (αυτό σίγουρα υπάρχει στο build)
        var set = Resources.Load<CharacterSet>("CharacterSet");
        if (set != null && set.PlayerModel != null)
        {
            foreach (var r in set.PlayerModel.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterial;
                if (m != null && m.shader != null && m.shader.isSupported)
                    return new Material(m.shader);
            }
        }

        // 3) Shader του URP, αν έχει συμπεριληφθεί στο build
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit != null) return new Material(lit);
        return null;
    }

    void BuildHud()
    {
        _hud = UIFactory.CreateCanvas("HUD").transform;
        var topCenter = new Vector2(0.5f, 1f);
        var topLeft = new Vector2(0f, 1f);
        var topRight = new Vector2(1f, 1f);
        var bottomLeft = new Vector2(0f, 0f);

        _timeText = UIFactory.MakeLabel(_hud, "", 64, topCenter, new Vector2(0, -20));
        _levelText = UIFactory.MakeLabel(_hud, "", 40, topLeft, new Vector2(30, -20), TextAnchor.MiddleLeft, 700);
        _scoreText = UIFactory.MakeLabel(_hud, "", 40, topRight, new Vector2(-30, -20), TextAnchor.MiddleRight, 700);

        _hpFill = UIFactory.MakeBar(_hud, bottomLeft, new Vector2(30, 80), new Vector2(420, 36), new Color(0.85f, 0.2f, 0.2f));
        _stFill = UIFactory.MakeBar(_hud, bottomLeft, new Vector2(30, 30), new Vector2(420, 36), new Color(0.25f, 0.55f, 1f));
        UIFactory.MakeLabel(_hud, "Health", 30, bottomLeft, new Vector2(460, 80), TextAnchor.MiddleLeft, 300);
        UIFactory.MakeLabel(_hud, "Stamina", 30, bottomLeft, new Vector2(460, 30), TextAnchor.MiddleLeft, 300);

        _banner = UIFactory.MakeCenterLabel(_hud, "", 80, Vector2.zero);

        // Προσωρινό debug κείμενο κάτω δεξιά (δείχνει shader και αριθμό colliders)
        _debugText = UIFactory.MakeLabel(_hud, "", 22, new Vector2(1f, 0f), new Vector2(-20, 20), TextAnchor.LowerRight, 1100);
        _debugText.color = new Color(1f, 1f, 1f, 0.6f);

        // Μενού παύσης (ESC)
        _pausePanel = UIFactory.MakePanel(_hud, new Color(0f, 0f, 0f, 0.8f));
        UIFactory.MakeCenterLabel(_pausePanel, "PAUSED", 100, new Vector2(0, 220));
        UIFactory.MakeCenterLabel(_pausePanel, "Quit to Main Menu?", 60, new Vector2(0, 100));
        UIFactory.MakeButton(_pausePanel, "Yes - Main Menu", new Vector2(0, -20), QuitToMenu);
        UIFactory.MakeButton(_pausePanel, "No - Resume", new Vector2(0, -120), TogglePause);
        UIFactory.MakeCenterLabel(_pausePanel, "Press ESC again to resume", 32, new Vector2(0, -230));
        _pausePanel.gameObject.SetActive(false);

        // VU meter θορύβου: φαίνεται μόνο στο Difficult, όπου οι φρουροί ακούνε
        if (GameManager.Instance.HardMode)
        {
            var bottomCenter = new Vector2(0.5f, 0f);
            UIFactory.MakeLabel(_hud, "NOISE", 30, bottomCenter, new Vector2(0, 90));
            _vu = UIFactory.MakeVuMeter(_hud, bottomCenter, new Vector2(0, 25), 16, new Vector2(34, 50), 6f);
        }
    }

    // ---------------------------------------------------------------- loop
    void Update()
    {
        if (_player == null) return;

        if (!_ended && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            TogglePause();

        _levelText.text = (GameManager.Instance.HardMode ? "DIFFICULT " : "") + "Level " + _level + " / " + GameManager.LevelCount
                          + "   " + GameManager.Instance.PlayerName;
        _scoreText.text = "Score: " + GameManager.Instance.TotalScore;
        _timeText.text = "Time: " + Mathf.CeilToInt(Mathf.Max(0f, _timeLeft));
        _timeText.color = _timeLeft < 10f ? Color.red : Color.white;
        UIFactory.SetBar(_hpFill, _player.Health / _player.MaxHealth);
        UIFactory.SetBar(_stFill, _player.Stamina / _player.MaxStamina);
        if (_vu != null) UpdateVu();
        if (_debugText != null)
            _debugText.text = "shader: " + _shaderName + "   colliders: " + _colliderCount
                            + "   pos: " + _player.transform.position.x.ToString("0.0") + ", " + _player.transform.position.z.ToString("0.0");

        if (_ended) return;

        _timeLeft -= Time.deltaTime;

        Vector3 flat = _player.transform.position - ExitPos;
        flat.y = 0f;
        if (flat.magnitude < 1.8f) { Win(); return; }
        if (_player.Health <= 0f) { Lose("You ran out of health!"); return; }
        if (_timeLeft <= 0f) { Lose("Time's up!"); }
    }

    void TogglePause()
    {
        _paused = !_paused;
        _pausePanel.gameObject.SetActive(_paused);
        Time.timeScale = _paused ? 0f : 1f;
    }

    void QuitToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    void UpdateVu()
    {
        int n = _vu.Length;
        int lit = Mathf.CeilToInt(_player.Noise * n - 0.01f);
        for (int i = 0; i < n; i++)
        {
            Color c = i < n * 0.5f ? new Color(0.2f, 0.9f, 0.3f)        // πράσινο: ησυχία / περπάτημα
                    : i < n * 0.75f ? new Color(1f, 0.85f, 0.1f)       // κίτρινο
                    : new Color(1f, 0.15f, 0.1f);                      // κόκκινο: τρέξιμο
            _vu[i].color = i < lit ? c : new Color(c.r * 0.25f, c.g * 0.25f, c.b * 0.25f, 0.7f);
        }
    }

    void LateUpdate()
    {
        if (_player == null || _cam == null) return;
        _cam.transform.position = _player.transform.position + new Vector3(0f, 16f, -9f);
        _cam.transform.LookAt(_player.transform.position);
    }

    // ---------------------------------------------------------------- end states
    void FreezeAll()
    {
        _player.enabled = false;
        if (_player.Visual != null) _player.Visual.SetMoving(false, 1f);
        foreach (var g in _guards) g.Freeze();
        Sfx.StopAll();   // σταματά τυχόν μπιπ που παίζει
    }

    void Win()
    {
        _ended = true;
        FreezeAll();
        Sfx.Win();
        int levelScore = 100 + Mathf.RoundToInt(_timeLeft * 10f) + Mathf.RoundToInt(_player.Health);
        GameManager.Instance.TotalScore += levelScore;

        if (_level >= GameManager.LevelCount) ShowEnd("YOU WIN!");
        else StartCoroutine(NextLevelRoutine(levelScore));
    }

    IEnumerator NextLevelRoutine(int levelScore)
    {
        _banner.text = "Level complete!  +" + levelScore;
        yield return new WaitForSeconds(2f);
        GameManager.Instance.NextLevel();
    }

    void Lose(string reason)
    {
        _ended = true;
        FreezeAll();
        Music.Stop();
        Sfx.Lose();
        ShowEnd("GAME OVER", reason);
    }

    void ShowEnd(string title, string subtitle = null)
    {
        var gm = GameManager.Instance;
        HighscoreManager.Add(gm.PlayerName + (gm.HardMode ? " [HARD]" : ""), gm.TotalScore);

        var panel = UIFactory.MakePanel(_hud, new Color(0f, 0f, 0f, 0.85f));
        UIFactory.MakeCenterLabel(panel, title, 120, new Vector2(0, 220));
        if (!string.IsNullOrEmpty(subtitle))
            UIFactory.MakeCenterLabel(panel, subtitle, 50, new Vector2(0, 110));
        UIFactory.MakeCenterLabel(panel, gm.PlayerName + "  -  Score: " + gm.TotalScore, 60, new Vector2(0, 20));
        // Ξεκινάς πάντα από την αρχή (Level 1, σκορ 0)
        UIFactory.MakeButton(panel, "Play Again", new Vector2(0, -110), () =>
        {
            if (gm.HardMode) gm.StartHardMode(gm.PlayerName);
            else gm.StartNewRun(gm.PlayerName);
        });
        UIFactory.MakeButton(panel, "Main Menu", new Vector2(0, -210), () => SceneManager.LoadScene("MainMenu"));
    }
}