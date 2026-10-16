using System.Collections;
using System.Collections.Generic;
using NoxNoctisDev.StateMachine;
using UnityEngine;

public class Character_WalkingState : State<CharacterAnimator>
{
    private CharacterAnimator _animator;
    private SpriteSheet _walkSprites;
    private List<Sprite> _currentAnimSheet;

    public override void EnterState( CharacterAnimator sm )
    {
        _currentAnimSheet = new();
        _animator = sm;
        _walkSprites = _animator.SpriteSheets.Walk;
        _animator.IsWalking = true;
        _animator.SpriteAnimator.Start();
    }

    public override void UpdateState(){
        MonitorWalking();
    }

    public override void ResumeState(){
        _animator.IsWalking = true;
    }

    public override void PauseState(){
        _animator.IsWalking = false;
    }

    public override void ExitState(){
        _animator.IsWalking = false;
    }

    private void MonitorWalking(){
        //--Vertical--
        //--Up
        if( _animator.MoveY > 0f && _animator.MoveX == 0f )
            _currentAnimSheet = _walkSprites.Up;
        //--Down
        else if( _animator.MoveY < 0f && _animator.MoveX == 0f )
            _currentAnimSheet = _walkSprites.Down;
        
        //--Horizontal--
        //--Left
        if( _animator.MoveX < 0f && _animator.MoveY == 0f )
            _currentAnimSheet = _walkSprites.Left;
        //--Right
        else if ( _animator.MoveX > 0f && _animator.MoveY == 0f )
            _currentAnimSheet = _walkSprites.Right;

        //--Diagonals--
        //--Up Left
        if( _animator.MoveY >= 0.05f && _animator.MoveX <= -0.05f )
            _currentAnimSheet = _walkSprites.UpLeft;
        //--Up Right
        else if( _animator.MoveY >= 0.05f && _animator.MoveX >= 0.05f )
            _currentAnimSheet = _walkSprites.UpRight;
        //--Down Left
        else if( _animator.MoveY <= -0.05f && _animator.MoveX <= -0.05f )
            _currentAnimSheet = _walkSprites.DownLeft;
        //--Down Right
        else if( _animator.MoveY <= -0.05f && _animator.MoveX >= 0.05f )
            _currentAnimSheet = _walkSprites.DownRight;
        //--We're Idle!
        else if( _animator.MoveY == 0 && _animator.MoveX == 0 ){
            _animator.StateMachine.Pop();
        }

        _animator.SetSpriteSheet( _currentAnimSheet );
    }
}
