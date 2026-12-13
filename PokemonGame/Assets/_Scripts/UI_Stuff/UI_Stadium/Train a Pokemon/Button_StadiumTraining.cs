using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Button_StadiumTraining : Button_Basic
{
    [SerializeField] private StadiumTrainingState _buttonFunction;
    [SerializeField] private Stat _stat = Stat.None;
    [SerializeField] private Image _fieldBG;
    private ColorBlock _defaultColorBlock;
    private Color _ogColor;
    private UI_StadiumTrainingScreen _trainingScreen;
    private MoveButton_Summary _moveButtonSummary;
    private int _moveSlotIndex;
    public Stat Stat => _stat;
    public StadiumTrainingState ButtonFunction => _buttonFunction;
    public UI_StadiumTrainingScreen TrainingScreen => _trainingScreen;
    
    public void Setup( UI_StadiumTrainingScreen trainingScreen )
    {
        _trainingScreen = trainingScreen;

        if( Initialized )
            _defaultColorBlock = ThisButton.colors;
        else
        {
            Initialize();
            _defaultColorBlock = ThisButton.colors;
        }

        if( _fieldBG != null )
            _ogColor = _fieldBG.color;

        if( _buttonFunction == StadiumTrainingState.Moves )
        {
            TryGetComponent( out _moveButtonSummary );
            _moveSlotIndex = System.Array.IndexOf( _trainingScreen.MoveSlots, _moveButtonSummary );

            if( _moveSlotIndex < _trainingScreen.CurrentPokemon.Moves.Count && _trainingScreen.CurrentPokemon.Moves[_moveSlotIndex] != null )
                _moveButtonSummary.AssignMoveSO( _trainingScreen.CurrentPokemon.Moves[_moveSlotIndex] );
        }
    }

    public override void OnSelect( BaseEventData baseEventData )
    {
        base.OnSelect( baseEventData );

        if( _fieldBG != null && ButtonStyle != null )
            _fieldBG.color = ButtonStyle.Colors.selectedColor;
    }

    public override void OnDeselect( BaseEventData baseEventData )
    {
        base.OnDeselect( baseEventData );

        if( _fieldBG != null )
            _fieldBG.color = _ogColor;
    }

    public override void OnSubmit( BaseEventData baseEventData )
    {
        base.OnSubmit( baseEventData );

        _trainingScreen.OnEditorButtonPressed?.Invoke( ThisButton );

        switch( _buttonFunction )
        {
            case StadiumTrainingState.Name:
                _trainingScreen.EnterTrainingState( StadiumTrainingState.Name ); //--Completed, 10/26/26
            break;

            case StadiumTrainingState.Nature:
                _trainingScreen.EnterTrainingState( StadiumTrainingState.Nature );
            break;

            case StadiumTrainingState.Ability:
                _trainingScreen.EnterTrainingState( StadiumTrainingState.Ability );
            break;

            case StadiumTrainingState.Item:
                _trainingScreen.EnterTrainingState( StadiumTrainingState.Item );
            break;

            case StadiumTrainingState.Level:
                _trainingScreen.ToggleLevel(); //--Simple toggles, don't require formal training states
            break;

            case StadiumTrainingState.Ball:
                _trainingScreen.EnterTrainingState( StadiumTrainingState.Ball );
            break;

            case StadiumTrainingState.Gender:
                _trainingScreen.ToggleGender(); //--Simple toggles, don't require formal training states
            break;

            case StadiumTrainingState.Shiny:
                _trainingScreen.ToggleShiny(); //--Simple toggles, don't require formal training states
            break;

            case StadiumTrainingState.EffortValues:
                _trainingScreen.EnterTrainingState( StadiumTrainingState.EffortValues, stat: _stat );
            break;

            case StadiumTrainingState.Moves:
                _trainingScreen.EnterTrainingState( StadiumTrainingState.Moves, moveSlotIndex: _moveSlotIndex );
            break;

            case StadiumTrainingState.ConfirmTraining:
                _trainingScreen.EnterTrainingState( StadiumTrainingState.ConfirmTraining );
            break;
        }
    }

    public override void OnCancel( BaseEventData eventData )
    {
        base.OnCancel( eventData );

        //--State Dependent. Training Screen should be brought back to base state.
        //--If it's already in base state, it should ask to save, and proceed with closing the pokemon and returning to storage from there.
        if( _trainingScreen.State != StadiumTrainingState.None )
            _trainingScreen.ExitCurrentState();
        else
            _trainingScreen.Exit();
    }

    public void SetColorBlock( ColorBlock block, bool returnToDefault = false )
    {
        if( returnToDefault )
        {
            ThisButton.colors = _defaultColorBlock;

            if( _fieldBG != null )
                _fieldBG.color = _ogColor;
        }
        else
        {
            ThisButton.colors = block;

            if( _fieldBG != null )
                _fieldBG.color = block.normalColor;
        }
    }
}
