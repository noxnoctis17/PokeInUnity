using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class UI_StadiumStorage_SelectForTeamState : MonoBehaviour
{
    private UI_StadiumStorage _storageScreen;
    [SerializeField] private UI_StadiumStorage_SelectForTeamState_ContextMenu _contextMenu;
    [SerializeField] private List<Button_StadiumStorage_TeamSelectSlot> _teamSlots;
    [SerializeField] private List<Button_Basic> _confirmationButtons;
    private List<TrainerPokemon> _currentTeam;
    private Action OnConfirm;
    private Action OnCancel;
    public List<TrainerPokemon> CurrentTeam => _currentTeam;
    public List<Button_StadiumStorage_TeamSelectSlot> TeamSlots => _teamSlots;
    public TrainerPokemon PokemonHighlightedForSwap { get; private set; }
    public Button_StadiumStorage_TeamSelectSlot OriginatingTeamSlotForSwap { get; private set; }

    public void Enter( UI_StadiumStorage storageScreen, List<TrainerPokemon> currentTeam, Action<List<TrainerPokemon>> onCompleted )
    {
        _storageScreen = storageScreen;
        _currentTeam = currentTeam.ToList();

        SubscribeToSlotEvents();
        SetupSlots();
        UpdateSlots( _currentTeam );

        gameObject.SetActive( true );
        AwaitCompletion( onCompleted );
    }

    private void Exit()
    {
        _currentTeam = null;
        UnsubscribeToSlotEvents();
        ClearSlots();
        gameObject.SetActive( false );
    }

    private void SubscribeToSlotEvents()
    {
        for( int i = 0; i < _teamSlots.Count; i++ )
            _teamSlots[i].OnTeamSlotSelected += UpdateCurrentPokemonDisplay;
    }

    private void UnsubscribeToSlotEvents()
    {
        for( int i = 0; i < _teamSlots.Count; i++ )
            _teamSlots[i].OnTeamSlotSelected -= UpdateCurrentPokemonDisplay;
    }

    private void SetupSlots()
    {
        for( int i = 0; i < _teamSlots.Count; i++ )
        {
            TrainerPokemon pokemonInSlot = null;

            if( i < _currentTeam.Count )
                pokemonInSlot = _currentTeam[i];

            _teamSlots[i].Setup( _storageScreen, this, pokemonInSlot );
        }
    }

    private void ClearSlots()
    {
        for( int i = 0; i < _teamSlots.Count; i++ )
            _teamSlots[i].ClearSlot();
    }

    private void UpdateCurrentPokemonDisplay( Button_StadiumStorage_TeamSelectSlot teamSlot )
    {
        _storageScreen.UpdateCurrentPokemonDisplay( teamSlot );
    }

    private void UpdateSlots( List<TrainerPokemon> currentTeam )
    {
        for( int i = 0; i < _teamSlots.Count; i++ )
        {
            if( i < currentTeam.Count )
                _teamSlots[i].SetSlot( currentTeam[i] );
            else
                _teamSlots[i].ClearSlot();
        }
    }

    public void OpenContextMenu( Button_StadiumStorage_TeamSelectSlot teamSelectSlot )
    {
        SetConfirmationButtonsInteractable( false );
        _storageScreen.PauseState();
        _contextMenu.Open( teamSelectSlot );
    }

    public void AddPokemonToCurrentTeam( TrainerPokemon pokemon )
    {
        if( _currentTeam?.Count >= 6 )
        {
            DialogueManager.Instance.PlaySystemMessage( $"There are already 6 Pokemon on this team! Remove some or select one to swap first!", true );
            return;
        }

        if( _currentTeam.Contains( pokemon ) )
        {
            DialogueManager.Instance.PlaySystemMessage( $"This Pokemon is already on this team!", true );
            return;
        }

        _currentTeam.Add( pokemon );
        int monIndex = _currentTeam.IndexOf( pokemon );
        _teamSlots[monIndex].SetSlot( pokemon );
    }

    public void RemovePokemonFromCurrentTeam( TrainerPokemon pokemon )
    {
        if( !_currentTeam.Contains( pokemon ) )
            return;

        int monIndex = _currentTeam.IndexOf( pokemon );
        _currentTeam.Remove( pokemon );
        _teamSlots[monIndex].ClearSlot();
        
        UpdateSlots( _currentTeam );
    }

    public void SwapPokemonInSlot( TrainerPokemon removePokemon, TrainerPokemon addPokemon )
    {
        var swapIndex = _currentTeam.IndexOf( removePokemon );
        _currentTeam[swapIndex] = addPokemon;
        OriginatingTeamSlotForSwap.SetSlot( addPokemon );
    }

    public void HandleSwapping( Button_StadiumStorage_TeamSelectSlot teamSelectSlot )
    {
        if( teamSelectSlot.PokemonInSlot == null )
            return;

        DialogueManager.Instance.PlaySystemMessage( $"Select a Pokemon from storage to swap with.", true );

        SetTeamSlotButtonsInteractable( false );
        SetConfirmationButtonsInteractable( false );

        OriginatingTeamSlotForSwap = teamSelectSlot;
        PokemonHighlightedForSwap = OriginatingTeamSlotForSwap.PokemonInSlot;
    }

    public void FinishSwapping()
    {
        SetTeamSlotButtonsInteractable( true );
        SetConfirmationButtonsInteractable( true );
        ClearHighlighted();
        _contextMenu.Close();
    }

    public void ConfirmTeam()
    {
        OnConfirm?.Invoke();
    }

    public void CancelSelection()
    {
        OnCancel?.Invoke();
    }

    private async void AwaitCompletion( Action<List<TrainerPokemon>> onCompleted )
    {
        bool selectionCompleted = false;

        void Confirm()
        {
            onCompleted?.Invoke( _currentTeam );
            selectionCompleted = true;
        }

        void Cancel()
        {
            onCompleted?.Invoke( null );
            selectionCompleted = true;
        }

        OnConfirm += Confirm;
        OnCancel += Cancel;

        await ExtensionMethods.WaitUntil( () => selectionCompleted );

        OnConfirm -= Confirm;
        OnCancel -= Cancel;
        
        Exit();
    }

    public void ClearHighlighted()
    {
        PokemonHighlightedForSwap = null;
        OriginatingTeamSlotForSwap = null;
    }

    private void SetTeamSlotButtonsInteractable( bool value )
    {
        for( int i = 0; i < _teamSlots.Count; i++ )
            _teamSlots[i].SetInteractable( value );
    }

    public void SetConfirmationButtonsInteractable( bool value )
    {
        for( int i = 0; i < _confirmationButtons.Count; i++ )
            _confirmationButtons[i].SetInteractable( value );
    }
}
