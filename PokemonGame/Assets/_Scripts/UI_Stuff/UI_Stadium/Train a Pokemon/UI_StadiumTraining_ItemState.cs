using UnityEngine;
using UnityEngine.UI;
using System;
using TMPro;
using DG.Tweening;
using System.Collections.Generic;
using UnityEngine.EventSystems;

public class UI_StadiumTraining_ItemState : MonoBehaviour
{
    private UI_StadiumTrainingScreen _trainingScreen;
    [SerializeField] private Image _bgFade;
    [SerializeField] private GameObject _panel;
    [SerializeField] private TMP_Dropdown _itemDropdown;
    [SerializeField] private TextMeshProUGUI _itemDescription;
    private List<ItemSO> _items;
    private Action OnConfirmItem;
    private Action OnDiscardChanges;

    public async void Enter( UI_StadiumTrainingScreen trainingScreen, PokemonTrainingChanges pokemon, Action<bool, ItemSO> itemCompleted )
    {
        _trainingScreen = trainingScreen;
        gameObject.SetActive( false );
        _panel.SetActive( false );
        _bgFade.gameObject.SetActive( false );
        _bgFade.DOFade( 0f, 0f );
        _items = new();

        SetupDropdown( pokemon );

        gameObject.SetActive( true );

        _bgFade.gameObject.SetActive( true );
        await _bgFade.DOFade( 0.9f, 0.5f ).AsyncWaitForCompletion();
        _panel.SetActive( true );

        _itemDropdown.Select();

        AwaitItemSelection( itemCompleted );
    }

    public async Awaitable Exit()
    {
        _items.Clear();
        _itemDropdown.onValueChanged.RemoveListener( UpdateItemDescription );
        _itemDropdown.onValueChanged.RemoveListener( HandleScrolling );
        _panel.SetActive( false );

        await _bgFade.DOFade( 0f, 0.5f ).AsyncWaitForCompletion();
        await Awaitable.NextFrameAsync();
        _bgFade.gameObject.SetActive( false );

        gameObject.SetActive( false );
        _trainingScreen.ExitCurrentState();
    }

    private void SetupDropdown( PokemonTrainingChanges pokemon )
    {
        _itemDropdown.onValueChanged.RemoveListener( UpdateItemDescription );
        _itemDropdown.onValueChanged.RemoveListener( HandleScrolling );
        _itemDropdown.ClearOptions();

        _items = ItemsDB.GetBattleItems();
        int currentItemIndex = pokemon.Item != null ? _items.IndexOf( pokemon.Item ) : -1;

        List<string> options = new();
        for( int i = 0; i < _items.Count; i++ )
            options.Add( _items[i].Name );

        _itemDropdown.AddOptions( options );

        _itemDropdown.onValueChanged.AddListener( UpdateItemDescription );
        _itemDropdown.onValueChanged.AddListener( HandleScrolling );
        _itemDropdown.value = currentItemIndex;
        UpdateItemDescription( currentItemIndex );
    }

    private void UpdateItemDescription( int itemIndex )
    {
        if( itemIndex >= 0 )
        {
            var currentItemInDropdown = _items[itemIndex];
            var description = currentItemInDropdown.Description;

            _itemDescription.text = description;
        }
        else
            _itemDescription.text = "";
    }

    public void ConfirmItem()
    {
        OnConfirmItem?.Invoke();
    }

    public void DiscardChanges()
    {
        OnDiscardChanges?.Invoke();
    }

    private async void AwaitItemSelection( Action<bool, ItemSO> itemCompleted )
    {
        bool editingComplete = false;

        void Confirm()
        {
            var selectedItem = _items[_itemDropdown.value];
            itemCompleted?.Invoke( true, selectedItem );
            editingComplete = true;
        }

        void Discard()
        {
            itemCompleted?.Invoke( false, null );
            editingComplete = true;
        }

        OnConfirmItem += Confirm;
        OnDiscardChanges += Discard;

        await ExtensionMethods.WaitUntil( () => editingComplete );

        OnConfirmItem -= Confirm;
        OnDiscardChanges -= Discard;

        await Awaitable.NextFrameAsync();
        await Exit();
    }

    private void HandleScrolling( int index )
    {
        #if !UNITY_ANDROID

        GameObject selected = EventSystem.current.currentSelectedGameObject;

        if( selected == null )
            return;

        if( selected.TryGetComponent<Toggle>( out var toggle ) )
        {
            ScrollRect[] scrollRects = toggle.GetComponentsInParent<ScrollRect>();
            ScrollRect container = null;

            for( int i = 0; i < scrollRects.Length; i++ )
            {
                if( !scrollRects[i].gameObject.activeSelf )
                    continue;
                else
                {
                    container = scrollRects[i];
                    break;
                }
            }

            var currentItemIndex = index; //toggle.transform.GetSiblingIndex() - 1;
            UpdateItemDescription( currentItemIndex );

            int totalItems = _itemDropdown.options.Count;
            int visibleItems = 3;

            if( totalItems <= visibleItems )
                return;

            int maxScrollIndex = totalItems - visibleItems;
            int scrollIndex = Mathf.Clamp( currentItemIndex - visibleItems + 1, 0, maxScrollIndex );

            container.verticalNormalizedPosition = 1f - (float)scrollIndex / maxScrollIndex;
        }

        #endif
    }
}
