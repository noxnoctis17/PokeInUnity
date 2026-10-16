using UnityEngine;
using System;

[CreateAssetMenu(fileName = "PlayerSpritesSO", menuName = "SpriteSheets/PlayerSpritesSO")]
[Serializable]
public class PlayerSpritesSO : CharacterSpritesSO
{
    [SerializeField] private SpriteSheet _battleIdle;
    [SerializeField] private SpriteSheet _throwBall;
    [SerializeField] private SpriteSheet _surf;
    [SerializeField] private SpriteSheet _ledgeJump;

    public SpriteSheet BattleIdle => _battleIdle;
    public SpriteSheet ThrowBall => _throwBall;
    public SpriteSheet Surf => _surf;
    public SpriteSheet LedgeJump => _ledgeJump;
}
