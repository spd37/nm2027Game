using UnityEngine;

/// Φρουρός: περιπολεί ανάμεσα σε σημεία, "βλέπει" (κώνος + ακτίνα) και "ακούει" (αν τρέχεις κοντά).
public class Guard : MonoBehaviour
{
    public float Speed = 3f;
    public float ViewRange = 9f;
    public float ViewAngle = 70f;      // συνολική γωνία όρασης
    public float HearRadius = 4f;      // ακοή: ακούει μόνο αν ο παίκτης τρέχει
    public float DamagePerSecond = 20f;

    Vector3[] _waypoints;
    SimplePlayer _player;
    int _target;

    public bool SeesPlayer { get; private set; }

    public void Init(Vector3[] waypoints, float speed, SimplePlayer player)
    {
        _waypoints = waypoints;
        Speed = speed;
        _player = player;

        // Φωτεινός κώνος για να φαίνεται τι βλέπει ο φρουρός
        var lightGo = new GameObject("Vision");
        lightGo.transform.SetParent(transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 1.1f, 0f);
        var l = lightGo.AddComponent<Light>();
        l.type = LightType.Spot;
        l.range = ViewRange;
        l.spotAngle = ViewAngle;
        l.color = new Color(1f, 0.35f, 0.3f);
        l.intensity = 10f;
        l.shadows = LightShadows.None;
    }

    void Update()
    {
        if (_waypoints == null || _player == null) return;
        Patrol();
        LookAndListen();
    }

    void Patrol()
    {
        Vector3 target = _waypoints[_target];
        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 6f * Time.deltaTime);

        transform.position = Vector3.MoveTowards(transform.position, target, Speed * Time.deltaTime);
        if ((transform.position - target).sqrMagnitude < 0.05f)
            _target = (_target + 1) % _waypoints.Length;
    }

    void LookAndListen()
    {
        Vector3 eye = transform.position + Vector3.up * 1.1f;
        Vector3 toPlayer = _player.transform.position - eye;
        float dist = toPlayer.magnitude;

        bool sees = false;
        if (dist <= ViewRange && Vector3.Angle(transform.forward, toPlayer) <= ViewAngle * 0.5f)
        {
            // Αν υπάρχει τοίχος ανάμεσα, η ακτίνα δεν θα χτυπήσει τον παίκτη
            if (Physics.Raycast(eye, toPlayer.normalized, out RaycastHit hit, ViewRange))
                sees = hit.collider.GetComponent<SimplePlayer>() != null;
        }

        bool hears = _player.IsRunning && dist <= HearRadius;

        SeesPlayer = sees || hears;
        if (SeesPlayer)
            _player.Damage(DamagePerSecond * Time.deltaTime);
    }
}
