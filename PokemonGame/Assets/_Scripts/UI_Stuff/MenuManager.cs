using NoxNoctisDev.StateMachine;
using UnityEngine;

public class MenuManager : MonoBehaviour
{
    public StateStackMachine<MenuManager> StateMachine { get; private set; }
    public State<MenuManager> CurrentState => StateMachine.CurrentState;

    [Header( "Menu Root States" )]
    [SerializeField] private UI_PauseMenu _pauseMenu;
    [SerializeField] private UI_BattleMenu _battleMenu;

    //--Should be initialized by our single entry point!
    public void Initialize()
    {
        StateMachine = new( this );
        _pauseMenu.Initialize();
    }
    
    public void Push( State<MenuManager> state )
    {
        StateMachine.Push( state );
    }

    public void Pop()
    {
        if( CurrentState != null )
            StateMachine.Pop();
    }

    public void EnterPauseMenuTree()
    {
        Push( _pauseMenu );
    }

    public void EnterBattleMenuTree()
    {
        Push( _battleMenu );
    }
    
    public BattleSystem RequestBattleSystem()
    {
        return _battleMenu.BattleSystem;
    }

#if UNITY_EDITOR
    private void OnGUI()
    {
        if( !StateMachineDisplays.Show_MenuManagerStateStack )
            return;

        var style = new GUIStyle();
        style.font = Resources.Load<Font>( "Fonts/Nunito-Bold" );
        style.fontSize = 30;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.white;
        style.richText = true;

        GUILayout.BeginArea( new Rect( 250, 0, 600, 500 ) );
        GUILayout.Label( "MenuManager StateStack", style );

        foreach( var state in StateMachine.StateStack )
            GUILayout.Label( state.GetType().ToString(), style );

        GUILayout.EndArea();
    }
#endif
}
