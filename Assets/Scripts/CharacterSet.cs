using UnityEngine;

/// Asset που κρατά τα μοντέλα και το animation. Φτιάχνεται μία φορά στο Unity:
/// Assets/Resources → Create → Stealth → Character Set (όνομα: CharacterSet).
[CreateAssetMenu(fileName = "CharacterSet", menuName = "Stealth/Character Set")]
public class CharacterSet : ScriptableObject
{
    public GameObject PlayerModel;   // π.χ. Remy.fbx
    public GameObject GuardModel;    // π.χ. Ch14_nonPBR@Idle.fbx (Mousey)
    public AnimationClip WalkClip;   // το clip "mixamo.com" μέσα από Walking.fbx
    public AnimationClip IdleClip;   // το clip "Idle" μέσα από Ch14_nonPBR@Idle.fbx (προαιρετικό)
}
