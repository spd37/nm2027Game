using UnityEngine;
using UnityEngine.InputSystem;

/// Κίνηση με WASD / βελάκια, Shift = τρέξιμο (ξοδεύει stamina, και κάνει θόρυβο).
[RequireComponent(typeof(CharacterController))]
public class SimplePlayer : MonoBehaviour
{
    public float WalkSpeed = 6f;
    public float RunSpeed = 10f;
    public float MaxHealth = 100f;
    public float MaxStamina = 100f;

    public float Health { get; private set; }
    public float Stamina { get; private set; }
    public bool IsRunning { get; private set; }
    public bool IsMoving { get; private set; }
    public float Noise { get; private set; }   // 0 = ησυχία, ~0.4 = περπάτημα, 1 = τρέξιμο
    public CharacterVisual Visual;   // προαιρετικό μοντέλο με animation

    CharacterController _cc;
    float _vy;

    void Awake()
    {
        _cc = GetComponent<CharacterController>();
        Health = MaxHealth;
        Stamina = MaxStamina;
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        float x = 0f, z = 0f;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) z += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) z -= 1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;

        Vector3 dir = new Vector3(x, 0f, z).normalized;
        bool moving = dir.sqrMagnitude > 0.01f;
        IsMoving = moving;

        IsRunning = moving && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed) && Stamina > 0f;
        if (IsRunning) Stamina = Mathf.Max(0f, Stamina - 35f * Time.deltaTime);
        else Stamina = Mathf.Min(MaxStamina, Stamina + 20f * Time.deltaTime);

        // Θόρυβος: ανεβαίνει γρήγορα, πέφτει πιο αργά (σαν VU meter)
        float noiseTarget = IsRunning ? 1f : (moving ? 0.4f : 0f);
        Noise = Mathf.MoveTowards(Noise, noiseTarget, (noiseTarget > Noise ? 4f : 1.5f) * Time.deltaTime);

        _vy = _cc.isGrounded ? -1f : _vy - 20f * Time.deltaTime;

        Vector3 move = dir * (IsRunning ? RunSpeed : WalkSpeed);
        move.y = _vy;
        _cc.Move(move * Time.deltaTime);

        if (Visual != null) Visual.SetMoving(moving, IsRunning ? 4f : 2.5f);

        if (moving)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 15f * Time.deltaTime);
    }

    public void Damage(float amount)
    {
        Health = Mathf.Max(0f, Health - amount);
    }
}
