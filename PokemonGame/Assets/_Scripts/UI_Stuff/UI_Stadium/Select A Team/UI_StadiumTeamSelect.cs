using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.Pool;
using UnityEditor;

public class UI_StadiumTeamSelect : MonoBehaviour
{
    [SerializeField] private UI_StadiumMainMenu _mainMenu;
    [SerializeField] private UI_StadiumMenuTeamSheet _teamDisplay;
    [SerializeField] private StadiumTrainerCardDB _trainerCardDB;
    [SerializeField] private Transform _teamListContainer;
    [SerializeField] private StadiumTeamSelectButton _teamSelectSlotPrefab;
    [SerializeField] private GameObject _teamConfirmationMenu;
    [SerializeField] private Button _confirmButton;
    [SerializeField] private Button _inspectButton;
    [SerializeField] private Button _backButton;
    private bool _poolInitialized;
    private ObjectPool<StadiumTeamSelectButton> _teamSelectButtonPool;
    private StadiumTrainerCard _teamInSelection;
    private List<StadiumTeamSelectButton> _teamSelections;
    private Button _lastTeamButton;
    private Button _initialButton;
    private Button _lastConfirmationButton;
    public StadiumTrainerCard ChosenTeam { get; private set; }
    public Action<StadiumTeamSelectButton> OnTeamSlotSelected { get; private set; }
    public Action<StadiumTrainerCard> OnTeamSlotHighlighted { get; private set; }
    public Action<StadiumTrainerCard> OnTeamSlotSubmitted { get; private set; }
    public Action OnConfirmTeamSubmitted { get; private set; }
    public Action OnInspectTeamSubmitted { get; private set; }
    public Action OnBackOrCancelSubmitted { get; private set; }
    public Action OnCancelTeamSelection { get; private set; }
    
    private async Awaitable Initialize()
    {
        OnTeamSlotHighlighted += DisplayHighlightedTeamSlot;
        OnTeamSlotSelected += HandleScrolling;

        _teamInSelection = null;
        _teamSelections = new();

        if( !_poolInitialized )
            InitializePool();

        foreach( var kvp in _trainerCardDB.TrainerCards )
        {
            var card = kvp.Value;
            var slot = _teamSelectButtonPool.Get();

            slot.Setup( card, this );
            _teamSelections.Add( slot );
        }

        _lastTeamButton = _teamSelections[0].ThisButton;
        _initialButton = _lastTeamButton;

        await Awaitable.NextFrameAsync();

        gameObject.SetActive( true );
        _initialButton.Select();

        await Awaitable.NextFrameAsync();
    }

    private void OnDisable()
    {
        OnTeamSlotHighlighted -= DisplayHighlightedTeamSlot;
        OnTeamSlotSelected -= HandleScrolling;
    }

    private void ClearTeamSelections()
    {
        foreach( var slot in _teamSelections )
            _teamSelectButtonPool.Release( slot );

        _teamSelections.Clear();
    }

    private StadiumTeamSelectButton PoolCreate()
    {
        var teamSelectSlot = Instantiate( _teamSelectSlotPrefab, Vector3.zero, Quaternion.identity, _teamListContainer );
        return teamSelectSlot;
    }

    private void PoolRelease( StadiumTeamSelectButton teamSelectButton )
    {
        teamSelectButton.gameObject.SetActive( false );
        teamSelectButton.Clear();
    }

    private void PoolDestroy( StadiumTeamSelectButton teamSelectButton )
    {
        Destroy( teamSelectButton.gameObject );
    }

    public void InitializePool()
    {
        _teamSelectButtonPool ??= new
        (
            () => { return PoolCreate(); },
            teamSelectSlot => {},
            teamSelectSlot => { PoolRelease( teamSelectSlot ); },
            teamSelectSlot => { PoolDestroy( teamSelectSlot ); },
            false, 10, 100 //--Handle Dupes, Starting Amount in Pool, Max Amount in Pool
        );

        _poolInitialized = true;
    }

    private async void DisplayHighlightedTeamSlot( StadiumTrainerCard card )
    {
        await _teamDisplay.UpdateDisplayedTeam( card );
    }

    public async void EnterTeamSelect( Action<StadiumTrainerCard> teamSelectCallback )
    {
        await Initialize();
        bool selectingTeam = true;

        void OpenConfirmationMenu( StadiumTrainerCard team )
        {
            _teamInSelection = team;
            SetLastTeamButton( team );
            EnterConfirmationMenu();
        }

        void ConfirmTeamSubmitted()
        {
            teamSelectCallback?.Invoke( _teamInSelection );
            selectingTeam = false;
            ExitConfirmationMenu();
        }

        void InspectTeam()
        {
            _lastConfirmationButton = _inspectButton;
            GlobalReferences.Instance.PlayerInput.UI.Cancel.performed -= Cancel;
            PauseConfirmationMenu();

            Action resume = () =>
            {
                GlobalReferences.Instance.PlayerInput.UI.Cancel.performed += Cancel;
                ResumeConfirmationMenu();
            };
            
            _mainMenu.RequestSummaryScreen( _teamInSelection.Team[0], _teamInSelection.Team, resume );
        }

        void Back()
        {
            ExitConfirmationMenu();
        }

        void Cancel( InputAction.CallbackContext context )
        {
            ExitConfirmationMenu();
        }

        void CancelTeamSelect()
        {
            teamSelectCallback?.Invoke( null );
            selectingTeam = false;
        }

        OnTeamSlotSubmitted += OpenConfirmationMenu;
        OnConfirmTeamSubmitted += ConfirmTeamSubmitted;
        OnInspectTeamSubmitted += InspectTeam;
        OnBackOrCancelSubmitted += Back;
        GlobalReferences.Instance.PlayerInput.UI.Cancel.performed += Cancel;
        OnCancelTeamSelection += CancelTeamSelect;

        while( selectingTeam )
            await Awaitable.NextFrameAsync();

        OnTeamSlotSubmitted -= OpenConfirmationMenu;
        OnConfirmTeamSubmitted -= ConfirmTeamSubmitted;
        OnInspectTeamSubmitted -= InspectTeam;
        OnBackOrCancelSubmitted -= Back;
        GlobalReferences.Instance.PlayerInput.UI.Cancel.performed -= Cancel;
        OnCancelTeamSelection -= CancelTeamSelect;

        _teamInSelection = null;

        await Awaitable.NextFrameAsync();
        FinishTeamSelect();
    }

    private void FinishTeamSelect()
    {
        OnTeamSlotHighlighted -= DisplayHighlightedTeamSlot;
        // _mainMenu.OnTeamSelectStateEnded -= FinishTeamSelect;
        OnTeamSlotSelected -= HandleScrolling;

        ClearTeamSelections();

        gameObject.SetActive( false );
    }

    private void SetLastTeamButton( StadiumTrainerCard team )
    {
        for( int i = 0; i < _teamSelections.Count; i++ )
        {
            if( _teamSelections[i].TrainerCard == team )
            {
                _lastTeamButton = _teamSelections[i].ThisButton;
                break;
            }
        }
    }

    private void SetTeamSelectionsInteractable( bool value )
    {
        for( int i = 0; i < _teamSelections.Count; i++ )
            _teamSelections[i].ThisButton.interactable = value;
    }

    private async void EnterConfirmationMenu()
    {
        SetTeamSelectionsInteractable( false );

        _teamConfirmationMenu.SetActive( true );

        await Awaitable.EndOfFrameAsync();

        _confirmButton.Select();
    }

    private void PauseConfirmationMenu()
    {
        SetButtonsInteractable( false );
    }

    private void ResumeConfirmationMenu()
    {
        SetButtonsInteractable( true );
        _lastConfirmationButton.Select();
    }

    private async void ExitConfirmationMenu()
    {
        _teamConfirmationMenu.SetActive( false );

        await Awaitable.EndOfFrameAsync();

        SetTeamSelectionsInteractable( true );

        await Awaitable.EndOfFrameAsync();

        _lastTeamButton.Select();
    }

    private void SetButtonsInteractable( bool value )
    {
        _confirmButton.interactable = value;
        _inspectButton.interactable = value;
        _backButton.interactable = value;
    }

    private void HandleScrolling( StadiumTeamSelectButton teamSelectButton )
    {
        #if !UNITY_ANDROID

        GameObject selected = EventSystem.current.currentSelectedGameObject;

        if( selected == null )
            return;

        int index = _teamSelections.IndexOf( teamSelectbutton );

        if( index < 0 )
            return;

        if( selected.TryGetComponent<Toggle>( out var toggle ) )
        {
            RectTransform selectedRect = toggle.GetComponent<RectTransform>();

            ScrollRect[] scrollRects = toggle.GetComponentsInParent<ScrollRect>();
            ScrollRect container = null;

            for( int i = 0; i < scrollRects.Length; i++ )
            {
                if( !scrollRects[i].gameObject.activeSelf )
                    continue;
                else
                {
                    container = scrollRects[i];
                    break;
                }
            }

            int totalItems = _natureDropdown.options.Count;
            int visibleItems = 4;

            if( totalItems <= visibleItems )
                return;

            int maxScrollIndex = totalItems - visibleItems;
            int scrollIndex = Mathf.Clamp( index - visibleItems + 1, 0, maxScrollIndex );

            container.verticalNormalizedPosition = 1f - (float)scrollIndex / maxScrollIndex;
        }

        #endif
    }
}
