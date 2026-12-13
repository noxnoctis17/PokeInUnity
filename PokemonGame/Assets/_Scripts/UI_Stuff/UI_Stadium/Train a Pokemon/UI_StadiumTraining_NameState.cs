using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using TMPro;
using DG.Tweening;

public class UI_StadiumTraining_NameState : MonoBehaviour
{
    private UI_StadiumTrainingScreen _trainingScreen;
    [SerializeField] private Image _bgFade;
    [SerializeField] private GameObject _panel;
    [SerializeField] private TMP_InputField _nameInputField;
    [SerializeField] private TMP_Text _currentName;
    [SerializeField] private TextMeshProUGUI _remainingCharacterCount;
    [SerializeField] private Button[] _buttons;
    private const int MAX_CHARACTER_COUNT = 12;
    private const float BG_FADE = 0.9f;
    private Action OnConfirmName;
    private Action OnDiscardChanges;
    
    public async void Enter( UI_StadiumTrainingScreen trainingScreen, Action<bool, string> namingCompleted )
    {
        gameObject.SetActive( false );
        _panel.SetActive( false );
        _trainingScreen = trainingScreen;
        
        _bgFade.gameObject.SetActive( false );
        _bgFade.DOFade( 0f, 0f );

        _nameInputField.text = "";
        _currentName.text = _trainingScreen.CurrentPokemon.NickName;
        _nameInputField.onValueChanged.AddListener( UpdateCharacterCount );

        gameObject.SetActive( true );
        _bgFade.gameObject.SetActive( true );
        await _bgFade.DOFade( BG_FADE, 0.5f ).AsyncWaitForCompletion();
        _panel.SetActive( true );

        _nameInputField.Select();

        AwaitNickNameCompletion( namingCompleted );
    }

    public async Awaitable Exit()
    {
        _nameInputField.onValueChanged.RemoveListener( UpdateCharacterCount );
        _panel.SetActive( false );

        await _bgFade.DOFade( 0f, 0.5f ).AsyncWaitForCompletion();
        await Awaitable.NextFrameAsync();
        _bgFade.gameObject.SetActive( false );

        gameObject.SetActive( false );
        _trainingScreen.ExitCurrentState();
    }

    private void UpdateCharacterCount( string currentText )
    {
        int remaining = MAX_CHARACTER_COUNT - currentText.Length;
        _remainingCharacterCount.text = $"{remaining}/<size=65%>{MAX_CHARACTER_COUNT}</size>";
    }

    public void ConfirmName()
    {
        OnConfirmName?.Invoke();
    }

    public void DiscardChanges()
    {
        OnDiscardChanges?.Invoke();
    }

    private async void AwaitNickNameCompletion( Action<bool, string> namingCompleted )
    {
        bool editingComplete = false;

        void Confirm()
        {
            namingCompleted?.Invoke( true, _nameInputField.text );
            editingComplete = true;
        }

        void Discard()
        {
            namingCompleted?.Invoke( false, string.Empty );
            editingComplete = true;
        }

        OnConfirmName += Confirm;
        OnDiscardChanges += Discard;

        await ExtensionMethods.WaitUntil( () => editingComplete );

        OnConfirmName -= Confirm;
        OnDiscardChanges -= Discard;

        await Awaitable.NextFrameAsync();
        await Exit();
    }
}
