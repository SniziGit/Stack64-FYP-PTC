using UnityEngine;

/// <summary>
/// A character's full set of visual states.
/// Holds references to CharacterVisualState assets - no sprites
/// or materials of its own.
/// </summary>
[CreateAssetMenu(fileName = "CharacterVisualProfile", menuName = "Scriptable Objects/CharacterVisualProfile")]
public class CharacterVisualProfile : ScriptableObject
{
    [Header("States")]
    [Tooltip("Default look when the character is standing still")]
    public CharacterVisualState idle;

    [Tooltip("Look used while the character is walking")]
    public CharacterVisualState walk;

    [Tooltip("Look used while the character is sitting (optional)")]
    public CharacterVisualState sitting;

    /// <summary>
    /// Returns the best available state for the given movement state.
    /// Falls back to idle if walk is not assigned.
    /// </summary>
    public CharacterVisualState GetState(bool isWalking)
    {
        if (isWalking && walk != null)
            return walk;

        return idle;
    }
}
