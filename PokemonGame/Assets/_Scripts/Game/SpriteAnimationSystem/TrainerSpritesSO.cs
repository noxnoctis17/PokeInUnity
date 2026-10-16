using UnityEngine;
using System;

[CreateAssetMenu(fileName = "TrainerSpritesSO", menuName = "SpriteSheets/TrainerSpritesSO")]
[Serializable]
public class TrainerSpritesSO : CharacterSpritesSO
{
    [SerializeField] private SpriteSheet _battleIdle;
    [SerializeField] private SpriteSheet _throwBall;

    public SpriteSheet BattleIdle => _battleIdle;
    public SpriteSheet ThrowBall => _throwBall;
}
