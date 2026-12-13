using UnityEngine;
using NoxNoctisDev.StateMachine;

public class GameState_Battle : State<GameStateController>
{
    private GameStateController _gameStateController;

    public override void EnterState( GameStateController owner )
    {
        _gameStateController = owner;

        //--Disable Player Controls Immediately
        GlobalReferences.Instance.ControlSchemeManager.DisableCharacterControls();
        GlobalReferences.Instance.ControlSchemeManager.EnableBattleControls();

        //--Activate BattleSystem Container
        GlobalReferences.Instance.BattleSystem.Open();

        //--Set Gamestate Enum for quick ref
        _gameStateController.ChangeGameStateEnum( GameStateType.Battle );
        Debug.Log( "GameState_Battle.Enter()" );
    }

    public override void PauseState()
    {
        GlobalReferences.Instance.ControlSchemeManager.DisableBattleControls();
    }

    public override void ResumeState()
    {
        _gameStateController.ChangeGameStateEnum( GameStateType.Battle );
        GlobalReferences.Instance.ControlSchemeManager.EnableBattleControls();
    }

    public override void ExitState()
    {
        GlobalReferences.Instance.BattleSystem.Close();
        GlobalReferences.Instance.ControlSchemeManager.DisableBattleControls();
        Debug.Log( "GameState_Battle.Exit()" );
    }
}
