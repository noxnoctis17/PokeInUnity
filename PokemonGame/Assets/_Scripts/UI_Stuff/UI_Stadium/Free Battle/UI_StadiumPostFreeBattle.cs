using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class UI_StadiumPostFreeBattle : MonoBehaviour
{
    [SerializeField] private Image _darkenResults;
    [SerializeField] private GameObject _buttonContainer;
    [SerializeField] private Button _battleAgainButton, _changeRulesButton, _quitButton;
    private UI_StadiumMenu_FreeBattleState _freeBattle;
    private bool _completed;
    public UI_StadiumMenu_FreeBattleState FreeBattle => _freeBattle;

    public async Awaitable BeginPostBattle( UI_StadiumMainMenu mainMenu )
    {
        _completed = false;
        _freeBattle = mainMenu.FreeBattle;
        _darkenResults.DOFade( 0f, 0f );
        _buttonContainer.SetActive( false );

        mainMenu.gameObject.SetActive( true );

        gameObject.SetActive( true );

        await _darkenResults.DOFade( 0.95f, 1f ).AsyncWaitForCompletion();
        _buttonContainer.SetActive( true );

        _battleAgainButton.Select();

        await ExtensionMethods.WaitUntil( () => _completed );

        gameObject.SetActive( false );
    }

    public void BattleAgain()
    {
        //--instead of begin battle, we should have a unique "ReBattle()" function that has a slightly different entry point into
        //--the battle manager. right now, for some reason, starting a new battle this way doesn't properly follow through the way it's supposed to
        //--i think we might need to set the main menu to active first

        _buttonContainer.SetActive( false );
        _completed = true;
        _freeBattle.BeginBattle();
    }

    public void ChangeRules()
    {
        _buttonContainer.SetActive( false );
        _completed = true;
        _freeBattle.ReturnFromBattle();
    }

    public void QuitFreeBattle()
    {
        _buttonContainer.SetActive( false );
        _completed = true;
        _freeBattle.QuitFromPostBattle();
    }
}
