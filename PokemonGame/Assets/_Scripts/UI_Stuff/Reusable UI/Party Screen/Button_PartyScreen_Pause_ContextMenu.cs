using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Button_PartyScreen_Pause_ContextMenu : Button_Basic
{
    private UI_PartyDisplay _partyDisplay;
    private UI_PokemonScreen _partyScreen;
    private UI_PokemonScreen_Pause_ContextMenu _optionMenu;
    [SerializeField] private OptionMenuType _optionMenuType;
    public OptionMenuType OptionMenuType => _optionMenuType;

    public void Setup( UI_PokemonScreen partyScreen, UI_PokemonScreen_Pause_ContextMenu optionMenu )
    {
        _partyScreen = partyScreen;
        _partyDisplay = _partyScreen.PartyDisplay;
        _optionMenu = optionMenu;

        gameObject.SetActive( true );
    }

    public override void OnSubmit( BaseEventData eventData )
    {
        switch( _optionMenuType )
        {
            case OptionMenuType.SwitchPokemon:
                StartCoroutine( SwitchPokemon() );
            break;

            case OptionMenuType.GiveItem:
            break;

            case OptionMenuType.FollowerPokemon:
                _partyScreen.SetFollowerPokemon( _optionMenu.ContextPokemon );
                
                if( _partyScreen.MenuManager.CurrentState == _optionMenu )
                    _partyScreen.MenuManager.Pop();
            break;

            case OptionMenuType.EditPokemon:
                _partyScreen.EditPokemon( _optionMenu.ContextPokemon );
            break;

            case OptionMenuType.EvolvePokemon:
                if( _optionMenu.ContextPokemon.CanEvolveByLevelUp && _optionMenu.ContextPokemon.CheckForEvolution() != null )
                    StartCoroutine( TriggerEvolution() );
            break;

            case OptionMenuType.Back:
                _optionMenu.Close();
            break;
        }
    }

    public override void OnCancel( BaseEventData eventData )
    {
        if( _partyScreen.IsSwitchingPokemon )
        {
            DialogueManager.Instance.PlaySystemMessage( $"You have to select a different Pokemon!", true );
            return;
        }
        else
            _partyScreen.MenuManager.Pop();
    }

    private IEnumerator TriggerEvolution()
    {
        Debug.Log( $"Evolving {_optionMenu.ContextPokemon.NickName}!" );
        _optionMenu.SetButtons_Interactable( false );

        var evolution = _optionMenu.ContextPokemon.CheckForEvolution();
        GameStateController.Instance.PushGameState( EvolutionManager.Instance );
        yield return EvolutionManager.Instance.Evolve( _optionMenu.ContextPokemon, evolution );

        _optionMenu.SetButtons_Interactable( true );

        if( _partyScreen.MenuManager.CurrentState == _optionMenu )
            _partyScreen.MenuManager.Pop();
    }

    private IEnumerator SwitchPokemon()
    {
        Vector3 defaultPos = _optionMenu.transform.position;
        _optionMenu.PartyScreen.SetSwitchingPokemonState( true );
        _optionMenu.SetButtons_Interactable( false );
        _optionMenu.transform.DOMoveX( 3000f, 0f );
        yield return DialogueManager.Instance.PlaySystemMessageCoroutine( $"Switch with which Pokemon?", true );
        yield return null;

        _partyDisplay.SetPartyButtons_Interactable( true );
        _partyScreen.InitialButton.Select();

        Debug.Log( $"We're now waiting for SwitchToPokemon to no longer be null!" );
        yield return new WaitUntil( () => _optionMenu.SwitchToPokemon != null );
        yield return null;

        _partyDisplay.SetPartyButtons_Interactable( false );

        GameEvents.RaiseSwitchPokemonPosition( _optionMenu.ContextPokemon, _optionMenu.SwitchToPokemon );

        yield return null;

        _optionMenu.SetButtons_Interactable( true );

        if( _partyScreen.MenuManager.CurrentState == _optionMenu )
            _partyScreen.MenuManager.Pop();

        _optionMenu.PartyScreen.SetSwitchingPokemonState( false );
        _optionMenu.SetSwitchToPokemon( null );
        _optionMenu.transform.DOMoveX( defaultPos.x, 0f );
    }
}
