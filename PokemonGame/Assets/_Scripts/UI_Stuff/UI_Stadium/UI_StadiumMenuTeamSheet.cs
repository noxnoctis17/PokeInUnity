using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;
using System.Collections.Generic;

public class UI_StadiumMenuTeamSheet : MonoBehaviour
{
    [SerializeField] private StadiumTeamDisplaySlot _slot1;
    [SerializeField] private StadiumTeamDisplaySlot _slot2;
    [SerializeField] private StadiumTeamDisplaySlot _slot3;
    [SerializeField] private StadiumTeamDisplaySlot _slot4;
    [SerializeField] private StadiumTeamDisplaySlot _slot5;
    [SerializeField] private StadiumTeamDisplaySlot _slot6;
    private StadiumTeamDisplaySlot[] _displaySlots;

    private async void OnEnable()
    {
        _displaySlots = new StadiumTeamDisplaySlot[]{ _slot1, _slot2, _slot3, _slot4, _slot5, _slot6 };

        // for( int i = 0; i < _displaySlots.Length; i++ )
            // await _displaySlots[i].FadeCardTo( 0f, 0f );
    }

    public async Awaitable UpdateDisplayedTeam( StadiumTeam card )
    {
        var team = card.Team;

        // for( int i = 0; i < _displaySlots.Length; i++ )
            // await _displaySlots[i].FadeCardTo( 0f, 0.1f );

        //--10/12/26--------------------------------------------------------------
        //--Do the loop over the slots instead
        //--guard against team count (team.Count - 1), and null pokemon
        //--any pokemon in the team index gets its card updated
        //--any team index with no pokemon in it gets an empty display slot
        //--make an empty display slot graphic. grey ish slot with X pokeball icon
        //------------------------------------------------------------------------

        for( int i = 0; i < team.Count; i++ )
        {
            var pokemon = team[i];

            _displaySlots[i].UpdateCard( pokemon );

            // await _displaySlots[i].FadeCardTo( 1f, 0.1f );
        }
    }
}
