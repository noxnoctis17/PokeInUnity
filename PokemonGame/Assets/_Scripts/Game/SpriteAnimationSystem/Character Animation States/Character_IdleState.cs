using System.Collections;
using System.Collections.Generic;
using NoxNoctisDev.StateMachine;
using UnityEngine;

public class Character_IdleState : State<CharacterAnimator>
{
    private CharacterAnimator _animator;
    private SpriteSheet _idleSprites;
    private SpritePerspective _spritePerspective;
    private List<Sprite> _currentAnimSheet;

    public override void EnterState( CharacterAnimator sm )
    {
        _currentAnimSheet = new();
        _animator = sm;
        _idleSprites = _animator.SpriteSheets.Idle;
        _animator.SpriteAnimator.Start();
    }

    public override void UpdateState()
    {
        ChangePerspective();
    }

    public override void ResumeState()
    {
        _animator.SpriteAnimator.Start();
    }

    public override void PauseState()
    {
    }

    public override void ExitState()
    {
    }

    private void ChangePerspective()
    {
        _spritePerspective = _animator.SpritePerspective;

         //--Assigns idle sprites based on facing direction/transform forward
        switch( _spritePerspective )
        {
            case SpritePerspective.Up:
                _currentAnimSheet = _idleSprites.Up;

            break;

            case SpritePerspective.Down:
                _currentAnimSheet = _idleSprites.Down;

            break;

            case SpritePerspective.Left:
                _currentAnimSheet = _idleSprites.Left;

            break;

            case SpritePerspective.Right:
                _currentAnimSheet = _idleSprites.Right;

            break;

            case SpritePerspective.UpLeft:
                _currentAnimSheet = _idleSprites.UpLeft;

            break;

            case SpritePerspective.UpRight:
                _currentAnimSheet = _idleSprites.UpRight;

            break;

            case SpritePerspective.DownLeft:
                _currentAnimSheet = _idleSprites.DownLeft;

            break;

            case SpritePerspective.DownRight:
                _currentAnimSheet = _idleSprites.DownRight;

            break;

        }

        _animator.SetSpriteSheet( _currentAnimSheet );
    }
}
