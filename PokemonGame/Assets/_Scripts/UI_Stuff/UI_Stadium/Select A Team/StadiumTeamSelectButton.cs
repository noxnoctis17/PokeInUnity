using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Button))]
public class StadiumTeamSelectButton : Button_Basic
{
    [Header( "Trainer Text" )]
    [SerializeField] private TextMeshProUGUI _trainerClassText;
    [SerializeField] private TextMeshProUGUI _trainerNameText;
    [SerializeField] private TextMeshProUGUI _teamNameText;
    [SerializeField] private TextMeshProUGUI _battleThemeText;
    
    [Header( "Record" )]
    [SerializeField] private GameObject _recordContainer;
    [SerializeField] private TextMeshProUGUI _gymLeaderCastleLeft;
    [SerializeField] private TextMeshProUGUI _gymLeaderCastleRight;
    [SerializeField] private TextMeshProUGUI _tournamentWins;
    [SerializeField] private TextMeshProUGUI _freeBattleRecord;

    [Header( "Team Portraits" )]
    [SerializeField] private Image _trainerPortrait;
    [SerializeField] private Image _pokemonPortrait_1;
    [SerializeField] private Image _pokemonPortrait_2;
    [SerializeField] private Image _pokemonPortrait_3;
    [SerializeField] private Image _pokemonPortrait_4;
    [SerializeField] private Image _pokemonPortrait_5;
    [SerializeField] private Image _pokemonPortrait_6;
    private Image[] _pokemonPortraits;
    private UI_StadiumTeamSelect _teamSelectMenu;
    public StadiumTrainerCard TrainerCard { get; private set; }

    public void Setup( StadiumTrainerCard card, UI_StadiumTeamSelect teamSelectMenu )
    {
        _recordContainer.SetActive( false );

        _pokemonPortraits = new Image[]{ _pokemonPortrait_1, _pokemonPortrait_2, _pokemonPortrait_3, _pokemonPortrait_4, _pokemonPortrait_5, _pokemonPortrait_6 };
        
        TrainerCard = card;
        _teamSelectMenu = teamSelectMenu;

        _trainerPortrait.sprite = card.TrainerAppearance.Portrait.Idle[0] ?? null;

        for( int i = 0; i < _pokemonPortraits.Length; i++ )
        {
            if( i < card.Team.Count )
            {
                _pokemonPortraits[i].sprite = card.Team[i].PokeSO.Portrait_Normal;
                _pokemonPortraits[i].gameObject.SetActive( true );
            }
            else
            {
                _pokemonPortraits[i].gameObject.SetActive( false );
                _pokemonPortraits[i].sprite = null;
            }
        }

        _trainerClassText.text = ExtensionMethods.Nicify( card.TrainerClass.ToString() );
        _trainerNameText.text = card.TrainerName;
        _teamNameText.text = card.TeamName;
        _battleThemeText.text = ExtensionMethods.Nicify( card.BattleTheme.ToString() );

        _gymLeaderCastleLeft.text =
        $"Kanto: 0\n" +
        $"Johto: 0\n" +
        $"Hoenn: 0\n" +
        $"Sinnoh: 0\n" +
        $"Unova: 0\n";

        _gymLeaderCastleRight.text =
        $"Kalos: 0\n" +
        $"Alola: 0\n" +
        $"Galar: 0\n" +
        $"Paldea: 0\n" +
        $"Sola: 0";

        _tournamentWins.text = $"Wins: {card.TournamentWins}";
        _freeBattleRecord.text = $"Wins: {card.FreeBattleWins}\n" + $"Losses: {card.FreeBattleLoses}";

        gameObject.SetActive( true );
    }

    public void Clear()
    {
        _trainerPortrait.sprite = null;

        for( int i = 0; i < _pokemonPortraits.Length; i++ )
        {
            _pokemonPortraits[i].gameObject.SetActive( false );
            _pokemonPortraits[i].sprite = null;
        }

        _trainerClassText.text = "";
        _trainerNameText.text = "";
        _teamNameText.text = "";
        _battleThemeText.text = "";

        _gymLeaderCastleLeft.text = "";

        _gymLeaderCastleRight.text = "";

        _tournamentWins.text = $"";
        _freeBattleRecord.text = $"";
    }

    private void ToggleRecordPanel( InputAction.CallbackContext context )
    {
        if( _recordContainer.activeSelf )
            _recordContainer.SetActive( false );
        else
            _recordContainer.SetActive( true );
    }
    
    public override void OnSelect( BaseEventData baseEventData )
    {
        base.OnSelect( baseEventData );
        _teamSelectMenu.OnTeamSlotHighlighted?.Invoke( TrainerCard );
        _teamSelectMenu.OnTeamSlotSelected?.Invoke( this );

        GlobalReferences.Instance.PlayerInput.UI.QuickView.performed += ToggleRecordPanel;
    }

    public override void OnDeselect( BaseEventData baseEventData )
    {
        base.OnDeselect( baseEventData );
        GlobalReferences.Instance.PlayerInput.UI.QuickView.performed -= ToggleRecordPanel;
        _recordContainer.SetActive( false );
    }

    public override void OnSubmit( BaseEventData baseEventData )
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );
        SetInteractable( false );
        _teamSelectMenu.OnTeamSlotSubmitted?.Invoke( TrainerCard );
    }

    public override void OnCancel( BaseEventData baseEventData )
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );
        _teamSelectMenu.OnCancelTeamSelection?.Invoke();
    }
}
