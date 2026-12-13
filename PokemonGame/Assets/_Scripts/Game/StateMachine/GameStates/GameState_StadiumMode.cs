using NoxNoctisDev.StateMachine;
using UnityEngine;

public class GameState_StadiumMode : State<GameStateController>
{
    private GameStateController _gameStateController;

    public override void EnterState( GameStateController owner )
    {
        _gameStateController = owner;

        //--Set Controls
        GlobalReferences.Instance.ControlSchemeManager.DisableCharacterControls();
        GlobalReferences.Instance.ControlSchemeManager.DisableBattleControls();
        GlobalReferences.Instance.PlayerInput.UI.Enable();

        //--Set Gamestate Enum
        _gameStateController.ChangeGameStateEnum( GameStateType.StadiumMode );

        Debug.Log( "Entered Stadium Mode" );
    }

    public override void ResumeState()
    {
        GlobalReferences.Instance.ControlSchemeManager.DisableCharacterControls();
        GlobalReferences.Instance.ControlSchemeManager.DisableBattleControls();
        GlobalReferences.Instance.PlayerInput.UI.Enable();
        
        _gameStateController.ChangeGameStateEnum( GameStateType.StadiumMode );
        Debug.Log( "Returned to Stadium Mode" );
    }

    public override void PauseState()
    {
        Debug.Log( "Paused Stadium Mode State" );
    }

    public override void ExitState()
    {
        Debug.Log( "Exited Stadium Mode State" );
    }
}
