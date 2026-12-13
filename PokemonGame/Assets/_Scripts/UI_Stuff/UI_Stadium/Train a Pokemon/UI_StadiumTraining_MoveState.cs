using UnityEngine;
using UnityEngine.UI;
using System;
using TMPro;
using DG.Tweening;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.EventSystems;

public class UI_StadiumTraining_MoveState : MonoBehaviour
{
    private UI_StadiumTrainingScreen _trainingScreen;
    [SerializeField] private Image _bgFade;
    [SerializeField] private GameObject _panel;
    [SerializeField] private TMP_Dropdown _moveDropdown;
    private List<MoveSO> _availableMoves;
    private int _moveSlotIndex;
    private Action OnConfirmMove;
    private Action OnDiscardChanges;

    public async void Enter( UI_StadiumTrainingScreen trainingScreen, TrainerPokemon pokemon, int moveSlotIndex, Action<bool, int, MoveSO> moveCompleted )
    {
        _trainingScreen = trainingScreen;
        _moveSlotIndex = moveSlotIndex;
        gameObject.SetActive( false );
        _panel.SetActive( false );
        _bgFade.gameObject.SetActive( false );
        _bgFade.DOFade( 0f, 0f );

        SetupAvailableMoves( pokemon );
        SetupDropdown();

        gameObject.SetActive( true );

        _bgFade.gameObject.SetActive( true );
        await _bgFade.DOFade( 0.9f, 0.5f ).AsyncWaitForCompletion();
        _panel.SetActive( true );

        _moveDropdown.Select();

        AwaitMoveSelection( moveCompleted );
    }

    public async Awaitable Exit()
    {
        _availableMoves.Clear();
        _moveDropdown.onValueChanged.RemoveListener( UpdateMoveDescription );
        _moveDropdown.onValueChanged.RemoveListener( HandleScrolling );
        _moveDropdown.options.Clear();
        _bgFade.gameObject.SetActive( false );
        _panel.SetActive( false );

        await _bgFade.DOFade( 0f, 0.5f ).AsyncWaitForCompletion();
        await Awaitable.NextFrameAsync();
        _bgFade.gameObject.SetActive( false );

        gameObject.SetActive( false );
        _trainingScreen.ExitCurrentState();
    }

    private void SetupAvailableMoves( TrainerPokemon pokemon )
    {
        _availableMoves = new();

        var learnables = pokemon.PokeSO.LearnableMoves;
        var teachables = pokemon.PokeSO.TeachableMoves.Where( kvp => kvp.Value == true ).ToList();
        var assigned = _trainingScreen.MoveSlots;

        for( int i = 0; i < learnables.Count; i++ )
        {
            var move = learnables[i];
            
            if( assigned.Any( a => a.AssignedMoveSO != null && a.AssignedMoveSO == move.MoveSO ) )
                continue;

            // Debug.LogError( $"Found {move.MoveSO.Name} in learnable list! Adding..." );
            _availableMoves.Add( move.MoveSO );
        }

        for( int i = 0; i < teachables.Count; i++ )
        {
            var move = teachables[i].Key;

            if( assigned.Any( a => a.AssignedMoveSO != null && a.AssignedMoveSO == move ) )
                continue;

            // Debug.LogError( $"Found {move.Name} in teachable list! Adding..." );
            _availableMoves.Add( move );
        }
    }

    private void SetupDropdown()
    {
        _moveDropdown.onValueChanged.RemoveListener( UpdateMoveDescription );
        _moveDropdown.onValueChanged.RemoveListener( HandleScrolling );
        _moveDropdown.ClearOptions();

        var assignedMove = _trainingScreen.MoveSlots[_moveSlotIndex].AssignedMoveSO;
        int currentMoveIndex = assignedMove != null ? _availableMoves.IndexOf( assignedMove ) : -1;

        List<string> options = new();
        for( int i = 0; i < _availableMoves.Count; i++ )
            options.Add( _availableMoves[i].Name );

        _moveDropdown.AddOptions( options );

        _moveDropdown.onValueChanged.AddListener( UpdateMoveDescription );
        _moveDropdown.onValueChanged.AddListener( HandleScrolling );
        _moveDropdown.value = currentMoveIndex;
        UpdateMoveDescription( currentMoveIndex );
    }

    private void UpdateMoveDescription( int moveIndex )
    {
        if( moveIndex < 0 )
            return;

        var currentMoveInDropdown = _availableMoves[moveIndex];
        _trainingScreen.MoveSlots[_moveSlotIndex].UpdateDisplay( currentMoveInDropdown );
    }

    public void ConfirmMove()
    {
        OnConfirmMove?.Invoke();
    }

    public void DiscardChanges()
    {
        OnDiscardChanges?.Invoke();
    }

    private async void AwaitMoveSelection( Action<bool, int, MoveSO> moveCompleted )
    {
        bool editingComplete = false;

        void Confirm()
        {
            var selectedMove = _availableMoves[_moveDropdown.value];
            moveCompleted?.Invoke( true, _moveSlotIndex, selectedMove );
            editingComplete = true;
        }

        void Discard()
        {
            _trainingScreen.MoveSlots[_moveSlotIndex].UpdateDisplay( null );
            moveCompleted?.Invoke( false, _moveSlotIndex, null );
            editingComplete = true;
        }

        OnConfirmMove += Confirm;
        OnDiscardChanges += Discard;

        await ExtensionMethods.WaitUntil( () => editingComplete );

        OnConfirmMove -= Confirm;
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

            var highlightedObjectIndex = index; //toggle.transform.GetSiblingIndex() - 1;
            UpdateMoveDescription( highlightedObjectIndex );

            int totalItems = _moveDropdown.options.Count;
            int visibleItems = 3;

            if( totalItems <= visibleItems )
                return;

            int maxScrollIndex = totalItems - visibleItems;
            int scrollIndex = Mathf.Clamp( highlightedObjectIndex - visibleItems + 1, 0, maxScrollIndex );

            container.verticalNormalizedPosition = 1f - (float)scrollIndex / maxScrollIndex;
        }

        #endif
    }
}
