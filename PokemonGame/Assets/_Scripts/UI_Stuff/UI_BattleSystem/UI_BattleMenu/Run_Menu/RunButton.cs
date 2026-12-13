using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class RunButton : Button_Basic
{
    private BattleSystem _battleSystem;
    private UI_BattleMenu _battleMenu;

    public void Setup( BattleSystem battleSystem, UI_BattleMenu battleMenu )
    {
        _battleSystem = battleSystem;
        _battleMenu = battleMenu;
    }

    public override void OnSubmit( BaseEventData eventData )
    {
        base.OnSubmit( eventData );
        _battleMenu.PopMenuState();
        _battleSystem.SetRunFromBattleCommand( _battleSystem.UnitInSelectionState );
        // BattleUIActions.OnCommandUsed?.Invoke();
        // BattleUIActions.OnSubMenuClosed?.Invoke();
    }

    public override void OnCancel( BaseEventData eventData )
    {
        base.OnCancel( eventData );
        // BattleUIActions.OnSubMenuClosed?.Invoke();
        _battleMenu.PopMenuState();
    }
}
