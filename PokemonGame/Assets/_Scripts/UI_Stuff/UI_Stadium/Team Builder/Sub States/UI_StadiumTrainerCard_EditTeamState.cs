using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using TMPro;
using DG.Tweening;

public class UI_StadiumTrainerCard_EditTeamState : MonoBehaviour
{
    private UI_StadiumTrainerCardEditor _trainerCardEditor;
    [SerializeField] private Image _bgFade;
    [SerializeField] private GameObject _panel;
    [SerializeField] private Button_Basic _editButton;
    [SerializeField] private Button_Basic _viewSummaryButton;
    [SerializeField] private Button_Basic _cancelButton;
    private Button_Basic _lastbutton;
    private const float BG_FADE = 0.9f;
    private Action OnEdit;
    private Action OnViewSummary;
    private Action OnCancel;
    
    public async void Enter( UI_StadiumTrainerCardEditor createTeamMenu, TrainerCardChanges changes, Action<bool, List<TrainerPokemon>> onCompleted )
    {
        gameObject.SetActive( false );
        _panel.SetActive( false );
        _trainerCardEditor = createTeamMenu;

        _bgFade.gameObject.SetActive( false );
        _bgFade.DOFade( 0f, 0f );

        gameObject.SetActive( true );
        _bgFade.gameObject.SetActive( true );
        await _bgFade.DOFade( BG_FADE, 0.5f ).AsyncWaitForCompletion();

        _panel.SetActive( true );

        _lastbutton = _editButton;
        Resume();
        _lastbutton.Select();

        AwaitCompletion( changes, onCompleted );
    }

    private void Exit()
    {
        _panel.SetActive( false );

        _bgFade.DOFade( 0f, 0f );
        _bgFade.gameObject.SetActive( false );

        gameObject.SetActive( false );
        _trainerCardEditor.ExitCurrentState();
    }

    private void Pause()
    {
        SetButtonsInteractable( false );
    }

    private void Resume()
    {
        SetButtonsInteractable( true );
        _lastbutton.Select();
    }

    private void SetButtonsInteractable( bool value )
    {
        _editButton.SetInteractable( value );
        _viewSummaryButton.SetInteractable( value );
        _cancelButton.SetInteractable( value );
    }

    public void EditTeam()
    {
        _lastbutton = _editButton;
        OnEdit?.Invoke();
    }

    public void ViewSummary()
    {
        _lastbutton = _viewSummaryButton;
        OnViewSummary?.Invoke();
    }

    public void Cancel()
    {
        _lastbutton = _cancelButton;
        OnCancel?.Invoke();
    }

    private async void AwaitCompletion( TrainerCardChanges changes, Action<bool, List<TrainerPokemon>> completed )
    {
        bool editingComplete = false;

        var storageScreen = _trainerCardEditor.MainMenu.GetStateClass( StadiumMenuStates.Storage ) as UI_StadiumStorage;
        List<TrainerPokemon> newTeam = new(); //--this needs to be assigned to from storage's select for team state!

        void TeamEditingCompleted( List<TrainerPokemon> team )
        {
            completed?.Invoke( true, team );
            editingComplete = true;
        }

        void Edit()
        {
            Pause();
            _trainerCardEditor.MainMenu.PushState( StadiumMenuStates.Storage );
            storageScreen.EnterSelectForTeamState( changes.Team, TeamEditingCompleted );
        }

        void Summary()
        {
            if( changes.Team?.Count <= 0 )
            {
                DialogueManager.Instance.PlaySystemMessage( $"There are no Pokemon on this team to view!\nYou can add Pokemon through the Edit mode." );
                return;
            }

            Pause();
            _trainerCardEditor.MainMenu.RequestSummaryScreen( changes.Team[0], changes.Team, Resume );
        }

        void Cancel()
        {
            completed?.Invoke( false, null );
            editingComplete = true;
        }

        OnEdit += Edit;
        OnViewSummary += Summary;
        OnCancel += Cancel;

        await ExtensionMethods.WaitUntil( () => editingComplete );

        OnEdit -= Edit;
        OnViewSummary -= Summary;
        OnCancel -= Cancel;

        await Awaitable.NextFrameAsync();
        Exit();
    }
}
