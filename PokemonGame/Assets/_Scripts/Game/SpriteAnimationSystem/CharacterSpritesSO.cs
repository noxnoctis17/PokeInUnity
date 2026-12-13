using UnityEngine;
using System;

[CreateAssetMenu(fileName = "CharacterSpritesSO", menuName = "SpriteSheets/CharacterSpritesSO")]
[Serializable]
public class CharacterSpritesSO : ScriptableObject
{
    [SerializeField] private string _characterName;
    [SerializeField] private PortraitSheet _portrait;
    [SerializeField] private SpriteSheet _idle;
    [SerializeField] private SpriteSheet _idleBreak;
    [SerializeField] private SpriteSheet _walk;
    [SerializeField] private SpriteSheet _run;

    public string CharacterName => _characterName;
    public PortraitSheet Portrait => _portrait;
    public SpriteSheet Idle => _idle;
    public SpriteSheet IdleBreak => _idleBreak;
    public SpriteSheet Walk => _walk;
    public SpriteSheet Run => _run;
}
