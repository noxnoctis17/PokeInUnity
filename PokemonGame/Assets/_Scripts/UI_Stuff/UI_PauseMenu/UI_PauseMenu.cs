using System.Collections;
using NoxNoctisDev.StateMachine;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System;
using EasyButtons.Editor;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class UI_PauseMenu : State<MenuManager>
{
    public MenuManager MenuManager { get; private set; }
    private bool _initialized;
    [SerializeField] private UI_PauseMenuButton[] _buttons;
    [SerializeField] private Button_Basic _closeButton;
    [Header( "Sub Menu States" )]
    [SerializeField] private UI_PokemonScreen _partyScreen;
    [SerializeField] private UI_BagScreen _bagScreen;
    private Vector3 _defaultScale;
    public Button_Basic LastButton { get; private set; }
    public Action<Button_Basic> OnButtonSubmitted;

    public void Initialize()
    {
        if( _initialized )
            return;

        _defaultScale = transform.localScale;
        ScaleOut();

        SetupButtons();

        _initialized = true;
    }

    public override void EnterState( MenuManager menuManager )
    {
        MenuManager = menuManager;

        //--Events
        OnButtonSubmitted += SetMemoryButton;
        GlobalReferences.Instance.PlayerInput.UI.Navigate.performed += SelectLastOnEmptyNavigate;
        GlobalReferences.Instance.PlayerInput.UI.Pause.performed += Close;

        //--Configure Menu States
        _partyScreen.ConfigureOperatingState( PartyScreenConfiguration.Pause );
        _bagScreen.ConfigureOperatingState( BagScreenConfiguration.Pause );

        SetButtonsInteractable( true );

        //--Open Menu
        gameObject.SetActive( true );
        ScaleIn();

        //--Select Initial Button
        LastButton = _buttons[0];
        LastButton.Select();
    }

    public override void ResumeState()
    {
        //--Events
        OnButtonSubmitted += SetMemoryButton;
        GlobalReferences.Instance.PlayerInput.UI.Navigate.performed += SelectLastOnEmptyNavigate;
        GlobalReferences.Instance.PlayerInput.UI.Pause.performed += Close;
        
        //--Enable interactability of buttons in this menu
        SetButtonsInteractable( true );

        ScaleIn();

        //--Select Memorize Button
        SelectMemoryButton();
    }

    public override void PauseState()
    {
        //--Events
        OnButtonSubmitted -= SetMemoryButton;
        GlobalReferences.Instance.PlayerInput.UI.Navigate.performed -= SelectLastOnEmptyNavigate;
        GlobalReferences.Instance.PlayerInput.UI.Pause.performed -= Close;

        //--Disable interactability of buttons in this menu
        SetButtonsInteractable( false );

        ScaleOut();
    }

    public override void ExitState()
    {
        //--Events
        OnButtonSubmitted -= SetMemoryButton;
        GlobalReferences.Instance.PlayerInput.UI.Navigate.performed -= SelectLastOnEmptyNavigate;
        GlobalReferences.Instance.PlayerInput.UI.Pause.performed -= Close;
        
        ScaleOut();
        gameObject.SetActive( false );
    }

    private void Close( InputAction.CallbackContext context )
    {
        Close();
    }

    public void Close()
    {
        if( GameStateController.Instance.CurrentStateEnum == GameStateType.PauseScreen )
            GameStateController.Instance.GameStateMachine.Pop();
    }

    private void ScaleIn()
    {
        transform.DOScale( _defaultScale, 0.25f );
    }

    private void ScaleOut()
    {
        transform.DOScale( 0, 0.25f );
    }

    private void SetupButtons()
    {
        for( int i = 0; i < _buttons.Length; i++ )
            _buttons[i].Setup( this );
    }

    public void SetMemoryButton( Button_Basic lastButton )
    {
        LastButton = lastButton;
        SelectMemoryButton();
    }

    private void SelectMemoryButton()
    {
        LastButton.Select();
    }

    public void ClearMemoryButton()
    {
        LastButton = _buttons[0];
    }

    private void SetButtonsInteractable( bool value )
    {
        for( int i = 0; i < _buttons.Length; i++ )
            _buttons[i].SetInteractable( value );

        _closeButton.SetInteractable( value );
    }

    private void SelectLastOnEmptyNavigate( InputAction.CallbackContext context )
    {
        if( EventSystem.current.currentSelectedGameObject != null )
            return;

        Debug.LogError( $"Attempting to reselect last button on empty navigate... ... ..." );
        LastButton.Select();
    }
}
