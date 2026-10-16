using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;

public class FreeBattleButton : MonoBehaviour, ISelectHandler, IDeselectHandler, ICancelHandler, ISubmitHandler
{
    [SerializeField] private UI_StadiumMenu_FreeBattleState _freeBattleMenu;
    private enum ButtonLayer { BattleType, Participant, TeamSelect1, TeamSelect2, BeginBattle };
    private enum DropdownType { None, BattleType, Player1, Player2 };
    [SerializeField] private ButtonLayer _buttonLayer;
    [SerializeField] private DropdownType _dropdownType;
    [SerializeField] private TMP_Dropdown _dropdown;
    private Button _thisButton;
    
    private void OnEnable()
    {
        if( _dropdown != null )
        {
            _dropdown.value = 0;
            _dropdown.onValueChanged.AddListener( OnDropdownUpdated );
        }
        else
            _thisButton = gameObject.GetComponent<Button>();
    }

    private void OnDisable()
    {
        if( _dropdown != null )
        {
            _dropdown.value = 0;
            _dropdown.onValueChanged.RemoveListener( OnDropdownUpdated );
        }
    }

    public void OnSelect( BaseEventData baseEventData )
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );
    }

    public void OnDeselect( BaseEventData baseEventData )
    {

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

    public void OnSubmit( BaseEventData baseEventData )
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );

        switch( _buttonLayer )
        {
            case ButtonLayer.TeamSelect1:
                _freeBattleMenu.RequestTeamSelect( 1 );
                _freeBattleMenu.SetMemoryButton( _thisButton );
            break;

            case ButtonLayer.TeamSelect2:
                _freeBattleMenu.RequestTeamSelect( 2 );
                _freeBattleMenu.SetMemoryButton( _thisButton );
            break;

            case ButtonLayer.BeginBattle:
                _freeBattleMenu.SetMemoryButton( _thisButton );
                _freeBattleMenu.BeginBattle();
            break;
        }
    }

    public void OnCancel( BaseEventData baseEventData )
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );
        _freeBattleMenu.MainMenu.PopState();
    }
}
