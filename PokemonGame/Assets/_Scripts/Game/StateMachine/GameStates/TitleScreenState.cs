using System.Collections;
using System.Collections.Generic;
using NoxNoctisDev.StateMachine;
using Unity.VisualScripting;
using UnityEngine;

public class TitleScreenState : State<GameStateController>
{
    private GameStateController gameStateController;
    public static TitleScreenState Instance;
    private UI_TitleScreen _titleScreen;

    private void OnEnable()
    {
        Instance = this;
        _titleScreen = FindFirstObjectByType<UI_TitleScreen>( FindObjectsInactive.Include );
    }

    public override void EnterState( GameStateController owner )
    {
        gameStateController = owner;

        //--Set Controls
        PlayerReferences.Instance.PlayerController.DisableCharacterControls();
        PlayerReferences.Instance.PlayerController.DisableBattleControls();

        //--Disable Player
        PlayerReferences.Instance.gameObject.SetActive( false );

        //--Set Gamestate Enum
        gameStateController.ChangeGameStateEnum( GameStateType.TitleScreenState );
        _titleScreen.gameObject.SetActive( true );

        Debug.Log( "Entered Title Screen" );
    }

    public override void ResumeState()
    {
        gameStateController.ChangeGameStateEnum( GameStateType.TitleScreenState );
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
