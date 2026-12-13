using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class MoveButton_Fight : Button_Basic
{
    [SerializeField] private BattleSystem _battleSystem;
    [SerializeField] private UI_FightMenu _fightMenu;
    [SerializeField] private Image _typeIcon;
    [SerializeField] private Image _moveCategory;
    [SerializeField] private TextMeshProUGUI _moveName;
    [SerializeField] private TextMeshProUGUI _ppText;
    [SerializeField] private TextMeshProUGUI _moveTargets;
    [SerializeField] private TextMeshProUGUI _description;
    public Move AssignedMove { get; set; }

    private void OnEnable()
    {
        _outline.enabled = false;
    }

    public void Setup( Move assignedMove )
    {
        _outline.enabled = false;
        AssignedMove = assignedMove;
        _outline.effectColor = TypeColorsDB.GetPrimaryTypeColor( AssignedMove.MoveType );

        _typeIcon.sprite = CommonIconAtlas.TypeIcons[AssignedMove.MoveType];
        _moveName.text = AssignedMove.MoveSO.Name;

        SetVisualElementsActive( true );
    }

    public void Clear()
    {
        _outline.enabled = false;
        AssignedMove = null;
        _outline.effectColor = Color.white;
        _typeIcon.sprite = null;
        _moveName.text = "";

        SetVisualElementsActive( false );
    }

    private void SetVisualElementsActive( bool value )
    {
        _typeIcon.gameObject.SetActive( value );
        _moveName.gameObject.SetActive( value );
    }

    private void SetDetailElementsActive( bool value )
    {
        _moveCategory.gameObject.SetActive( value );
        _ppText.gameObject.SetActive( value );
        _moveTargets.gameObject.SetActive( value );
        _description.gameObject.SetActive( value );
    }

    public override void OnSelect( BaseEventData baseEventData )
    {
        base.OnSelect( baseEventData );

        if( AssignedMove == null )
            return;

        _outline.enabled = true;
        _ppText.text = $"PP: {AssignedMove.PP}/<size=65%>{AssignedMove.MoveSO.PP}</size>";
        _moveCategory.sprite = CommonIconAtlas.MoveCategoryIcons[AssignedMove.MoveSO.MoveCategory];
        _moveTargets.text = $"T: {ExtensionMethods.Nicify( AssignedMove.MoveSO.MoveTarget.ToString() )}";
        _description.text = AssignedMove.MoveSO.Description;

        SetDetailElementsActive( true );
    }

    public override void OnDeselect( BaseEventData baseEventData )
    {
        base.OnDeselect( baseEventData );
        _outline.enabled = false;

        SetDetailElementsActive( false );
    }

    public override void OnSubmit( BaseEventData baseEventData )
    {
        base.OnSubmit( baseEventData );

        //--Imprison Check
        if( _battleSystem.IsImprisoned( AssignedMove, _fightMenu.ActiveUnit ) )
        {
            DialogueManager.Instance.PlaySystemMessage( $"{AssignedMove.MoveSO.Name} is imprisoned and can't be used!", true );
            return;
        }

        //--Choice Item Check
        if( _fightMenu.ActiveUnit.Pokemon.VolatileStatuses.ContainsKey( VolatileConditionID.ChoiceLocked ) )
        {
            if( _fightMenu.ActiveUnit.Pokemon.HeldItem != null && _fightMenu.ActiveUnit.LastUsedMove != null && _fightMenu.ActiveUnit.LastUsedMove != AssignedMove )
            {
                DialogueManager.Instance.PlaySystemMessage( $"{_fightMenu.ActiveUnit.Pokemon.HeldItem.Name} prevents use of any move that isn't {_fightMenu.ActiveUnit.LastUsedMove?.MoveSO.Name}!", true );
                return;
            }
        }

        //--If the move has enough PP to use
        if( AssignedMove.PP > 0)
        {
            //--Pop State to prevent extra inputs
            _fightMenu.BattleMenu.PopMenuState();

            //--If the battle is a double battle, we handle target selection.
            //--If not, we simply push the command to the queue, as there is only one target.
            //--May need to alter this to include other multi-target fights.
            if( _battleSystem.BattleType == BattleType.TrainerDoubles )
                _fightMenu.BattleMenu.HandleMoveTargetSelection( _fightMenu.ActiveUnit, AssignedMove );
            else
                _battleSystem.SetMoveCommand( _fightMenu.ActiveUnit, _battleSystem.EnemyUnits, AssignedMove );

            //--Assign this as the last-used move for the Active BattleUnit.
            _fightMenu.ActiveUnit.SetLastUsedMove( AssignedMove );
        }
        else
        {
            DialogueManager.Instance.PlaySystemMessage( "There's no PP left!", true );
            return;
        }
    }

    public override void OnCancel( BaseEventData baseEventData )
    {
        base.OnCancel( baseEventData );
        _fightMenu.BattleMenu.PopMenuState();
    }
}
