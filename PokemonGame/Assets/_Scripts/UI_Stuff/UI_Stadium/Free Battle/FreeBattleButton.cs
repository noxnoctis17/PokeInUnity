using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;
using System.Collections.Generic;
using TMPro;

public class Button_FreeBattle : Button_Basic
{
    [SerializeField] private UI_StadiumMenu_FreeBattleState _freeBattleMenu;
    private enum ButtonLayer { BattleType, Participant, TeamSelect1, TeamSelect2, BeginBattle };
    private enum DropdownType { None, BattleType, Player1, Player2 };
    [SerializeField] private ButtonLayer _buttonLayer;
    [SerializeField] private DropdownType _dropdownType;
    [SerializeField] private TMP_Dropdown _dropdown;
    
    private void OnEnable()
    {
        if( _dropdown != null )
        {
            _dropdown.value = 0;
            _dropdown.onValueChanged.AddListener( OnDropdownUpdated );
        }
    }

    private void OnDisable()
    {
        if( _dropdown != null )
        {
            // _dropdown.value = 0;
            _dropdown.onValueChanged.RemoveListener( OnDropdownUpdated );
        }
    }

    public override void OnSelect( BaseEventData baseEventData )
    {
        if( _dropdownType != DropdownType.None )
            return;

        base.OnSelect( baseEventData );
    }

    public override void OnDeselect( BaseEventData baseEventData )
    {
        if( _dropdownType != DropdownType.None )
            return;

        base.OnDeselect( baseEventData );
    }

    public override void OnPointerEnter( PointerEventData eventData )
    {
        if( _dropdownType != DropdownType.None )
            return;
            
        ThisButton.Select();
    }

    private void OnDropdownUpdated( int value )
    {
        switch( _dropdownType )
        {
            case DropdownType.BattleType:   _freeBattleMenu.SetBattleType( (StadiumBattleType)value );  break;
            case DropdownType.Player1:      _freeBattleMenu.SetPlayerOne( (StadiumParticipants)value ); break;
            case DropdownType.Player2:      _freeBattleMenu.SetPlayerTwo( (StadiumParticipants)value ); break;
        }

        _freeBattleMenu.OnBattleSettingChanged?.Invoke();
    }

    public override void OnSubmit( BaseEventData baseEventData )
    {
        base.OnSubmit( baseEventData );

        switch( _buttonLayer )
        {
            case ButtonLayer.TeamSelect1:
                _freeBattleMenu.RequestTeamSelect( 1 );
                _freeBattleMenu.SetMemoryButton( ThisButton );
            break;

            case ButtonLayer.TeamSelect2:
                _freeBattleMenu.RequestTeamSelect( 2 );
                _freeBattleMenu.SetMemoryButton( ThisButton );
            break;

            case ButtonLayer.BeginBattle:
                _freeBattleMenu.SetMemoryButton( ThisButton );
                _freeBattleMenu.BeginBattle();
            break;
        }
    }

    public override void OnCancel( BaseEventData baseEventData )
    {
        base.OnCancel( baseEventData );
        _freeBattleMenu.MainMenu.PopState();
    }
}
