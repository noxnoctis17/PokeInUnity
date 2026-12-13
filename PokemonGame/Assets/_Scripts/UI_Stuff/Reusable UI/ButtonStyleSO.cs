using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu( menuName = "Buttons/New Button Style" )]
public class ButtonStyleSO : ScriptableObject
{
    [Header( "Image" )]
    public bool UseImage = true;
    public Sprite ButtonSprite;

    [Header( "Color Block" )]
    public ColorBlock Colors = new()
    {
        normalColor = Color.white,
        highlightedColor = Color.white,
        pressedColor = Color.white,
        selectedColor = Color.white,
        disabledColor = Color.white,
        colorMultiplier = 1f,
        fadeDuration = 0.1f,
    };

    [Header( "Outline" )]
    public bool UseOutline = true;
    public Color OutlineBaseColor = new( 0.15f, 0.15f, 0.15f, 1f );
    public Color OutlineHighlightedColor = new( 1f, 1f, 1f, 1f );
    public Vector2 OutlineThickness = new( 5f, 5f );

    [Header( "Shadow/Glow" )]
    public bool UseShadow = false;
    public bool UseGlow = false;
    public Color ShadowColor = new( 0f, 0f, 0f, 0.5f );
    public Vector2 ShadowThickness = new( 5f, 5f );
    public Color GlowColor;
    public Vector2 GlowThickness;
}
