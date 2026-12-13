using UnityEngine;
using NoxNoctisDev.StateMachine;

public class GameState_Dialogue : State<GameStateController>
{
    public static GameState_Dialogue Instance { get; private set; }
    private GameStateController _gameStateController;

    private void Awake()
    {
        Instance = this;
    }

    public override void EnterState( GameStateController owner )
    {
        // Debug.Log( "Dialogue State Enter()" );
        _gameStateController = owner;

        //--Set Controls
        GlobalReferences.Instance.ControlSchemeManager.EnableUI();
        _gameStateController.ChangeGameStateEnum( GameStateType.Dialogue );
        GameEvents.RaiseDialogueStateEntered();
    }

    public override void ExitState()
    {
        // Debug.Log( "Dialogue State Exit()" );
        GameEvents.RaiseDialogueStateExited();
        GlobalReferences.Instance.ControlSchemeManager.DisableUI();
    }
}
