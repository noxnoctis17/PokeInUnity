using UnityEngine;
using System.Collections;
using NoxNoctisDev.StateMachine;
using System.Collections.Generic;
using UnityEngine.EventSystems;

public enum PartyScreenConfiguration { None, Pause, Battle }
public class UI_PokemonScreen : State<MenuManager>
{
    public MenuManager MenuManager { get; private set; }
    private PartyScreenConfiguration _configuration;

    [Header( "Party Screen Modes" )]
    [SerializeField] private UI_PokemonScreen_PauseMode _pauseMode;
    [SerializeField] private UI_PokemonScreen_BattleMode _battleMode;

    [Header( "Features" )]
    [SerializeField] private UI_PokemonScreen_Pause_ContextMenu _contextMenu;
    [SerializeField] private UI_PokemonScreen_PokemonEditor _pokemonEditor;
    [SerializeField] private UI_PartyDisplay _partyDisplay;
    [SerializeField] private UI_QuickPokemonSummary _quickSummary;

    private bool _initialized;
    private List<Pokemon> _currentParty;
    private FollowerPokemon _follower;
    public bool IsSwitchingPokemon { get; private set; }
    public Pokemon EditingPokemon { get; private set; }
    private Button_Basic _initialButton;
    public UI_PartyDisplay PartyDisplay => _partyDisplay;
    public UI_PokemonScreen_Pause_ContextMenu ContextMenu => _contextMenu;
    public UI_PokemonScreen_PokemonEditor PokemonEditor => _pokemonEditor;
    public Button_Basic LastButton { get; private set; }
    public Button_Basic InitialButton => _initialButton;

    public void Initialize()
    {
        if( _initialized )
            return;

        GameEvents.OnPartyUpdated += SetCurrentParty;
        _partyDisplay ??= new();
    }

    public void ConfigureOperatingState( PartyScreenConfiguration config )
    {
        _configuration = config;

        switch( _configuration )
        {
            case PartyScreenConfiguration.Pause:
                SetPartyDisplayContext( PartyDisplayContext.Pause );
            break;

            case PartyScreenConfiguration.Battle:
                SetPartyDisplayContext( PartyDisplayContext.Battle );
            break;
        }
    }

    public void SetPartyDisplayContext( PartyDisplayContext context )
    {
        _partyDisplay.SetContext( context );
    }

    public void SetCurrentParty( List<Pokemon> party )
    {
        _currentParty = party;
        _partyDisplay.SetParty( _currentParty );
    }

    public override void EnterState( MenuManager menuManager )
    {
        Debug.Log( "EnterState: " + this );
        //--Set State Machine
        MenuManager = menuManager;
        _follower = PlayerReferences.Instance.FollowerPokemon;

        //--Open Menu
        gameObject.SetActive( true );

        //--Select Initial Button
        _initialButton = _partyDisplay.PokemonButtons[0];
        StartCoroutine( SetInitialButton() );
    }

    public override void ResumeState()
    {
        _partyDisplay.SetPartyButtons_Interactable( true );
        StartCoroutine( SetInitialButton() );
    }

    public override void PauseState()
    {
        _partyDisplay.SetPartyButtons_Interactable( false );
    }

    public override void ExitState()
    {
        StartCoroutine( ExitMenuAnim() );
    }

    public void OnSubmit( BaseEventData baseEventData, PokemonButton button )
    {
        SetAsLastButton( button );

        if( _configuration == PartyScreenConfiguration.Pause )
            _pauseMode.OnSubmit( baseEventData, button );
        
        if( _configuration == PartyScreenConfiguration.Battle )
            _battleMode.OnSubmit( baseEventData, button );
    }

    public void OnSelect( BaseEventData baseEventData, PokemonButton button )
    {
        SetDisplayedPokemon( button.Pokemon );
    }

    public void OnDeselect( BaseEventData baseEventData, PokemonButton button )
    {
        
    }

    public void OnCancel( BaseEventData baseEventData, PokemonButton button )
    {
        if( _configuration == PartyScreenConfiguration.Pause )
            _pauseMode.OnCancel( baseEventData, button );
        
        if( _configuration == PartyScreenConfiguration.Battle )
            _battleMode.OnCancel( baseEventData, button );
    }

    public void OnBack()
    {
        if( _configuration == PartyScreenConfiguration.Pause )
            _pauseMode.OnBack();
        
        if( _configuration == PartyScreenConfiguration.Battle )
            _battleMode.OnBack();
    }

    private IEnumerator ExitMenuAnim()
    {
        yield return null;
        gameObject.SetActive( false );
    }

    private IEnumerator SetInitialButton()
    {
        yield return new WaitForSeconds( 0.15f );

        if( LastButton != null )
            SelectMemoryButton();
        else
            SetAsAndSelectMemoryButton( _initialButton );
    }

    public void SetAsLastButton( Button_Basic button )
    {
        LastButton = button;
    }

    public void SetAsAndSelectMemoryButton( Button_Basic lastButton )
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
        LastButton = null;
        _initialButton.Select();
    }

    public void SetDisplayedPokemon( Pokemon pokemon )
    {
        _quickSummary.UpdateDisplay( pokemon.GetDetailsSnapshot() );
    }

    public void SetFollowerPokemon( Pokemon follower )
    {   
        if( MenuManager.CurrentState == this )
            MenuManager.Pop();
            
        _follower.SetFollowerPokemon( follower );
    }

    public void SetSwitchingPokemonState( bool value )
    {
        IsSwitchingPokemon = value;
    }

    public void EditPokemon( Pokemon pokemon )
    {
        EditingPokemon = pokemon;
        MenuManager.Push( _pokemonEditor );
    }

    public void UpdateEVs( Pokemon pokemon )
    {

    }

    public void UpdateStats( Pokemon pokemon )
    {
        
    }
}
