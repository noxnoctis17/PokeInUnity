using UnityEngine;
using UnityEngine.UI;
using System;
using TMPro;
using DG.Tweening;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.EventSystems;

public class UI_StadiumTraining_EffortState : MonoBehaviour
{
    private UI_StadiumTrainingScreen _trainingScreen;
    [Header( "Basic Components" )]
    [SerializeField] private Image _bgFade;
    [SerializeField] private GameObject _panel;

    [Header( "Stat Information" )]
    [SerializeField] private TextMeshProUGUI _currentStatText;
    [SerializeField] private TextMeshProUGUI _remainingEffortPointsText;
    [SerializeField] private TextMeshProUGUI _currentEffortPointsText;

    private Dictionary<Stat, int> _currentEffortValues;
    private readonly List<Stat> _statCycles = new(){ Stat.HP, Stat.Attack, Stat.Defense, Stat.SpAttack, Stat.SpDefense, Stat.Speed };
    private PokemonTrainingChanges _trainingChanges;
    private Stat _currentStat;
    private Action OnConfirm;
    private Action OnDiscardChanges;

    public async void Enter( UI_StadiumTrainingScreen trainingScreen, PokemonTrainingChanges trainingChanges, Stat stat, Action<bool, Dictionary<Stat, int>, int> effortCompleted )
    {
        gameObject.SetActive( false );

        _trainingScreen = trainingScreen;
        _trainingChanges = trainingChanges;
        _currentStat = stat;
        _currentEffortValues = _trainingChanges.EffortValues.ToDictionary( kvp => kvp.Key, kvp => kvp.Value );

        _panel.SetActive( false );
        _bgFade.DOFade( 0f, 0f );
        _bgFade.gameObject.SetActive( false );

        UpdateDisplay();

        gameObject.SetActive( true );

        _bgFade.gameObject.SetActive( true );
        await _bgFade.DOFade( 0.9f, 0.5f ).AsyncWaitForCompletion();
        _panel.SetActive( true );

        AwaitEffortCompletion( effortCompleted );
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

    private void UpdateDisplay()
    {
        _currentStatText.text = $"{ExtensionMethods.Nicify( _currentStat.ToString() )}\n{_currentEffortValues[_currentStat]} ({_trainingChanges.GetCalculatedStat( _currentStat, _trainingChanges.PokeSO, _trainingChanges.Nature, _currentEffortValues[_currentStat] )})";
        _remainingEffortPointsText.text = $"Available Points: {_trainingChanges.RemainingEffortPoints}/<size=65%>508</size>";
        _currentEffortPointsText.text = $"{_trainingChanges.EffortValues[_currentStat]}/<size=65%>252</size> ({_trainingChanges.GetCalculatedStat( _currentStat, _trainingChanges.PokeSO, _trainingChanges.Nature )})";
    }

    public void ConfirmButton()
    {
        OnConfirm?.Invoke();
    }

    public void DiscardChanges()
    {
        OnDiscardChanges?.Invoke();
    }

    private async void AwaitEffortCompletion( Action<bool, Dictionary<Stat, int>, int> effortCompleted )
    {
        bool editingComplete = false;

        void Confirm()
        {
            var effortValues = _trainingChanges.EffortValues.ToDictionary( kvp => kvp.Key, kvp => kvp.Value );
            var remainingPoints = _trainingChanges.RemainingEffortPoints;
            effortCompleted?.Invoke( true, effortValues, remainingPoints );
            editingComplete = true;
        }

        void Discard()
        {
            effortCompleted?.Invoke( false, null, 0 );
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

    public void CycleStatsUp()
    {
        int currentStatIndex = _statCycles.IndexOf( _currentStat );

        if( currentStatIndex < 0 )
            return;

        if( currentStatIndex == 0 )
            currentStatIndex = _statCycles.Count - 1;
        else
            currentStatIndex = Mathf.Clamp( currentStatIndex - 1, 0, _statCycles.Count - 1 );

        _currentStat = _statCycles[currentStatIndex];
        UpdateDisplay();
    }

    public void CycleStatsDown()
    {
        int currentStatIndex = _statCycles.IndexOf( _currentStat );

        if( currentStatIndex < 0 )
            return;

        if( currentStatIndex == _statCycles.Count - 1 )
            currentStatIndex = 0;
        else
            currentStatIndex = Mathf.Clamp( currentStatIndex + 1, 0, _statCycles.Count - 1 );

        _currentStat = _statCycles[currentStatIndex];
        UpdateDisplay();
    }

    public void IncreaseByOne()
    {
        EditEVs( 1 );
    }

    public void IncreaseByFour()
    {
        EditEVs( 4 );
    }

    public void MaxOut()
    {
        EditEVs( 252 );
    }

    public void DecreaseByOne()
    {
        EditEVs( -1 );
    }

    public void DecreaseByFour()
    {
        EditEVs( -4 );
    }

    public void RemoveAll()
    {
        EditEVs( -252 );
    }

    private void EditEVs( int value )
    {
        if( _currentStat == Stat.Accuracy || _currentStat == Stat.CritRatio || _currentStat == Stat.Evasion )
            return;

        _trainingChanges.AssignEVs( _currentStat, value );
        UpdateDisplay();
    }
}
