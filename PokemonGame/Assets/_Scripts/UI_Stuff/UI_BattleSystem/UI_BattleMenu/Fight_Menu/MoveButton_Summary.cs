using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class MoveButton_Summary : Button_Basic
{
    [SerializeField] private TextMeshProUGUI _moveName;
    [SerializeField] private TextMeshProUGUI _ppText;
    [SerializeField] private Image _typeIcon;
    [SerializeField] private TextMeshProUGUI _movePower;
    [SerializeField] private TextMeshProUGUI _moveTarget;
    [SerializeField] private TextMeshProUGUI _moveCategoryText;
    [SerializeField] private Image _moveCategoryIcon;
    [SerializeField] private TextMeshProUGUI _moveDescription;
    private const string EMPTY = "-";
    private Color _transparent = new( 1f, 1f, 1f, 0f );
    private Color _opaque = new( 1f, 1f, 1f, 1f );
    public Move AssignedMove { get; private set; }
    public MoveSO AssignedMoveSO { get; private set; }

    public void AssignMove( Move move )
    {
        AssignedMove = move;
        AssignedMoveSO = AssignedMoveSO;
        UpdateDisplay();
    }

    public void AssignMoveSO( MoveSO move )
    {
        AssignedMoveSO = move;
    }

    public void UpdateDisplay()
    {
        if( AssignedMove != null )
        {
            //--Basic
            _moveName.text = AssignedMove.MoveSO.Name;
            _ppText.text = $"{AssignedMove.PP}/{AssignedMove.MoveSO.PP}";

            //--Type
            _typeIcon.sprite = CommonIconAtlas.TypeIcons[AssignedMove.MoveType];
            _typeIcon.color = _opaque;

            //--Details
            _movePower.text = $"{AssignedMove.MoveSO.Power}";
            _moveTarget.text = ExtensionMethods.Nicify( AssignedMove.MoveSO.MoveTarget.ToString() );

            if( _moveCategoryText != null )
                _moveCategoryText.text = $"{AssignedMove.MoveSO.MoveCategory}";
            
            _moveCategoryIcon.sprite = CommonIconAtlas.MoveCategoryIcons[AssignedMove.MoveSO.MoveCategory];

            //--Description
            if( _moveDescription != null )
                _moveDescription.text = AssignedMove.MoveSO.Description;
        }
        else if( AssignedMoveSO != null )
        {
            //--Basic
            _moveName.text = AssignedMoveSO.Name;
            _ppText.text = $"{AssignedMoveSO.PP}";

            //--Type
            _typeIcon.sprite = CommonIconAtlas.TypeIcons[AssignedMoveSO.Type];
            _typeIcon.color = _opaque;

            //--Details
            _movePower.text = $"{AssignedMoveSO.Power}";
            _moveTarget.text = ExtensionMethods.Nicify( AssignedMoveSO.MoveTarget.ToString() );

            if( _moveCategoryText != null )
                _moveCategoryText.text = $"{AssignedMoveSO.MoveCategory}";
            
            _moveCategoryIcon.sprite = CommonIconAtlas.MoveCategoryIcons[AssignedMoveSO.MoveCategory];

            //--Description
            if( _moveDescription != null )
                _moveDescription.text = AssignedMoveSO.Description;
        }
        else
        {
            //--Basic
            _moveName.text = EMPTY;
            _ppText.text = EMPTY;

            //--Type
            _typeIcon.color = _transparent;
            _typeIcon.sprite = null;

            //--Details
            _movePower.text = EMPTY;
            _moveTarget.text = EMPTY;

            if( _moveCategoryText != null )
                _moveCategoryText.text = EMPTY;
            
            _moveCategoryIcon.color = _transparent;
            _moveCategoryIcon.sprite = null;

            //--Description
            if( _moveDescription != null )
                _moveDescription.text = EMPTY;
        }
    }

    public void UpdateDisplay( MoveSO moveSO )
    {
        if( moveSO != null )
        {
            //--Basic
            _moveName.text = moveSO.Name;
            _ppText.text = $"{moveSO.PP}";

            //--Type
            _typeIcon.sprite = CommonIconAtlas.TypeIcons[moveSO.Type];
            _typeIcon.color = _opaque;

            //--Details
            _movePower.text = $"{moveSO.Power}";
            _moveTarget.text = ExtensionMethods.Nicify( moveSO.MoveTarget.ToString() );
            
            if( _moveCategoryText != null )
                _moveCategoryText.text = $"{moveSO.MoveCategory}";
            _moveCategoryIcon.sprite = CommonIconAtlas.MoveCategoryIcons[moveSO.MoveCategory];

            //--Description
            if( _moveDescription != null )
                _moveDescription.text = moveSO.Description;
        }
        else
        {
            //--Basic
            _moveName.text = EMPTY;
            _ppText.text = EMPTY;

            //--Type
            _typeIcon.color = _transparent;
            _typeIcon.sprite = null;

            //--Details
            _movePower.text = EMPTY;
            _moveTarget.text = EMPTY;

            if( _moveCategoryText != null )
                _moveCategoryText.text = EMPTY;

            _moveCategoryIcon.color = _transparent;
            _moveCategoryIcon.sprite = null;

            //--Description
            if( _moveDescription != null )
                _moveDescription.text = EMPTY;
        }
    }

    public void ClearSlot()
    {
        AssignedMove = null;
        AssignedMoveSO = null;

        UpdateDisplay();
    }

    public override void OnSelect( BaseEventData baseEventData )
    {
        base.OnSelect( baseEventData );

        if( AssignedMove == null )
            return;

        //--Details
        _movePower.text = $"{AssignedMove.MoveSO.Power}";
        _moveTarget.text = ExtensionMethods.Nicify( AssignedMove.MoveSO.MoveTarget.ToString() );
        _moveCategoryText.text = $"{AssignedMove.MoveSO.MoveCategory}";
        _moveCategoryIcon.sprite = CommonIconAtlas.MoveCategoryIcons[AssignedMove.MoveSO.MoveCategory];

        //--Description
        _moveDescription.text = AssignedMove.MoveSO.Description;
    }

    public override void OnDeselect( BaseEventData baseEventData )
    {
        base.OnDeselect( baseEventData );

        //--Details
        _movePower.text = EMPTY;
        _moveTarget.text = EMPTY;
        
        if( _moveCategoryText != null )
            _moveCategoryText.text = EMPTY;
            
        _moveCategoryIcon.color = _transparent;
        _moveCategoryIcon.sprite = null;

        //--Description
        
        if( _moveDescription != null )
            _moveDescription.text = EMPTY;
    }

    public override void OnCancel( BaseEventData baseEventData )
    {
        base.OnCancel( baseEventData );
    }

    public void SetMoveSlotActive( bool value )
    {
        SetInteractable( value );
    }
}
