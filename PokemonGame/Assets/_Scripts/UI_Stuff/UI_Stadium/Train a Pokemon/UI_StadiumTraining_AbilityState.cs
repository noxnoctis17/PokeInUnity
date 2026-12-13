using UnityEngine;
using UnityEngine.UI;
using System;
using TMPro;
using DG.Tweening;
using System.Collections.Generic;

public class UI_StadiumTraining_AbilityState : MonoBehaviour
{
    private UI_StadiumTrainingScreen _trainingScreen;
    [SerializeField] private Image _bgFade;
    [SerializeField] private GameObject _panel;
    [SerializeField] private TMP_Dropdown _abilityDropdown;
    [SerializeField] private TextMeshProUGUI _abilityDescription;
    private Action OnConfirmAbility;
    private Action OnDiscardChanges;

    public async void Enter( UI_StadiumTrainingScreen trainingScreen, TrainerPokemon pokemon, Action<bool, AbilityID> abilityCompleted )
    {
        _trainingScreen = trainingScreen;
        gameObject.SetActive( false );
        _panel.SetActive( false );
        _bgFade.gameObject.SetActive( false );
        _bgFade.DOFade( 0f, 0f );

        SetupDropdown( pokemon );

        gameObject.SetActive( true );

        _bgFade.gameObject.SetActive( true );
        await _bgFade.DOFade( 0.9f, 0.5f ).AsyncWaitForCompletion();
        _panel.SetActive( true );

        _abilityDropdown.Select();

        AwaitAbilitySelection( abilityCompleted );
    }

    public async Awaitable Exit()
    {
        _abilityDropdown.onValueChanged.RemoveListener( UpdateAbilityDescription );
        _panel.SetActive( false );

        await _bgFade.DOFade( 0f, 0.5f ).AsyncWaitForCompletion();
        await Awaitable.NextFrameAsync();
        _bgFade.gameObject.SetActive( false );

        gameObject.SetActive( false );
        _trainingScreen.ExitCurrentState();
    }

    private void SetupDropdown( TrainerPokemon pokemon )
    {
        _abilityDropdown.onValueChanged.RemoveListener( UpdateAbilityDescription );
        _abilityDropdown.ClearOptions();

        var abilities = pokemon.PokeSO.Abilities;
        int currentAbilityIndex = abilities.IndexOf( pokemon.Ability );

        List<string> options = new();
        for( int i = 0; i < abilities.Count; i++ )
            options.Add( ExtensionMethods.Nicify( abilities[i].ToString() ) );

        _abilityDropdown.AddOptions( options );

        _abilityDropdown.onValueChanged.AddListener( UpdateAbilityDescription );
        _abilityDropdown.value = currentAbilityIndex;
        UpdateAbilityDescription( currentAbilityIndex );
    }

    private void UpdateAbilityDescription( int abilityIndex )
    {
        var currentAbilityInDropdown = _trainingScreen.CurrentPokemon.PokeSO.Abilities[abilityIndex];
        var description = AbilityDB.Abilities[currentAbilityInDropdown].Description;

        _abilityDescription.text = description;
    }

    public void ConfirmAbility()
    {
        OnConfirmAbility?.Invoke();
    }

    public void DiscardChanges()
    {
        OnDiscardChanges?.Invoke();
    }

    private async void AwaitAbilitySelection( Action<bool, AbilityID> abilityCompleted )
    {
        bool editingComplete = false;

        void Confirm()
        {
            var selectedAbility = _trainingScreen.CurrentPokemon.PokeSO.Abilities[_abilityDropdown.value];
            abilityCompleted?.Invoke( true, selectedAbility );
            editingComplete = true;
        }

        void Discard()
        {
            abilityCompleted?.Invoke( false, AbilityID.None );
            editingComplete = true;
        }

        OnConfirmAbility += Confirm;
        OnDiscardChanges += Discard;

        await ExtensionMethods.WaitUntil( () => editingComplete );

        OnConfirmAbility -= Confirm;
        OnDiscardChanges -= Discard;

        await Awaitable.NextFrameAsync();
        await Exit();
    }
}
