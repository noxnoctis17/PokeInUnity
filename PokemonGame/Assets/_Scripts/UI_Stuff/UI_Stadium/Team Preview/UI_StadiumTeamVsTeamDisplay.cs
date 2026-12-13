using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using TMPro;

public class UI_StadiumTeamVsTeamDisplay : MonoBehaviour
{
    [SerializeField] private StadiumTeamPortraitDisplay _topTeam;
    [SerializeField] private StadiumTeamPortraitDisplay _bottomTeam;
    [SerializeField] private TextMeshProUGUI _topResultText;
    [SerializeField] private TextMeshProUGUI _bottomResultText;
    [SerializeField] private float _displayLength = 7f;

    private readonly Color _winColor = Color.red;
    private readonly Color _loseColor = Color.blue;
    private const string WIN = "WIN";
    private const string LOSE = "LOSE";

    public async Awaitable DisplayBattleDetails( StadiumTrainerCard bottomTeam, StadiumTrainerCard topTeam )
    {
        _topTeam.UpdateDisplay( bottomTeam );
        _bottomTeam.UpdateDisplay( topTeam );

        await Awaitable.NextFrameAsync();

        gameObject.SetActive( true );
        await Awaitable.WaitForSecondsAsync( _displayLength );
        gameObject.SetActive( false );
    }

    public async Awaitable DisplayBattleResults( BattleResults results, UI_StadiumMainMenu mainMenu )
    {
        _bottomTeam.UpdatePostBattleDisplay( results.BottomTrainer );
        _topTeam.UpdatePostBattleDisplay( results.TopTrainer );

        if( results.TopTrainerVictory )
        {
            //--Top wins
            _topResultText.text = WIN;
            _topResultText.color = _winColor;

            //--Bottom loses
            _bottomResultText.text = LOSE;
            _bottomResultText.color = _loseColor;
        }
        else
        {
            //--Top loses
            _topResultText.text = LOSE;
            _topResultText.color = _loseColor;

            //--Bottom wins
            _bottomResultText.text = WIN;
            _bottomResultText.color = _winColor;
        }

        await Awaitable.NextFrameAsync();

        gameObject.SetActive( true );

        await mainMenu.RequestFadeFromBlack();

        await Awaitable.WaitForSecondsAsync( _displayLength );
    }
}
