using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using NoxNoctisDev.StateMachine;

public class BattleMenu_BaseState : State<UI_BattleMenu>
{
    private UI_BattleMenu _battleMenu;

    public override void EnterState( UI_BattleMenu owner )
    {
        _battleMenu = owner;
        _battleMenu.PlayerInput.UIBattle.ReturnToPreviousUnit.performed += OnReturnToPreviousUnit;

        //--Select Initial Button
        _battleMenu.LastButton.Select();
    }

    public override void PauseState()
    {
        _battleMenu.PlayerInput.UIBattle.ReturnToPreviousUnit.performed -= OnReturnToPreviousUnit;
        
        //--Disable Menu Buttons
        _battleMenu.DisableMenuButtons();
    }

    public override void ResumeState()
    {
        _battleMenu.PlayerInput.UIBattle.ReturnToPreviousUnit.performed += OnReturnToPreviousUnit;
        
        //--Enable Menu Buttons
        _battleMenu.EnableMenuButtons();

        //--Select Last Button
        _battleMenu.LastButton.Select();
    }

    public override void ExitState()
    {
        _battleMenu.PlayerInput.UIBattle.ReturnToPreviousUnit.performed -= OnReturnToPreviousUnit;
        
        //--Disable Menu Buttons
        _battleMenu.DisableMenuButtons();
    }

    private void OnReturnToPreviousUnit( InputAction.CallbackContext context )
    {
        var bs = _battleMenu.BattleSystem;
        if( bs.BattleType != BattleType.PvP_Doubles && bs.BattleType != BattleType.TrainerDoubles )
            return;

        if( bs.UnitInSelectionIndex <= 0 )
            return;

        bs.ReturnToPreviousUnitInSelection();
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );
    }
}
