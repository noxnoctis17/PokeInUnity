using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using DG.Tweening;

public class UI_StadiumTraining_ConfirmState : MonoBehaviour
{
    private UI_StadiumTrainingScreen _trainingScreen;
    [SerializeField] private Image _bgFade;
    [SerializeField] private GameObject _panel;
    [SerializeField] private List<Button_Basic> _buttons;
    private const float BG_FADE = 0.9f;
    private Action OnConfirm;
    private Action OnDiscardChanges;

    public async void Enter( UI_StadiumTrainingScreen trainingScreen, Action<bool> confirmationCompleted )
    {
        gameObject.SetActive( false );
        _panel.SetActive( false );
        _trainingScreen = trainingScreen;
        
        _bgFade.gameObject.SetActive( false );
        _bgFade.DOFade( 0f, 0f );

        gameObject.SetActive( true );
        _bgFade.gameObject.SetActive( true );
        await _bgFade.DOFade( BG_FADE, 0.5f ).AsyncWaitForCompletion();
        _panel.SetActive( true );

        _buttons[0].ThisButton.Select();

        AwaitConfirmation( confirmationCompleted );
    }

    public async Awaitable Exit()
    {
        _panel.SetActive( false );

        await _bgFade.DOFade( 0f, 0.5f ).AsyncWaitForCompletion();
        await Awaitable.NextFrameAsync();
        _bgFade.gameObject.SetActive( false );

        gameObject.SetActive( false );
        _trainingScreen.ExitCurrentState();
    }

    public void Confirm()
    {
        OnConfirm?.Invoke();
    }

    public void DiscardChanges()
    {
        OnDiscardChanges?.Invoke();
    }

    private async void AwaitConfirmation( Action<bool> confirmationCompleted )
    {
        bool completed = false;

        void Confirm()
        {
            confirmationCompleted?.Invoke( true );
            completed = true;
        }

        void Discard()
        {
            confirmationCompleted?.Invoke( false );
            completed = true;
        }

        OnConfirm += Confirm;
        OnDiscardChanges += Discard;

        await ExtensionMethods.WaitUntil( () => completed );

        OnConfirm -= Confirm;
        OnDiscardChanges -= Discard;

        await Awaitable.NextFrameAsync();
        await Exit();
    }
}
