using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UI_SimpleMoveDisplay : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _moveName;
    [SerializeField] private TextMeshProUGUI _ppText;
    [SerializeField] private Image _typeIcon;
    private const string EMPTY = "-";
    private protected Color _transparent = new( 1f, 1f, 1f, 0f );
    private protected Color _opaque = new( 1f, 1f, 1f, 1f );
    
    public virtual void UpdateDisplay( MoveSO move, int remainingPP = -1 )
    {
        if( move != null )
        {
            //--Basic
            _moveName.text = move.Name;
            _ppText.text = remainingPP < 0 ? $"{move.PP}" : $"{remainingPP}<size=65%>/{move.PP}";

            //--Type
            _typeIcon.sprite = CommonIconAtlas.TypeIcons[move.Type];
            _typeIcon.color = _opaque;
        }
        else
        {
            ClearSlot();
        }
    }

    public virtual void ClearSlot()
    {
        //--Basic
        _moveName.text = EMPTY;
        _ppText.text = EMPTY;

        //--Type
        _typeIcon.color = _transparent;
        _typeIcon.sprite = null;
    }
}
