using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// Παίζει Humanoid animations (περπάτημα + idle) πάνω σε ένα μοντέλο, χωρίς Animator Controller.
/// Αν δεν υπάρχει idle clip, ο χαρακτήρας παγώνει στην αρχική πόζα όταν σταματά.
public class CharacterVisual : MonoBehaviour
{
    PlayableGraph _graph;
    AnimationMixerPlayable _mixer;
    AnimationClipPlayable _walk, _idle;
    AnimationClip _walkClip, _idleClip;
    bool _ready, _hasIdle, _moving;
    float _walkSpeed = 1f;
    float _blend;   // 0 = idle, 1 = περπάτημα

    public static CharacterVisual Attach(GameObject modelPrefab, Transform parent, Vector3 localPos,
                                         AnimationClip walkClip, AnimationClip idleClip = null)
    {
        var model = Instantiate(modelPrefab, parent);
        model.transform.localPosition = localPos;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        foreach (var c in model.GetComponentsInChildren<Collider>())
            Destroy(c);

        var visual = model.AddComponent<CharacterVisual>();
        visual.Setup(walkClip, idleClip);
        return visual;
    }

    void Setup(AnimationClip walkClip, AnimationClip idleClip)
    {
        var animator = GetComponentInChildren<Animator>();
        if (animator == null || walkClip == null)
        {
            Debug.LogWarning("CharacterVisual: το μοντέλο δεν έχει Animator ή λείπει το animation clip.");
            return;
        }
        if (animator.avatar == null || !animator.avatar.isHuman)
            Debug.LogWarning("CharacterVisual: το μοντέλο δεν είναι Humanoid, το animation μπορεί να μην παίξει.");

        animator.applyRootMotion = false;
        _walkClip = walkClip;
        _idleClip = idleClip;
        _hasIdle = idleClip != null;

        _graph = PlayableGraph.Create("CharacterAnim");
        _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        var output = AnimationPlayableOutput.Create(_graph, "Anim", animator);

        _mixer = AnimationMixerPlayable.Create(_graph, _hasIdle ? 2 : 1);
        _walk = AnimationClipPlayable.Create(_graph, walkClip);
        _graph.Connect(_walk, 0, _mixer, 0);
        if (_hasIdle)
        {
            _idle = AnimationClipPlayable.Create(_graph, idleClip);
            _graph.Connect(_idle, 0, _mixer, 1);
            _idle.SetSpeed(1.0);
        }

        _walk.SetSpeed(0.0);
        _mixer.SetInputWeight(0, _hasIdle ? 0f : 1f);
        if (_hasIdle) _mixer.SetInputWeight(1, 1f);

        output.SetSourcePlayable(_mixer);
        _graph.Play();
        _ready = true;
    }

    /// speedMultiplier: πόσο γρήγορα παίζει το περπάτημα (1 = κανονική ταχύτητα clip).
    public void SetMoving(bool moving, float speedMultiplier)
    {
        _moving = moving;
        _walkSpeed = speedMultiplier;
    }

    void Update()
    {
        if (!_ready) return;

        if (_hasIdle)
        {
            // Ομαλή μετάβαση ανάμεσα σε idle και περπάτημα
            _blend = Mathf.MoveTowards(_blend, _moving ? 1f : 0f, Time.deltaTime * 6f);
            _mixer.SetInputWeight(0, _blend);
            _mixer.SetInputWeight(1, 1f - _blend);
            _walk.SetSpeed(_walkSpeed);
            Loop(_idle, _idleClip);
        }
        else
        {
            _walk.SetSpeed(_moving ? _walkSpeed : 0.0);
            if (!_moving) _walk.SetTime(0.0);
        }

        Loop(_walk, _walkClip);
    }

    static void Loop(AnimationClipPlayable playable, AnimationClip clip)
    {
        double length = clip.length;
        if (length > 0.0 && playable.GetTime() >= length)
            playable.SetTime(playable.GetTime() % length);
    }

    void OnDestroy()
    {
        if (_graph.IsValid()) _graph.Destroy();
    }
}
