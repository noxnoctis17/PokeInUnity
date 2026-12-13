using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TargetSelect_Button : Button_Basic
{
    private BattleSystem _battleSystem;
    [SerializeField] private BattleMenu_TargetSelectState _targetSelectState;
    [SerializeField] private Image _portrait;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _levelText;
    [SerializeField] private TextMeshProUGUI _hpText;
    private BattleUnit _attacker;
    private Move _moveToBeUsed;
    public BattleUnit AssignedUnit { get; private set; }

    public void Setup( BattleUnit assignedUnit, BattleUnit attacker, Move move )
    {
        AssignedUnit = assignedUnit;
        _attacker = attacker;
        _moveToBeUsed = move;
        _battleSystem = _targetSelectState.PlayerBattleMenu.BattleSystem;

        if( AssignedUnit.Pokemon != null )
        {
            _portrait.sprite = AssignedUnit.PokeSO.Portrait_Normal;
            _nameText.text = AssignedUnit.Pokemon.NickName;
            _levelText.text = $"Lv. {AssignedUnit.Pokemon.Level}";
            _hpText.text = $"{AssignedUnit.Pokemon.CurrentHP}/{AssignedUnit.Pokemon.MaxHP}";
        }
        
        SetInteractable( false );
    }

    public override void OnSubmit( BaseEventData eventData )
    {   
        base.OnSubmit( eventData );
        List<BattleUnit> target = new() { AssignedUnit };
        _targetSelectState.PlayerBattleMenu.PopInternalState();
        _battleSystem.SetMoveCommand( _attacker, target, _moveToBeUsed );
    }

    public override void OnCancel( BaseEventData eventData )
    {
        base.OnCancel( eventData );
        _targetSelectState.PlayerBattleMenu.PopInternalState();
    }
}
