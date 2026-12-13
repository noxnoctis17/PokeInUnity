using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;

public enum PartyDisplayContext { None, Battle, Pause, UseItemState, Trade, }

[Serializable]
public class UI_PartyDisplay
{
    [SerializeField] private PartyDisplayContext _partyDisplayContext;
    [SerializeField] private PokemonButton[] _pokemonButtons;
    [SerializeField] private Button_Basic _backButton;
    public PlayerTrainer PlayerTrainer { get; private set; } //--My trainer classes that feed their party to the party screen will need to subscribe to an event to handle properly switching pokemon locations!
    public PokemonButton[] PokemonButtons => _pokemonButtons;
    public PartyDisplayContext PartyDisplayContext => _partyDisplayContext;

    public event Action OnEvolutionAvailable;
    public event Action<Item, bool> OnEvolutionItemSelected;
    public event Action<Item, bool> OnTMSelected;

    public void SetContext( PartyDisplayContext context )
    {
        _partyDisplayContext = context;

        //--if bag screen in pause context, we should subscribe all pokemon buttons
        //--to the status events so that the status text displays accordingly
        //--this will be for things like when scrolling evolution items or TMs
        //--it will say "compatible" and "incompatable" on each active slot

        if( _partyDisplayContext == PartyDisplayContext.Pause )
            SubscribePartyToEvolutionStatusEvent( true );
        else
            SubscribePartyToEvolutionStatusEvent( false );

        if( _partyDisplayContext == PartyDisplayContext.UseItemState )
            SubscribePartyToBagPocketEvents( true );
        else
            SubscribePartyToBagPocketEvents( false );
    }

    public void SetParty( List<Pokemon> party )
    {
        ClearParty();
        
        for( int i = 0; i < _pokemonButtons.Length; i++ )
        {
            if( i < party.Count )
                _pokemonButtons[i].Setup( party[i], this );
            else
                _pokemonButtons[i].Clear();
        }
    }

    private void ClearParty()
    {
        for( int i = 0; i < _pokemonButtons.Length; i++ )
            _pokemonButtons[i].Clear();
    }

    public void SetPartyButtons_Interactable( bool value )
    {
        for( int i = 0; i < _pokemonButtons.Length; i++ )
            _pokemonButtons[i].SetInteractable( value );

        _backButton.SetInteractable( value );
    }

    private void SubscribePartyToEvolutionStatusEvent( bool value )
    {
        for( int i = 0; i < _pokemonButtons.Length; i++ )
            _pokemonButtons[i].SubscribeToEvolutionAvailableEvent( value );
    }

    private void SubscribePartyToBagPocketEvents( bool value )
    {
        for( int i = 0; i < _pokemonButtons.Length; i++ )
            _pokemonButtons[i].SubscribeToBagPocketEvents( value );
    }

    public void RaiseEvolutionItemSelected( Item item, bool value )
    {
        OnEvolutionItemSelected?.Invoke( item, value );
    }
    
    public void RaiseTMSelected( Item item, bool value )
    {
        OnTMSelected?.Invoke( item, value );
    }
}
