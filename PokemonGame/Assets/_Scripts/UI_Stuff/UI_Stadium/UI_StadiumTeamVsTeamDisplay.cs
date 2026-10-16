using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;

public class UI_StadiumTeamVsTeamDisplay : MonoBehaviour
{
    [SerializeField] private StadiumTeamPortraitDisplay _topTeam;
    [SerializeField] private StadiumTeamPortraitDisplay _bottomTeam;
    [SerializeField] private float _displayLength = 7f;

    public async Awaitable DisplayBattleDetails( StadiumTeam bottomTeam, StadiumTeam topTeam )
    {
        UpdateTopTeam( topTeam );
        UpdateBottomTeam( bottomTeam );
        gameObject.SetActive( true );
        await Awaitable.WaitForSecondsAsync( _displayLength );
        gameObject.SetActive( false );
    }

    private void UpdateTopTeam( StadiumTeam card )
    {
        _topTeam.UpdateDisplay( card );
    }

    private void UpdateBottomTeam( StadiumTeam card )
    {
        _bottomTeam.UpdateDisplay( card );
    }
}
