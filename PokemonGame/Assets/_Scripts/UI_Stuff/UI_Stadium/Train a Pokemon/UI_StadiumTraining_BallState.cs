using UnityEngine;
using UnityEngine.UI;
using System;
using TMPro;
using DG.Tweening;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using System.Linq;

public class UI_StadiumTraining_BallState : MonoBehaviour
{
    private UI_StadiumTrainingScreen _trainingScreen;
    [SerializeField] private Image _bgFade;
    [SerializeField] private GameObject _panel;
    [SerializeField] private TMP_Dropdown _ballDropdown;
    [SerializeField] private TextMeshProUGUI _ballDescription;
    private Dictionary<PokeBallType, string> _balls;
    private Action OnConfirmBall;
    private Action OnDiscardChanges;

    public async void Enter( UI_StadiumTrainingScreen trainingScreen, PokemonTrainingChanges pokemon, Action<bool, PokeBallType> ballCompleted )
    {
        _trainingScreen = trainingScreen;
        gameObject.SetActive( false );
        _panel.SetActive( false );
        _bgFade.gameObject.SetActive( false );
        _bgFade.DOFade( 0f, 0f );
        _balls = new();

        InitializeBalls();
        SetupDropdown( pokemon );

        gameObject.SetActive( true );

        _bgFade.gameObject.SetActive( true );
        await _bgFade.DOFade( 0.9f, 0.5f ).AsyncWaitForCompletion();
        _panel.SetActive( true );

        _ballDropdown.Select();

        AwaitNatureSelection( ballCompleted );
    }

    public async Awaitable Exit()
    {
        _balls.Clear();
        _ballDropdown.onValueChanged.RemoveListener( UpdateBallDescription );
        _ballDropdown.onValueChanged.RemoveListener( HandleScrolling );
        _panel.SetActive( false );

        await _bgFade.DOFade( 0f, 0.5f ).AsyncWaitForCompletion();
        await Awaitable.NextFrameAsync();
        _bgFade.gameObject.SetActive( false );

        gameObject.SetActive( false );
        _trainingScreen.ExitCurrentState();
    }

    private void InitializeBalls()
    {
        _balls = new();
        var ballTypes = Enum.GetValues( typeof(PokeBallType) ).Cast<PokeBallType>().ToList();
        var ballItems = ItemsDB.GetBalls();

        for( int t = 0; t < ballTypes.Count; t++ )
        {
            var ballType = ballTypes[t];
            if( ballType == PokeBallType.None )
                continue;

            for( int i = 0; i < ballItems.Count; i++ )
            {
                var ballItem = ballItems[i];
                if( ballItem is PokeballItemSO ball && ball.BallType == ballType )
                {
                    if( _balls.ContainsKey( ballType ) )
                        continue;

                    _balls.Add( ballType, ball.Description );
                }
            }
        }
    }

    private void SetupDropdown( PokemonTrainingChanges pokemon )
    {
        _ballDropdown.onValueChanged.RemoveListener( UpdateBallDescription );
        _ballDropdown.onValueChanged.RemoveListener( HandleScrolling );
        _ballDropdown.ClearOptions();

        var ballTypes = _balls.Keys.ToList();

        int currentBallIndex = ballTypes.IndexOf( pokemon.Ball );

        List<string> options = new();
        foreach( var kvp in _balls )
            options.Add( ExtensionMethods.Nicify( kvp.Key.ToString() ) );

        _ballDropdown.AddOptions( options );

        _ballDropdown.onValueChanged.AddListener( UpdateBallDescription );
        _ballDropdown.onValueChanged.AddListener( HandleScrolling );
        _ballDropdown.value = currentBallIndex;
        UpdateBallDescription( currentBallIndex );
    }

    private void UpdateBallDescription( int itemIndex )
    {
        if( itemIndex >= 0 )
        {
            var currentItemInDropdown = _balls.Keys.ToList()[itemIndex];
            var description = _balls[currentItemInDropdown];

            _ballDescription.text = description;
        }
        else
            _ballDescription.text = "";
    }

    public void ConfirmBall()
    {
        OnConfirmBall?.Invoke();
    }

    public void DiscardChanges()
    {
        OnDiscardChanges?.Invoke();
    }

    private async void AwaitNatureSelection( Action<bool, PokeBallType> itemCompleted )
    {
        bool editingComplete = false;

        void Confirm()
        {
            var selectedBall = _balls.Keys.ToList()[_ballDropdown.value];
            itemCompleted?.Invoke( true, selectedBall );
            editingComplete = true;
        }

        void Discard()
        {
            itemCompleted?.Invoke( false, PokeBallType.None );
            editingComplete = true;
        }

        OnConfirmBall += Confirm;
        OnDiscardChanges += Discard;

        await ExtensionMethods.WaitUntil( () => editingComplete );

        OnConfirmBall -= Confirm;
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

            var currentBallIndex = index; //toggle.transform.GetSiblingIndex() - 1;
            UpdateBallDescription( currentBallIndex );

            int totalItems = _ballDropdown.options.Count;
            int visibleItems = 3;

            if( totalItems <= visibleItems )
                return;

            int maxScrollIndex = totalItems - visibleItems;
            int scrollIndex = Mathf.Clamp( currentBallIndex - visibleItems + 1, 0, maxScrollIndex );

            container.verticalNormalizedPosition = 1f - (float)scrollIndex / maxScrollIndex;
        }

        #endif
    }
}
