using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;
using System.Collections.Generic;

[RequireComponent(typeof(Button))]
public class StadiumTeamSelectButton : MonoBehaviour, ISelectHandler, IDeselectHandler, ICancelHandler, ISubmitHandler
{
    [SerializeField] private Image _trainerPortrait;
    [SerializeField] private Image _pokemonPortrait_1;
    [SerializeField] private Image _pokemonPortrait_2;
    [SerializeField] private Image _pokemonPortrait_3;
    [SerializeField] private Image _pokemonPortrait_4;
    [SerializeField] private Image _pokemonPortrait_5;
    [SerializeField] private Image _pokemonPortrait_6;
    private Image[] _pokemonPortraits;
    private UI_StadiumTeamSelect _teamSelectMenu;
    public Button ThisButton => GetComponent<Button>();
    public StadiumTeam Team { get; private set; }

    public void Setup( StadiumTeam team, UI_StadiumTeamSelect teamSelectMenu )
    {
        _pokemonPortraits = new Image[]{ _pokemonPortrait_1, _pokemonPortrait_2, _pokemonPortrait_3, _pokemonPortrait_4, _pokemonPortrait_5, _pokemonPortrait_6 };
        
        Team = team;
        _teamSelectMenu = teamSelectMenu;

        _trainerPortrait.sprite = team.TrainerSprites.Portrait != null ? team.TrainerSprites.Portrait : null;

        for( int i = 0; i < _pokemonPortraits.Length; i++ )
        {
            _pokemonPortraits[i].sprite = null;
            _pokemonPortraits[i].gameObject.SetActive( false );
        }

        for( int i = 0; i < team.Team.Count; i++ )
        {
            _pokemonPortraits[i].sprite = team.Team[i].PokeSO.Portrait_Normal;
            _pokemonPortraits[i].gameObject.SetActive( true );
        }
    }
    
    public void OnSelect( BaseEventData baseEventData )
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );
        _teamSelectMenu.OnTeamSlotHighlighted?.Invoke( Team );
    }

    public void OnDeselect( BaseEventData baseEventData )
    {

    }

    public void OnSubmit( BaseEventData baseEventData )
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );
        SetInteractable( false );
        _teamSelectMenu.OnTeamSlotSubmitted?.Invoke( Team );
        //--Instead of immediately returning the team into the main menu
        //--pressing submit on a team should pop up a "Confirm, Inspect, Back" panel
        //--Confirm should pass the team to the requester
        //--Inspect should allow the player to "full screen" each unit's card
        //--And back should simply go back, performing the same function as pressing B/South on the controller when in this state

        //--this button is part of the Team Select State. it has nothing to do with freebattle!
        //--freebattle, or any other sub mode menu, should have no direct control/consideration for
        //--the team select state. A sub mode's menu will request the team select state
        //--and then the team select state will operate exactly the same every time,
        //--simply returning the selected team on "confirm" via the passed-in callback function to the
        //--original caller of the state!
        //--each sub mode's menu, such as free battle, should keep track of the confirmed team counts
        //--and manage their "team select state" around that.
        //--all sub mode menus should probably subscribe to a "team select state popped" event
        //--so they can act appropriately
    }

    public void OnCancel( BaseEventData baseEventData )
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );
        _teamSelectMenu.OnCancelTeamSelection?.Invoke();
    }

    public void SetInteractable( bool value )
    {
        ThisButton.interactable = value;
    }
}
