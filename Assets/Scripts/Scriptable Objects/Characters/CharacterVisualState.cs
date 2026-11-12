using UnityEngine;


/// <summary>
/// A single visual look for a character: one sprite plus the
/// front/back/side materials that pair with it.
/// </summary>
/// 
[CreateAssetMenu(fileName = "CharacterVisualState", menuName = "Scriptable Objects/CharacterVisualState")]
public class CharacterVisualState : ScriptableObject
{
    [Header("Sprite")]
    [Tooltip("The sprite shown for this state")]
    public Sprite sprite;

    [Header("Materials")]
    [Tooltip("Material for the front face of the SpriteTo3D mesh")]
    public Material frontMaterial;

    [Tooltip("Material for the back face of the SpriteTo3D mesh")]
    public Material backMaterial;

    [Tooltip("Material for the side faces of the SpriteTo3D mesh")]
    public Material sideMaterial;

    /// <summary>
    /// True if all required fields are assigned.
    /// Useful for validation before applying the state.
    /// </summary>
    public bool IsValid =>
        sprite != null &&
        frontMaterial != null &&
        backMaterial != null &&
        sideMaterial != null;
}
