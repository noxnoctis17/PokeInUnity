using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;
using System.Collections.Generic;

[RequireComponent(typeof(Button))]
public class StadiumMainMenuButton : MonoBehaviour, ISelectHandler, IDeselectHandler, ICancelHandler, ISubmitHandler
{
    [SerializeField] private StadiumMenuStates _menuState;
    private UI_StadiumMainMenu _mainMenu;
    private Button _thisButton;

    public void Setup( UI_StadiumMainMenu mainMenu )
    {
        _mainMenu = mainMenu;
        _thisButton = GetComponent<Button>();
    }

    public void OnSelect( BaseEventData baseEventData )
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );
    }

    public void OnDeselect( BaseEventData baseEventData )
    {

    }

    public void OnSubmit( BaseEventData baseEventData )
    {
        _mainMenu.OnMainMenuButtonPressed?.Invoke( _thisButton );
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );

        if( _menuState == StadiumMenuStates.Base )
            Debug.LogWarning( $"We ain't ready yet, boss!" );
        else
            _mainMenu.PushState( _menuState );
    }

    public void OnCancel( BaseEventData baseEventData )
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );
    }
    
}
