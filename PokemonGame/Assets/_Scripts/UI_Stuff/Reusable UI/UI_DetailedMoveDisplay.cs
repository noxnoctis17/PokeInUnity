using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UI_DetailedMoveDisplay : UI_SimpleMoveDisplay
{
    [SerializeField] private TextMeshProUGUI _movePower;
    [SerializeField] private TextMeshProUGUI _moveDescription;
    [SerializeField] private Image _moveCategoryIcon;
    [SerializeField] private Image _moveTargetIcon;
    private const string EMPTY = "-";

    public override void UpdateDisplay( MoveSO move, int remainingPP = -1 )
    {
        base.UpdateDisplay( move, remainingPP );

        if( move != null )
        {
            //--Details
            _movePower.text = $"{move.Power}";
            // _moveTargetIcon.sprite = CommonIconAtlas.MoveTargetIcons[move.MoveTarget];

            //--Category
            _moveCategoryIcon.color = _opaque;
            _moveCategoryIcon.sprite = CommonIconAtlas.MoveCategoryIcons[move.MoveCategory];

            //--Description
            if( _moveDescription != null )
                _moveDescription.text = move.Description;
        }
        else
        {
            ClearSlot();
        }
    }

    public override void ClearSlot()
    {
        base.ClearSlot();

        //--Details
        _movePower.text = EMPTY;
        _moveTargetIcon.color = _transparent;
        _moveTargetIcon.sprite = null;

        //--Category
        _moveCategoryIcon.color = _transparent;
        _moveCategoryIcon.sprite = null;

        //--Description
        if( _moveDescription != null )
            _moveDescription.text = EMPTY;
    }
}
