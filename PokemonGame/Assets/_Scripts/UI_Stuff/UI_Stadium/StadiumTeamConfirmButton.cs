using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;
using System.Collections.Generic;

public class StadiumTeamConfirmButton : MonoBehaviour, ISelectHandler, IDeselectHandler, ICancelHandler, ISubmitHandler
{
    private enum ConfirmFunction { Confirm, Inspect, Back };
    [SerializeField] private ConfirmFunction _function;
    [SerializeField] private UI_StadiumTeamSelect _teamSelect;

    public void OnSelect( BaseEventData baseEventData )
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );
    }

    public void OnDeselect( BaseEventData baseEventData )
    {

    }

    public void OnSubmit( BaseEventData baseEventData )
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );

        switch( _function )
        {
            case ConfirmFunction.Confirm: _teamSelect.OnConfirmTeamSubmitted?.Invoke(); break;
            case ConfirmFunction.Inspect: _teamSelect.OnInspectTeamSubmitted?.Invoke(); break;
            case ConfirmFunction.Back: _teamSelect.OnBackOrCancelSubmitted?.Invoke(); break;
        }
    }

    public void OnCancel( BaseEventData baseEventData )
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );
        //--this has to pop the team select state!
        //--should be the same code as the back button!
        _teamSelect.OnBackOrCancelSubmitted?.Invoke();
    }
}
