using System.Collections.Generic;
using UnityEngine;

/// Φρουρός: περιπολεί, "βλέπει" (κώνος + ακτίνα) και αν σε ακουμπήσει = Game Over.
/// Αν ChaseSpeed > 0, μόλις σε δει σε ΚΥΝΗΓΑΕΙ. Αν σε χάσει, γυρνάει στη θέση περιπολίας του.
public class Guard : MonoBehaviour
{
    public float Speed = 3f;
    public float ChaseSpeed = 0f;       // 0 = δεν κυνηγάει
    public float ViewRange = 9f;
    public float ViewAngle = 70f;       // συνολική γωνία όρασης (στην περιπολία)
    public float DamagePerSecond = 20f;
    public float TouchDistance = 1.3f;  // αν πλησιάσει τόσο κοντά = σε ακούμπησε
    public float TouchDamagePerSecond = 40f; // health που χάνεις ανά δευτερόλεπτο επαφής
    public float LoseTrackTime = 2.5f;  // δευτερόλεπτα χωρίς οπτική επαφή και σε χάνει

    enum State { Patrol, Chase, Return }
    State _state = State.Patrol;

    Vector3[] _waypoints;
    SimplePlayer _player;
    Light _light;
    public CharacterVisual Visual;   // προαιρετικό μοντέλο με animation
    Vector3 _prevPos;
    int _target;
    bool _wasAlert;
    Vector3 _lastSeen;
    float _lostTimer;
    readonly Stack<Vector3> _trail = new Stack<Vector3>();

    public bool SeesPlayer { get; private set; }
    public bool TouchedPlayer { get; private set; }
    /// Καλείται όταν τελειώνει το παιχνίδι: ο φρουρός σταματά (ούτε ήχος, ούτε ζημιά).
    public void Freeze()
    {
        if (Visual != null) Visual.SetMoving(false, 1f);
        enabled = false;
    }

    public bool IsChasing { get { return _state == State.Chase; } }

    public void Init(Vector3[] waypoints, float speed, SimplePlayer player, float chaseSpeed = 0f)
    {
        _waypoints = waypoints;
        Speed = speed;
        ChaseSpeed = chaseSpeed;
        _player = player;
        _prevPos = transform.position;

        // Φωτεινός κώνος για να φαίνεται τι βλέπει ο φρουρός
        var lightGo = new GameObject("Vision");
        lightGo.transform.SetParent(transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 1.1f, 0f);
        _light = lightGo.AddComponent<Light>();
        _light.type = LightType.Spot;
        _light.range = ViewRange;
        _light.spotAngle = ViewAngle;
        _light.color = new Color(1f, 0.6f, 0.3f);
        _light.intensity = 10f;
        _light.shadows = LightShadows.None;
    }

    void Update()
    {
        if (_waypoints == null || _player == null) return;

        bool sees = CanSeePlayer();

        switch (_state)
        {
            case State.Patrol:
                PatrolStep();
                if (sees && ChaseSpeed > 0f) StartChase();
                break;
            case State.Chase:
                ChaseStep(sees);
                break;
            case State.Return:
                ReturnStep();
                if (sees) { _state = State.Chase; _lostTimer = 0f; SetLight(true); }
                break;
        }

        SeesPlayer = sees;
        if (SeesPlayer && !_wasAlert) Sfx.Alert();   // ήχος μόλις σε εντοπίσει
        _wasAlert = SeesPlayer;

        if (SeesPlayer)
            _player.Damage(DamagePerSecond * (ChaseSpeed > 0f ? 0.4f : 1f) * Time.deltaTime);

        // Επαφή με τον φρουρό (οριζόντια απόσταση): χάνεις health ανάλογα με τον χρόνο επαφής
        Vector3 flat = _player.transform.position - transform.position;
        flat.y = 0f;
        TouchedPlayer = flat.magnitude <= TouchDistance;
        if (TouchedPlayer)
            _player.Damage(TouchDamagePerSecond * Time.deltaTime);

        if (Visual != null)
        {
            bool moved = (transform.position - _prevPos).sqrMagnitude > 0.000001f;
            Visual.SetMoving(moved, _state == State.Chase ? 3.5f : 2f);
        }
        _prevPos = transform.position;
    }

    // ------------------------------------------------------------ όραση
    bool CanSeePlayer()
    {
        Vector3 eye = transform.position + Vector3.up * 1.1f;
        Vector3 toPlayer = _player.transform.position - eye;
        float dist = toPlayer.magnitude;

        bool alert = _state != State.Patrol;
        float range = alert ? ViewRange * 1.3f : ViewRange;
        if (dist > range) return false;
        if (!alert && Vector3.Angle(transform.forward, toPlayer) > ViewAngle * 0.5f) return false;

        // Αν υπάρχει τοίχος ανάμεσα, η ακτίνα δεν θα χτυπήσει τον παίκτη
        if (Physics.Raycast(eye, toPlayer.normalized, out RaycastHit hit, range))
            return hit.collider.GetComponent<SimplePlayer>() != null;
        return false;
    }

    void SetLight(bool chasing)
    {
        if (_light != null)
            _light.color = chasing ? new Color(1f, 0.1f, 0.1f) : new Color(1f, 0.6f, 0.3f);
    }

    // ------------------------------------------------------------ καταστάσεις
    void PatrolStep()
    {
        Vector3 target = _waypoints[_target];
        MoveToward(target, Speed);
        Vector3 d = target - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude < 0.05f)
            _target = (_target + 1) % _waypoints.Length;
    }

    void StartChase()
    {
        _state = State.Chase;
        _trail.Clear();
        _trail.Push(transform.position);
        _lastSeen = _player.transform.position;
        _lostTimer = 0f;
        SetLight(true);
        Sfx.Alert();
    }

    void ChaseStep(bool sees)
    {
        if (sees) { _lastSeen = _player.transform.position; _lostTimer = 0f; }
        else _lostTimer += Time.deltaTime;

        MoveToward(_lastSeen, ChaseSpeed);

        // Αφήνει "ψίχουλα" ώστε να γυρίσει από την ίδια διαδρομή (χωρίς να περάσει τοίχους)
        if (_trail.Count == 0 || (transform.position - _trail.Peek()).magnitude > 0.5f)
            _trail.Push(transform.position);

        Vector3 d = _lastSeen - transform.position;
        d.y = 0f;
        bool reached = d.magnitude < 0.3f;
        if (_lostTimer >= LoseTrackTime || (reached && !sees))
        {
            _state = State.Return;
            SetLight(false);
        }
    }

    void ReturnStep()
    {
        if (_trail.Count == 0) { _state = State.Patrol; return; }
        Vector3 p = _trail.Peek();
        MoveToward(p, Speed * 1.5f);
        Vector3 d = p - transform.position;
        d.y = 0f;
        if (d.magnitude < 0.2f) _trail.Pop();
    }

    void MoveToward(Vector3 target, float speed)
    {
        target.y = transform.position.y;
        Vector3 dir = target - transform.position;
        if (dir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * Time.deltaTime);
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
    }
}
