using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine.EventSystems;

public class StadiumTeamOrderSelectButton : Button_Basic
{
    [SerializeField] private Image _portrait;
    [SerializeField] private TextMeshProUGUI _name;
    [SerializeField] private Image _itemIcon;
    [SerializeField] private TextMeshProUGUI _itemName;
    [SerializeField] private TextMeshProUGUI _selectOrder;
    [SerializeField] private GameObject _selectOrderBadge;
    private UI_StadiumTeamOrderSelect _teamOrderSelect;
    private bool _selected;
    private int _currentSelectionNumber;
    public bool Selected => _selected;
    public int CurrentSelectionNumber => _currentSelectionNumber;
    public Pokemon Pokemon { get; private set; }

    private void OnDisable()
    {
        _teamOrderSelect.OnTeamOrderCountReduced -= SeletionReductionUpdate;
    }
    
    public void Setup( UI_StadiumTeamOrderSelect orderSelect, Pokemon pokemon, ControlType controlType )
    {
        _teamOrderSelect = orderSelect;
        Pokemon = pokemon;
        _currentSelectionNumber = 0;

        _teamOrderSelect.OnTeamOrderCountReduced += SeletionReductionUpdate;

        _selectOrderBadge.SetActive( false );

        _portrait.sprite = pokemon.PokeSO.Portrait_Normal;
        _name.text = pokemon.NickName;
        _itemIcon.sprite = pokemon.HeldItem != null ? pokemon.HeldItem.Icon : null;
        _itemName.text = pokemon.HeldItem != null ? pokemon.HeldItem.Name : $"-";

        if( controlType == ControlType.Player )
        {
            ThisButton.interactable = true;
            _selected = false;
        }
        else if( controlType == ControlType.CPU )
        {
            ThisButton.interactable = false;
            _selected = true;
        }
    }

    private void SetSelectionOrder()
    {
        _selectOrder.text = $"{_currentSelectionNumber}";
        _selectOrderBadge.gameObject.SetActive( true );
    }

    private void ClearSelectionOrder()
    {
        _selectOrderBadge.gameObject.SetActive( false );
        _selectOrder.text = $"";
    }

    private void SeletionReductionUpdate( int selectionRemoved )
    {
        bool inRange = _currentSelectionNumber > selectionRemoved;

        if( _selected && inRange )
        {
            _currentSelectionNumber = Mathf.Clamp( _currentSelectionNumber - 1, 1, 6 );
            SetSelectionOrder();
        }
    }

    public override void OnSelect( BaseEventData eventData )
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );
    }

    public override void OnSubmit( BaseEventData eventData )
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );

        if( !_selected )
        {
            _selected = true;

            _teamOrderSelect.IncrementSelectionOrder();
            _currentSelectionNumber = _teamOrderSelect.CurrentSelectionOrder;

            SetSelectionOrder();
            _teamOrderSelect.OnTeamOrderChanged?.Invoke();
        }
        else
        {
            _selected = false;
            _teamOrderSelect.DecrementSelectionOrder();

            ClearSelectionOrder();
            _teamOrderSelect.OnTeamOrderChanged?.Invoke();
            _teamOrderSelect.OnTeamOrderCountReduced?.Invoke( _currentSelectionNumber );
        }
    }

    public override void OnCancel( BaseEventData eventData )
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );
    }
}
