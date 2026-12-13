using UnityEngine;
using UnityEngine.UI;
using System;
using TMPro;
using DG.Tweening;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.EventSystems;

public class UI_StadiumTraining_NatureState : MonoBehaviour
{
    private UI_StadiumTrainingScreen _trainingScreen;
    [SerializeField] private Image _bgFade;
    [SerializeField] private GameObject _panel;
    [SerializeField] private TMP_Dropdown _natureDropdown;
    [SerializeField] private TextMeshProUGUI _natureDescription;
    [SerializeField] private Button[] _buttons;
    private List<NatureID> _natures;
    private Action OnConfirm;
    private Action OnDiscardChanges;

    public async void Enter( UI_StadiumTrainingScreen trainingScreen, PokemonTrainingChanges pokemon, Action<bool, NatureID> natureCompleted )
    {
        _trainingScreen = trainingScreen;
        gameObject.SetActive( false );
        _panel.SetActive( false );
        _bgFade.DOFade( 0f, 0f );
        _bgFade.gameObject.SetActive( false );
        _natures = new();

        SetupDropdown( pokemon );

        gameObject.SetActive( true );

        _bgFade.gameObject.SetActive( true );
        await _bgFade.DOFade( 0.9f, 0.5f ).AsyncWaitForCompletion();
        _panel.SetActive( true );

        _natureDropdown.Select();

        AwaitNatureSelection( natureCompleted );
    }

    public async Awaitable Exit()
    {
        _natures.Clear();
        _natureDropdown.onValueChanged.RemoveListener( UpdateNatureDescription );
        _natureDropdown.onValueChanged.RemoveListener( HandleScrolling );
        _panel.SetActive( false );

        await _bgFade.DOFade( 0f, 0.5f ).AsyncWaitForCompletion();
        await Awaitable.NextFrameAsync();
        _bgFade.gameObject.SetActive( false );

        gameObject.SetActive( false );
        _trainingScreen.ExitCurrentState();
    }

    private void SetupDropdown( PokemonTrainingChanges pokemon )
    {
        _natureDropdown.onValueChanged.RemoveListener( UpdateNatureDescription );
        _natureDropdown.onValueChanged.RemoveListener( HandleScrolling );
        _natureDropdown.ClearOptions();

        _natures = NatureDB.Natures.Keys.ToList();
        int currentNatureIndex = _natures.IndexOf( pokemon.Nature );

        List<string> options = new();
        for( int i = 0; i < _natures.Count; i++ )
            options.Add( ExtensionMethods.Nicify( _natures[i].ToString() ) );

        _natureDropdown.AddOptions( options );

        _natureDropdown.onValueChanged.AddListener( UpdateNatureDescription );
        _natureDropdown.onValueChanged.AddListener( HandleScrolling );
        _natureDropdown.value = currentNatureIndex;
        UpdateNatureDescription( currentNatureIndex );
    }

    private void UpdateNatureDescription( int natureIndex )
    {
        var currentNatureInDropdown = _natures[natureIndex];
        var description = NatureDB.Natures[currentNatureInDropdown].Description;

        _natureDescription.text = description;
    }

    public void ConfirmButton()
    {
        OnConfirm?.Invoke();
    }

    public void DiscardChanges()
    {
        OnDiscardChanges?.Invoke();
    }

    private async void AwaitNatureSelection( Action<bool, NatureID> natureCompleted )
    {
        bool editingComplete = false;

        void Confirm()
        {
            var selectedNature = _natures[_natureDropdown.value];
            natureCompleted?.Invoke( true, selectedNature );
            editingComplete = true;
        }

        void Discard()
        {
            natureCompleted?.Invoke( false, NatureID.None );
            editingComplete = true;
        }

        OnConfirm += Confirm;
        OnDiscardChanges += Discard;

        await ExtensionMethods.WaitUntil( () => editingComplete );

        OnConfirm -= Confirm;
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
            RectTransform selectedRect = toggle.GetComponent<RectTransform>();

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

            var currentNatureIndex = index;
            UpdateNatureDescription( currentNatureIndex );

            int totalItems = _natureDropdown.options.Count;
            int visibleItems = 3;

            if( totalItems <= visibleItems )
                return;

            int maxScrollIndex = totalItems - visibleItems;
            int scrollIndex = Mathf.Clamp( currentNatureIndex - visibleItems + 1, 0, maxScrollIndex );

            container.verticalNormalizedPosition = 1f - (float)scrollIndex / maxScrollIndex;
        }

        #endif
    }
}
