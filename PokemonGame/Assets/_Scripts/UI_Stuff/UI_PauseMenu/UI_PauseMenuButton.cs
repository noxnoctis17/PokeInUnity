using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using NoxNoctisDev.StateMachine;
using UnityEngine.InputSystem;

public class UI_PauseMenuButton : Button_Basic
{
    private UI_PauseMenu _pauseMenu;
    [SerializeField] private State<MenuManager> _pauseMenuState;

    public void Setup( UI_PauseMenu pauseMenu )
    {
        _pauseMenu = pauseMenu;
    }

    public override void OnSubmit( BaseEventData eventData )
    {
        base.OnSubmit( eventData );
        _pauseMenu.OnButtonSubmitted?.Invoke( this );

        if( _pauseMenuState != null )
            _pauseMenu.MenuManager.Push( _pauseMenuState );
    }

    public override void OnCancel( BaseEventData eventData )
    {
        base.OnCancel( eventData );
        _pauseMenu.Close();
    }
}
