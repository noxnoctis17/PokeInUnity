using NoxNoctisDev.StateMachine;
using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections;
using TMPro;

public class UI_StadiumMenu_FreeBattleState : State<UI_StadiumMainMenu>
{
    public enum FreeBattleTeamSelect { None, SelectLeftTeam, SelectRightTeam };
    public UI_StadiumMainMenu MainMenu { get; private set; }

    [SerializeField] private TMP_Dropdown _battleTypeDropdown, _player1Dropdown, _player2Dropdown;
    [SerializeField] private Button _selectLeftTeamButton, _selectRightTeamButton, _beginBattleButton;
    [SerializeField] private Image _battleTypeImage;
    [SerializeField] private TextMeshProUGUI _battleTypeText, _participantsText, _modeDescription;
    [SerializeField] private StadiumTeamDisplaySlot[] _leftTeamDisplaySlots;
    [SerializeField] private StadiumTeamDisplaySlot[] _rightTeamDisplaySlots;
    private FreeBattleTeamSelect _teamSelect;
    private StadiumBattleType _battleType;
    private StadiumParticipants _player1Participant;
    private StadiumParticipants _player2Participant;
    private Button[] _buttons;
    private Selectable _initialSelection;
    public Selectable LastButton { get; private set; }
    public StadiumTrainerCard LeftTeam { get; private set; }
    public StadiumTrainerCard RightTeam { get; private set; }
    public Action OnBattleSettingChanged;

    public override async void EnterState( UI_StadiumMainMenu mainMenu )
    {
        MainMenu = mainMenu;
        MainMenu.TrainerCardDatabase.RequestLoadTrainerCardDB();
        OnBattleSettingChanged += CheckIfBattleReady;

        _battleType = StadiumBattleType.None;
        _player1Participant = StadiumParticipants.None;
        _player2Participant = StadiumParticipants.None;
        _teamSelect = FreeBattleTeamSelect.None;
        LeftTeam = null;
        RightTeam = null;

        _buttons = new Button[]{ _selectLeftTeamButton, _selectRightTeamButton };

        SetMenuButtonsInteractable( true, true, false );

        for( int i = 0; i < _leftTeamDisplaySlots.Length; i++ )
            _leftTeamDisplaySlots[i].gameObject.SetActive( false );

        for( int i = 0; i < _rightTeamDisplaySlots.Length; i++ )
            _rightTeamDisplaySlots[i].gameObject.SetActive( false );

        await MainMenu.RequestFadeToBlack();

        gameObject.SetActive( true );

        _initialSelection = _battleTypeDropdown;
        SetInitialButton();

        await MainMenu.RequestFadeFromBlack();
    }

    public override void PauseState()
    {
        OnBattleSettingChanged -= CheckIfBattleReady;
        SetMenuButtonsInteractable( false, false, false );
    }

    public override void ExitState()
    {
        OnBattleSettingChanged -= CheckIfBattleReady;
        SetMenuButtonsInteractable( false, false, false );

        _battleType = StadiumBattleType.None;
        _player1Participant = StadiumParticipants.None;
        _player2Participant = StadiumParticipants.None;
        _teamSelect = FreeBattleTeamSelect.None;
        LeftTeam = null;
        RightTeam = null;

        gameObject.SetActive( false );
    }

    public void SetBattleType( StadiumBattleType type )
    {
        _battleType = type;
        _battleTypeText.text = $"Battle Type: {ExtensionMethods.Nicify( type.ToString() )}";
    }

    public void SetPlayerOne( StadiumParticipants participant )
    {
        _player1Participant = participant;
        SetParticipantText();
    }

    public void SetPlayerTwo( StadiumParticipants participant )
    {
        _player2Participant = participant;
        SetParticipantText();
    }

    private void SetParticipantText()
    {
        _participantsText.text = $"Participants: {_player1Participant} VS {_player2Participant}";
    }

    private void SetMenuButtonsInteractable( bool dropdowns, bool buttons, bool beginBattle )
    {
        _battleTypeDropdown.interactable = dropdowns;
        _player1Dropdown.interactable = dropdowns;
        _player2Dropdown.interactable = dropdowns;

        for( int i = 0; i < _buttons.Length; i++ )
            _buttons[i].interactable = buttons;

        _beginBattleButton.interactable = beginBattle;
    }

    public async void RequestTeamSelect( int team )
    {
        SetMenuButtonsInteractable( false, false, false );

        _teamSelect = (FreeBattleTeamSelect)team;
        bool teamSelectCompleted = false;
        bool teamSelectAborted = false;

        async void teamSelectCallback( StadiumTrainerCard selectedTeam )
        {
            if( selectedTeam != null )
            {
                if( _teamSelect == FreeBattleTeamSelect.SelectLeftTeam )
                {
                    LeftTeam = selectedTeam;

                    for( int i = 0; i < _leftTeamDisplaySlots.Length; i++ )
                        _leftTeamDisplaySlots[i].gameObject.SetActive( false );

                    for( int i = 0; i < LeftTeam.Team.Count; i++ )
                    {
                        _leftTeamDisplaySlots[i].UpdateCard( LeftTeam.Team[i] );
                        _leftTeamDisplaySlots[i].gameObject.SetActive( true );
                        await _leftTeamDisplaySlots[i].FadeCardTo( 1f, 0f );
                    }                    
                }
                else if( _teamSelect == FreeBattleTeamSelect.SelectRightTeam )
                {
                    RightTeam = selectedTeam;
                    
                    for( int i = 0; i < _rightTeamDisplaySlots.Length; i++ )
                        _rightTeamDisplaySlots[i].gameObject.SetActive( false );

                    for( int i = 0; i < RightTeam.Team.Count; i++ )
                    {
                        _rightTeamDisplaySlots[i].UpdateCard( RightTeam.Team[i] );
                        _rightTeamDisplaySlots[i].gameObject.SetActive( true );
                        await _rightTeamDisplaySlots[i].FadeCardTo( 1f, 0f );
                    }                        
                }

                teamSelectCompleted = true;
            }
            else
                teamSelectAborted = true;
        }

        MainMenu.BeginTeamSelectState( teamSelectCallback );

        while( !teamSelectCompleted && !teamSelectAborted )
            await Awaitable.NextFrameAsync();

        OnBattleSettingChanged?.Invoke();

        SetMenuButtonsInteractable( true, true, _beginBattleButton.interactable );
        LastButton.Select();
    }

    public void BeginBattle()
    {
        if( LeftTeam != null )
            MainMenu.TrainerCardDatabase.AddCurrentLoadedTrainerCard( LeftTeam );

        if( RightTeam != null )
            MainMenu.TrainerCardDatabase.AddCurrentLoadedTrainerCard( RightTeam );

        MainMenu.TrainerCardDatabase.RequestUnloadTrainerCardDB();

        SetMenuButtonsInteractable( false, false, false );
        LastButton = _battleTypeDropdown;

        MainMenu.BattleManager.BeginBattleScenario( _battleType, _player1Participant, _player2Participant, LeftTeam, RightTeam, HandleBattleOver );
    }

    private void CheckIfBattleReady()
    {
        bool battleType = _battleType != StadiumBattleType.None;
        bool participants = _player1Participant != StadiumParticipants.None && _player2Participant != StadiumParticipants.None;
        bool teams = LeftTeam != null && RightTeam != null;

        if( battleType && participants && teams )
            _beginBattleButton.interactable = true;
        else
            _beginBattleButton.interactable = false;
    }

    private void HandleBattleOver( BattleResults results )
    {
        MainMenu.RequestPostBattleState( StadiumBattleCallers.FreeBattle, results );
    }

    public void ReturnFromBattle()
    {
        MainMenu.RequestArenaDestroyed();
        SetMenuButtonsInteractable( true, true, false );

        MainMenu.gameObject.SetActive( true );
        LastButton.Select();
    }

    public void QuitFromPostBattle()
    {
        MainMenu.RequestArenaDestroyed();

        MainMenu.gameObject.SetActive( true );
        MainMenu.PopState();
    }

    private void SetInitialButton()
    {
        if( LastButton != null )
            SelectMemoryButton();
        else
        {
            SetMemoryButton( _initialSelection );
            SelectMemoryButton();
        }
    }

    public void SetMemoryButton( Selectable lastButton )
    {
        LastButton = lastButton;
    }

    private void SelectMemoryButton()
    {
        LastButton.Select();
    }

    public void ClearMemoryButton()
    {
        LastButton = null;
        _initialSelection.Select();
    }

    public void BackButton()
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );
        MainMenu.PopState();
    }
}
