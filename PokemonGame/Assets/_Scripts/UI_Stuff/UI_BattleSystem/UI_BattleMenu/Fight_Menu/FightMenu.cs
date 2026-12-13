using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using NoxNoctisDev.StateMachine;

public class UI_FightMenu : State<MenuManager>
{
    public MenuManager MenuManager { get; private set; }
    [SerializeField] private BattleSystem _battleSystem;
    [SerializeField] private UI_BattleMenu _battleMenu;
    public UI_BattleMenu BattleMenu => _battleMenu;
    public Button_Basic LastButton { get; private set; }
    [SerializeField] private BattleUnit _activeUnit;
    public BattleUnit ActiveUnit => _activeUnit;
    [SerializeField] private List<MoveButton_Fight> _moveButtons;

    public override void EnterState( MenuManager menuManager )
    {
        MenuManager = menuManager;
        _activeUnit = _battleSystem.UnitInSelectionState;

        SetupMoves( _activeUnit.Pokemon.ActiveMoves );

        gameObject.SetActive( true );
        SelectLastButton();
    }

    public override void ResumeState()
    {
        SelectLastButton();
    }

    public override void ExitState()
    {
        Debug.Log( "ExitState: " + this );
        gameObject.SetActive( false );
    }

    private void SetupMoves( List<Move> moves )
    {
        for( int i = 0; i < _moveButtons.Count; i++ )
        {
            if( i < moves.Count )
            {
                _moveButtons[i].SetInteractable( true );
                _moveButtons[i].Setup( moves[i] );
            }
            else
                _moveButtons[i].SetInteractable( false );
        }
    }

    private void SelectLastButton()
    {
        if( TryGetLastUsedMoveButton( _activeUnit.LastUsedMove, out var button ) )
            LastButton = button;
        else
            LastButton = _moveButtons[0];

        LastButton.Select();
    }

    private bool TryGetLastUsedMoveButton( Move move, out MoveButton_Fight button )
    {
        button = null;

        if( move == null )
            return false;

        for( int i = 0; i < _moveButtons.Count; i++ )
        {
            if( _moveButtons[i].AssignedMove == move )
            {
                button = _moveButtons[i];
                return true;
            }
        }

        return false;
    }

    public void OnBack()
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );

        // BattleUIActions.OnSubMenuClosed?.Invoke();
        // BattleUIActions.OnFightMenuClosed?.Invoke();
        _battleMenu.PopMenuState();
    }
}
