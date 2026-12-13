using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;
using System.Collections.Generic;

[RequireComponent(typeof(Button))]
public class StadiumMainMenuButton : Button_Basic 
{
    [SerializeField] private StadiumMenuStates _menuState;
    private UI_StadiumMainMenu _mainMenu;

    public void Setup( UI_StadiumMainMenu mainMenu )
    {
        _mainMenu = mainMenu;
        // ThisButton = GetComponent<Button>();
    }

    public override void OnSelect( BaseEventData baseEventData )
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );
    }

    public override void OnPointerClick( PointerEventData eventData )
    {
        base.OnPointerClick( eventData );
    }

    public override void OnSubmit( BaseEventData baseEventData )
    {
        _mainMenu.OnMainMenuButtonPressed?.Invoke( ThisButton );
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );

        if( _menuState == StadiumMenuStates.Base )
            Debug.LogWarning( $"We ain't ready yet, boss!" );
        else
            _mainMenu.PushState( _menuState );
    }

    public override void OnCancel( BaseEventData baseEventData )
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );
    }
    
}
