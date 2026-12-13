using UnityEngine;

public class UI_StadiumMenuTeamSheet : MonoBehaviour
{
    [SerializeField] private StadiumTeamDisplaySlot _slot1;
    [SerializeField] private StadiumTeamDisplaySlot _slot2;
    [SerializeField] private StadiumTeamDisplaySlot _slot3;
    [SerializeField] private StadiumTeamDisplaySlot _slot4;
    [SerializeField] private StadiumTeamDisplaySlot _slot5;
    [SerializeField] private StadiumTeamDisplaySlot _slot6;
    private StadiumTeamDisplaySlot[] _displaySlots;

    private void OnEnable()
    {
        _displaySlots = new StadiumTeamDisplaySlot[]{ _slot1, _slot2, _slot3, _slot4, _slot5, _slot6 };
    }

    public async Awaitable UpdateDisplayedTeam( StadiumTrainerCard card )
    {
        var team = card.Team;

        for( int i = 0; i < _displaySlots.Length; i++ )
        {
            if( i < team.Count )
            {
                var pokemon = team[i];
                _displaySlots[i].UpdateCard( pokemon );
            }
            else
                _displaySlots[i].ClearSlot();
        }

        await Awaitable.NextFrameAsync();
    }


}
