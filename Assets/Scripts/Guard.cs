using System.Collections.Generic;
using UnityEngine;

/// Φρουρός: περιπολεί, "βλέπει" (κώνος + ακτίνα) και αν σε ακουμπήσει χάνεις health.
/// Αν ChaseSpeed > 0 (Difficult): μόλις σε δει Ή σε ακούσει, σε ΚΥΝΗΓΑΕΙ.
/// Η ακοή εξαρτάται από τον θόρυβο που κάνεις (στάση 0, περπάτημα μέτριος, τρέξιμο μέγιστος).
public class Guard : MonoBehaviour
{
    public float Speed = 3f;
    public float ChaseSpeed = 0f;        // 0 = δεν κυνηγάει (ούτε ακούει)
    public float ViewRange = 9f;
    public float ViewAngle = 70f;        // συνολική γωνία όρασης (στην περιπολία)
    public float HearRange = 14f;        // ακτίνα ακοής = θόρυβος (0-1) * HearRange
    public float DamagePerSecond = 20f;
    public float TouchDistance = 1.3f;   // αν πλησιάσει τόσο κοντά = σε ακούμπησε
    public float TouchDamagePerSecond = 40f;
    public float LoseTrackTime = 2.5f;   // δευτερόλεπτα χωρίς όραση/ακοή και σε χάνει

    enum State { Patrol, Chase, Return }
    State _state = State.Patrol;

    Vector3[] _waypoints;
    SimplePlayer _player;
    Light _light;
    public CharacterVisual Visual;       // προαιρετικό μοντέλο με animation
    Vector3 _prevPos;
    int _target;
    bool _wasAlert;
    float _alertCooldown;
    Vector3 _lastSeen;
    float _lostTimer;
    readonly Stack<Vector3> _trail = new Stack<Vector3>();
    List<Vector3> _path = new List<Vector3>();
    int _pathIndex;
    float _repathTimer;

    public bool SeesPlayer { get; private set; }
    public bool HearsPlayer { get; private set; }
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
        bool hears = CanHearPlayer();

        switch (_state)
        {
            case State.Patrol:
                PatrolStep();
                if ((sees || hears) && ChaseSpeed > 0f) StartChase();
                break;
            case State.Chase:
                ChaseStep(sees, hears);
                break;
            case State.Return:
                ReturnStep();
                if (sees || hears)
                {
                    _state = State.Chase;
                    _lostTimer = 0f;
                    _path.Clear();
                    SetLight(true);
                }
                break;
        }

        SeesPlayer = sees;
        HearsPlayer = hears;

        // Ήχος εντοπισμού (με μικρή καθυστέρηση, ώστε να μη μπιπάρει συνέχεια)
        _alertCooldown -= Time.deltaTime;
        bool alerted = sees || hears;
        if (alerted && !_wasAlert && _alertCooldown <= 0f)
        {
            Sfx.Alert();
            _alertCooldown = 1.5f;
        }
        _wasAlert = alerted;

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

    // ------------------------------------------------------------ αισθήσεις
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

    bool CanHearPlayer()
    {
        if (ChaseSpeed <= 0f) return false;          // η ακοή υπάρχει μόνο στο Difficult
        float noise = _player.Noise;
        if (noise < 0.05f) return false;

        Vector3 d = _player.transform.position - transform.position;
        d.y = 0f;
        return d.magnitude <= noise * HearRange;     // ακούει και μέσα από τοίχους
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
        _path.Clear();
        SetLight(true);
    }

    void ChaseStep(bool sees, bool hears)
    {
        Vector3 playerPos = _player.transform.position;

        if (sees)
        {
            // Οπτική επαφή: κατευθείαν πάνω σου
            _lastSeen = playerPos;
            _lostTimer = 0f;
            _path.Clear();
            MoveToward(_lastSeen, ChaseSpeed);
        }
        else
        {
            // Σε ακούει ή πάει στην τελευταία γνωστή θέση: ψάχνει δρόμο γύρω από τους τοίχους
            if (hears) { _lastSeen = playerPos; _lostTimer = 0f; }
            else _lostTimer += Time.deltaTime;
            FollowPathTo(_lastSeen, ChaseSpeed);
        }

        // Αφήνει "ψίχουλα" ώστε να γυρίσει από την ίδια διαδρομή (χωρίς να περάσει τοίχους)
        if (_trail.Count == 0 || (transform.position - _trail.Peek()).magnitude > 0.5f)
            _trail.Push(transform.position);

        Vector3 d = _lastSeen - transform.position;
        d.y = 0f;
        bool reached = d.magnitude < 0.5f;
        if (_lostTimer >= LoseTrackTime || (reached && !sees && !hears))
        {
            _state = State.Return;
            SetLight(false);
        }
    }

    void FollowPathTo(Vector3 target, float speed)
    {
        _repathTimer -= Time.deltaTime;
        if (_path.Count == 0 || _repathTimer <= 0f)
        {
            _path = Pathfinder.FindPath(transform.position, target);
            _pathIndex = _path.Count > 1 ? 1 : 0;
            _repathTimer = 0.4f;
        }

        if (_path.Count == 0 || _pathIndex >= _path.Count)
        {
            MoveToward(target, speed);
            return;
        }

        Vector3 node = _path[_pathIndex];
        MoveToward(node, speed);
        Vector3 d = node - transform.position;
        d.y = 0f;
        if (d.magnitude < 0.25f) _pathIndex++;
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
