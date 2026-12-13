using UnityEngine;
using UnityEngine.UI;
using System;
using TMPro;
using DG.Tweening;
using System.Collections.Generic;
using System.Linq;

public class UI_StadiumTrainerCard_TrainerClassState : MonoBehaviour
{
    private UI_StadiumTrainerCardEditor _trainerCardEditor;
    [SerializeField] private Image _bgFade;
    [SerializeField] private GameObject _panel;
    [SerializeField] private TMP_Dropdown _trainerClassDropdown;
    private const float BG_FADE = 0.9f;
    private Action OnConfirm;
    private Action OnDiscard;

    public async void Enter( UI_StadiumTrainerCardEditor trainerCardEditor, TrainerCardChanges changes, Action<bool, TrainerClasses> onCompleted )
    {
        gameObject.SetActive( false );
        _panel.SetActive( false );
        _trainerCardEditor = trainerCardEditor;

        SetupDropdown( changes );

        _bgFade.gameObject.SetActive( false );
        _bgFade.DOFade( 0f, 0f );

        gameObject.SetActive( true );
        _bgFade.gameObject.SetActive( true );
        await _bgFade.DOFade( BG_FADE, 0.5f ).AsyncWaitForCompletion();

        _panel.SetActive( true );

        _trainerClassDropdown.Select();

        AwaitCompletion( onCompleted );
    }

    private void Exit()
    {
        _trainerClassDropdown.onValueChanged.RemoveListener( HandleScrolling );

        _panel.SetActive( false );

        _bgFade.DOFade( 0f, 0f );
        _bgFade.gameObject.SetActive( false );

        gameObject.SetActive( false );
        _trainerCardEditor.ExitCurrentState();
    }

    public void Confirm()
    {
        OnConfirm?.Invoke();
    }

    public void Discard()
    {
        OnDiscard?.Invoke();
    }

    private void SetupDropdown( TrainerCardChanges changes )
    {
        _trainerClassDropdown.onValueChanged.RemoveListener( HandleScrolling );
        _trainerClassDropdown.ClearOptions();

        var trainerClasses = Enum.GetValues( typeof(TrainerClasses) ).Cast<TrainerClasses>().ToList();
        List<string> options = new();

        for( int i = 0; i < trainerClasses.Count; i++ )
            options.Add( ExtensionMethods.Nicify( trainerClasses[i].ToString() ) );

        if( options.Contains( "None" ))
            options.Remove( "None" );

        if( changes.TrainerClass == TrainerClasses.None )
            changes.TrainerClass = TrainerClasses.Trainer;

        _trainerClassDropdown.AddOptions( options );
        _trainerClassDropdown.onValueChanged.AddListener( HandleScrolling );
        _trainerClassDropdown.value = (int)changes.TrainerClass;
    }

    private async void AwaitCompletion( Action<bool, TrainerClasses> completed )
    {
        bool editingComplete = false;

        void Confirm()
        {
            var trainerClass = (TrainerClasses)_trainerClassDropdown.value;
            completed?.Invoke( true, trainerClass );
            editingComplete = true;
        }

        void Discard()
        {
            completed?.Invoke( false, TrainerClasses.None );
            editingComplete = true;
        }

        OnConfirm += Confirm;
        OnDiscard += Discard;

        await ExtensionMethods.WaitUntil( () => editingComplete );

        OnConfirm -= Confirm;
        OnDiscard -= Discard;

        await Awaitable.NextFrameAsync();
        Exit();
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
