using UnityEngine;
using UnityEngine.UI;
using System;
using TMPro;
using DG.Tweening;

public class UI_StadiumTrainerCard_TrainerNameState : MonoBehaviour
{
    private UI_StadiumTrainerCardEditor _trainerCardEditor;
    [SerializeField] private Image _bgFade;
    [SerializeField] private GameObject _panel;
    [SerializeField] private TMP_InputField _trainerNameInputField;
    [SerializeField] private TMP_Text _currentTrainerName;
    [SerializeField] private TextMeshProUGUI _remainingCharacterCount;
    private const int MAX_CHARACTER_COUNT = 12;
    private const float BG_FADE = 0.9f;
    private Action OnConfirm;
    private Action OnDiscard;
    
    public async void Enter( UI_StadiumTrainerCardEditor createTeamMenu, TrainerCardChanges changes, Action<bool, string> onCompleted )
    {
        gameObject.SetActive( false );
        _panel.SetActive( false );
        _trainerCardEditor = createTeamMenu;

        _bgFade.gameObject.SetActive( false );
        _bgFade.DOFade( 0f, 0f );

        _trainerNameInputField.text = "";
        _currentTrainerName.text = changes.TrainerName;
        _trainerNameInputField.onValueChanged.AddListener( UpdateCharacterCount );

        gameObject.SetActive( true );
        _bgFade.gameObject.SetActive( true );
        await _bgFade.DOFade( BG_FADE, 0.5f ).AsyncWaitForCompletion();

        _panel.SetActive( true );

        _trainerNameInputField.Select();

        AwaitCompletion( onCompleted );
    }

    private void Exit()
    {
        _trainerNameInputField.onValueChanged.RemoveListener( UpdateCharacterCount );
        _panel.SetActive( false );

        _bgFade.DOFade( 0f, 0f );
        _bgFade.gameObject.SetActive( false );

        gameObject.SetActive( false );
        _trainerCardEditor.ExitCurrentState();
    }

    private void UpdateCharacterCount( string currentText )
    {
        int remaining = MAX_CHARACTER_COUNT - currentText.Length;
        _remainingCharacterCount.text = $"{remaining}/<size=65%>{MAX_CHARACTER_COUNT}</size>";
    }

    public void Confirm()
    {
        OnConfirm?.Invoke();
    }

    public void Discard()
    {
        OnDiscard?.Invoke();
    }

    private async void AwaitCompletion( Action<bool, string> completed )
    {
        bool editingComplete = false;

        void Confirm()
        {
            completed?.Invoke( true, _trainerNameInputField.text );
            editingComplete = true;
        }

        void Discard()
        {
            completed?.Invoke( false, string.Empty );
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
}
