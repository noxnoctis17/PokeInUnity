using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using NoxNoctisDev.StateMachine;
using UnityEngine;

public enum FacingDirection { Up, Down, Left, Right, UpLeft, UpRight, DownLeft, DownRight, }
public enum SpritePerspective { Up, Down, Left, Right, UpLeft, UpRight, DownLeft, DownRight, }

public class CharacterAnimator : MonoBehaviour
{
    //==[STATE MACHINE]==
    public StateStackMachine<CharacterAnimator> StateMachine;

    //==[STATES]==
    [SerializeField] private Character_IdleState _idleState; //--Use direct reference to the specific state script instead of the generic State<> class!
    [SerializeField] private Character_WalkingState _walkingState; //--Use direct reference to the specific state script instead of the generic State<> class!
    [SerializeField] private Character_RunningState _runningState; //--Use direct reference to the specific state script instead of the generic State<> class!
    [SerializeField] private Character_LedgeHopState _ledgeHopState; //--Use direct reference to the specific state script instead of the generic State<> class!

    //==[REFERENCES]==
    private SpriteRenderer _spriteRenderer;
    public SpriteAnimator SpriteAnimator { get; private set; }
    private Transform _camera;
    [SerializeField] private Transform _parentTransform;
    [SerializeField] private CharacterSpritesSO _spriteSheets;
    private List<Sprite> _currentAnimSheet;
    private List<Sprite> _defaultAnimSheet;
    public CharacterSpritesSO SpriteSheets => _spriteSheets;

    //==[ANIMATOR PARAMETERS]==
    public float MoveX { get; set; }
    public float MoveY { get; set; }
    public bool IsWalking { get; set; }
    public bool IsRunning { get; set; } //--Implement running lol
    public SpritePerspective SpritePerspective { get; private set; }
    public Action<SpritePerspective> OnSpritePerspectiveChanged;
    public FacingDirection FacingDirection { get; private set; }
    private const float _rotationStep = 22.5f;

    private void Start()
    {
        Init();
    }

    private void Update()
    {
        DetectWalking();
        StateMachine.Update();
        SpriteAnimator.HandleUpdate();
        SetSpritePerspective();
        Billboard();
    }

    public void Setup( CharacterSpritesSO spriteSheets )
    {
        _spriteSheets = spriteSheets;
    }

    private void Init()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        SpriteAnimator = new SpriteAnimator( _spriteRenderer );
        _camera = PlayerReferences.MainCameraTransform;

        StateMachine = new( this );
        StateMachine.Push( _idleState );

        _defaultAnimSheet = _spriteSheets.Idle.Down;
    }

    private void Billboard()
    {
        transform.forward = _camera.forward;
    }

    private void AssignAnimations( List<Sprite> animation )
    {
        if( animation.Count > 0 )
            SpriteAnimator.AnimationFrames = animation;
        else
            SpriteAnimator.AnimationFrames = _defaultAnimSheet;
    }

    //--Somehow this Just Worked™
    private void SetSpritePerspective()
    {
        //--Sets facing direction based on the player transform forward
        var projection = Vector3.ProjectOnPlane( _camera.transform.forward, _parentTransform.up );
        var angle = Vector3.SignedAngle( projection, _parentTransform.forward, _parentTransform.up );
        var absAngle = Mathf.Abs( angle );

        if( absAngle <= _rotationStep )
            SpritePerspective = SpritePerspective.Up;
        else if( absAngle <= _rotationStep * 3 )
            SpritePerspective = Mathf.Sign( angle ) < 0 ? SpritePerspective.UpLeft     : SpritePerspective = SpritePerspective.UpRight;
        else if( absAngle <= _rotationStep * 5 )
            SpritePerspective = Mathf.Sign( angle ) < 0 ? SpritePerspective.Left       : SpritePerspective = SpritePerspective.Right;
        else if( absAngle <= _rotationStep * 7 )
            SpritePerspective = Mathf.Sign( angle ) < 0 ? SpritePerspective.DownLeft   : SpritePerspective = SpritePerspective.DownRight;
        else
            SpritePerspective = SpritePerspective.Down;

        // OnSpritePerspectiveChanged?.Invoke( SpritePerspective );
    }

    //--This is to set the shadow facing direction based on the character's forward angle. i don't know math tho lol
    private void GetCharacterForwardDirection()
    {
        var absAngle = Mathf.Abs( _parentTransform.forward.y );

        if( absAngle > _rotationStep )
            FacingDirection = FacingDirection.Up;
        else if( absAngle <= _rotationStep * 3 )
            FacingDirection = Mathf.Sign( absAngle ) < 0 ? FacingDirection.UpLeft      : FacingDirection = FacingDirection.UpRight;
        else if( absAngle <= _rotationStep * 5 )
            FacingDirection = Mathf.Sign( absAngle ) < 0 ? FacingDirection.Left        : FacingDirection = FacingDirection.Right;
        else if( absAngle <= _rotationStep * 7 )
            FacingDirection = Mathf.Sign( absAngle ) < 0 ? FacingDirection.DownLeft    : FacingDirection = FacingDirection.DownRight;
    }

    private void DetectWalking()
    {
        if( StateMachine.CurrentState == _walkingState )
            return;

        if( MoveY != 0 || MoveX != 0 )
            StateMachine.Push( _walkingState );
    }

    public void SetSpriteSheet( List<Sprite> sprites )
    {
        _currentAnimSheet = sprites;

        AssignAnimations( _currentAnimSheet );
    }

    //=======================================================================================
    //===========================[ ANIMATIONS & THINGS ]=====================================
    //=======================================================================================

    public IEnumerator JumpToBattlePosition( Transform player, Transform battlePosition ){
        yield return player.DOJump( battlePosition.position, 1, 1, 0.5f ).WaitForCompletion();
    }

    public IEnumerator JumpFromLedge( Transform player, Vector3 destination ){
        Debug.Log( $"JumpFromLedge()" );
        StateMachine.Push( _ledgeHopState );

        yield return SpriteAnimator.PauseAtFrameUntil( 2, 0.05f );
        AudioController.Instance.PlaySFX( SoundEffect.LedgeHop );

        yield return SpriteAnimator.PauseAtFrame( 3 );
        yield return player.DOJump( destination, 0.75f, 1, 0.35f ).WaitForCompletion();

        SpriteAnimator.UnpauseAnimator();
        yield return SpriteAnimator.PauseAtFrameUntil( 4, 0.05f );

        SpriteAnimator.UnpauseAnimator();
        StateMachine.Pop();
    }

    #if UNITY_EDITOR
    private void OnGUI(){
        if( !StateMachineDisplays.Show_PlayerAnimatorStack )
            return; 

        var style = new GUIStyle();
        style.font = Resources.Load<Font>( "Fonts/Gotham Bold Outlined" );
        style.fontSize = 30;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.white;
        style.richText = true;

        GUILayout.BeginArea( new Rect( 0, 0, 600, 500 ) );
        GUILayout.Label( "CHARACTER ANIMATOR STATE", style );
        foreach( var state in StateMachine.StateStack ){
            GUILayout.Label( state.GetType().ToString(), style );
        }
        GUILayout.EndArea();
    }
#endif

}
