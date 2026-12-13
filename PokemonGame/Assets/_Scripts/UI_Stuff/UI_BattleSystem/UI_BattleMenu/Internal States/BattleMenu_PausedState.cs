using NoxNoctisDev.StateMachine;
using UnityEngine;

public class BattleMenu_PausedState : State<UI_BattleMenu>
{
    private UI_BattleMenu _battleMenu;

    public override void EnterState( UI_BattleMenu owner )
    {
        // Debug.Log( "Entering BattleMenu_PausedState" );
        _battleMenu = owner;

        //--Disable Menu Buttons
        _battleMenu.DisableMenuButtons();
    }

    public override void ExitState()
    {

    }
}
