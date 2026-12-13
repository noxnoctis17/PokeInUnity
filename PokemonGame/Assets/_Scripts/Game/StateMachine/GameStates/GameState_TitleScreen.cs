using System.Collections;
using System.Collections.Generic;
using NoxNoctisDev.StateMachine;
using Unity.VisualScripting;
using UnityEngine;

public class GameState_TitleScreen : State<GameStateController>
{
    private GameStateController _gameStateController;
    public static GameState_TitleScreen Instance;
    private UI_TitleScreen _titleScreen;

    private void OnEnable()
    {
        Instance = this;
        _titleScreen = FindFirstObjectByType<UI_TitleScreen>( FindObjectsInactive.Include );
    }

    public override void EnterState( GameStateController owner )
    {
        _gameStateController = owner;

        //--Set Controls
        GlobalReferences.Instance.ControlSchemeManager.SetMenuNavigationControls();
        GlobalReferences.Instance.ControlSchemeManager.DisableBattleControls();

        //--Disable Player
        // PlayerReferences.Instance.gameObject.SetActive( false );

        //--Set Gamestate Enum
        _gameStateController.ChangeGameStateEnum( GameStateType.TitleScreen );
        _titleScreen.gameObject.SetActive( true );

        Debug.Log( "Entered Title Screen" );
    }

    public override void ResumeState()
    {
        _gameStateController.ChangeGameStateEnum( GameStateType.TitleScreen );
        GlobalReferences.Instance.ControlSchemeManager.SetMenuNavigationControls();
        GlobalReferences.Instance.ControlSchemeManager.DisableBattleControls();
        Debug.Log( "Returned to Title Screen" );
    }

    public override void PauseState()
    {
        Debug.Log( "Paused Title Screen State" );
    }

    public override void ExitState()
    {
        Debug.Log( "Exited Title Screen State" );
    }
}
