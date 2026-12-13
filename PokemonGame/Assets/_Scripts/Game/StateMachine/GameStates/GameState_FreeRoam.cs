using UnityEngine;
using NoxNoctisDev.StateMachine;
using UnityEditor;

public class GameState_FreeRoam : State<GameStateController>
{
    public static GameState_FreeRoam Instance { get; private set; }
    private GameStateController _gameStateController;

    private void Awake()
    {
        Instance = this;
    }
    
    public override void EnterState( GameStateController owner )
    {
        _gameStateController = owner;

        if( TimeController.Instance != null )
            TimeController.Instance.OnHandleTimePassage?.Invoke( true );

        var player = FindFirstObjectByType<PlayerReferences>( FindObjectsInactive.Include ).gameObject;
        if( !player.activeInHierarchy )
            player.SetActive( true );

        //--Set Controls
        GlobalReferences.Instance.ControlSchemeManager.EnableCharacterControls();
        GlobalReferences.Instance.ControlSchemeManager.DisableBattleControls();

        //--Set Enum for quick ref
        _gameStateController.ChangeGameStateEnum( GameStateType.FreeRoam );

        Debug.Log( "exploration baaybeee" );
    }

    public override void ResumeState()
    {
        if( TimeController.Instance != null )
            TimeController.Instance.OnHandleTimePassage?.Invoke( true );

        //--Re-enable Controls
        GlobalReferences.Instance.ControlSchemeManager.EnableCharacterControls();

        //--Set Enum for quick ref
        _gameStateController.ChangeGameStateEnum( GameStateType.FreeRoam );
        GameEvents.RaiseGameResumed();
        Debug.Log( "exploration AGAIN baaybeee" );
    }

    public override void PauseState()
    {
        if( TimeController.Instance != null )
            TimeController.Instance.OnHandleTimePassage?.Invoke( false );

        //--Disable Character Controls
        GlobalReferences.Instance.ControlSchemeManager.DisableCharacterControls();
        Debug.Log( "paused exporation babe :c" );
    }

    public override void ExitState()
    {
        if( TimeController.Instance != null )
            TimeController.Instance.OnHandleTimePassage?.Invoke( false );

        //--Disable Character Controls
        GlobalReferences.Instance.ControlSchemeManager.DisableCharacterControls();
        Debug.Log( "no more exporation babe :c" );
    }
}
