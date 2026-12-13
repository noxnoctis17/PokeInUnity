using System.Collections;
using NoxNoctisDev.StateMachine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UI_RunMenu : State<MenuManager>
{
    public MenuManager MenuManager { get; private set; }
    [SerializeField] BattleSystem _battleSystem;
    [SerializeField] private UI_BattleMenu _battleMenu;
    [SerializeField] private RunButton _confirmEscape;

    public override void EnterState( MenuManager menuManager )
    {
        gameObject.SetActive( true );
        Debug.Log( "EnterState: " + this );

        MenuManager = menuManager;
        
        _confirmEscape.Setup( _battleSystem, _battleMenu );
        _confirmEscape.Select();
    }

    public override void ExitState()
    {
        // BattleUIActions.OnSubMenuClosed?.Invoke();
        gameObject.SetActive( false );
    }

    public void OnBack()
    {
        _battleMenu.PopMenuState();
    }
}
