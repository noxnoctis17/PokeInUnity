using System.Collections;
using NoxNoctisDev.StateMachine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class UI_BagScreen_UseItemState : State<MenuManager>
{
    public MenuManager MenuManager;
    [SerializeField] private UI_BagScreen _bagScreen;
    private PokemonButton[] _pkmnButtons;
    private PartyDisplayContext _originalContext;
    public Button_Basic LastButton { get; private set; }
    
    public override void EnterState( MenuManager owner )
    {
        //--State Machine
        MenuManager = owner;

        //--Party Display
        _originalContext = _bagScreen.PartyDisplay.PartyDisplayContext;
        _bagScreen.SetPartyDisplayContext( PartyDisplayContext.UseItemState );

        //--Events
        GameEvents.OnDialogueStateEntered                           += PauseState;
        GameEvents.OnDialogueStateExited                            += ResumeState;
        EvolutionManager.Instance.OnEvolutionStateEntered           += PauseState;
        EvolutionManager.Instance.OnEvolutionStateExited            += ResumeState;
        GlobalReferences.Instance.PlayerInput.UI.Navigate.performed += SelectLastOnEmptyNavigate;

        //--Button Array
        _pkmnButtons = _bagScreen.PartyDisplay.PokemonButtons;

        var itemCategory = _bagScreen.ItemSelected.ItemSO.ItemCategory;

        if( itemCategory == ItemCategory.Training )
        {
            if( _bagScreen.ItemSelected.ItemSO is EvolutionItemsSO )
                _bagScreen.PartyDisplay.RaiseEvolutionItemSelected( _bagScreen.ItemSelected, true );
        }

        if( itemCategory == ItemCategory.TM )
            _bagScreen.PartyDisplay.RaiseTMSelected( _bagScreen.ItemSelected, true );

        //--Select Initial Button;
        LastButton = _pkmnButtons[0];
        _bagScreen.PartyDisplay.SetPartyButtons_Interactable( true );
        LastButton.Select();
    }

    public override void ResumeState()
    {
        _bagScreen.PartyDisplay.SetPartyButtons_Interactable( true );
        LastButton.Select();
    }

    public override void PauseState()
    {
        _bagScreen.PartyDisplay.SetPartyButtons_Interactable( false );
    }

    public override void ExitState()
    {
        Debug.Log( $"{this} ExitState()" );

        //--Party Display
        _originalContext = PartyDisplayContext.None;
        _bagScreen.SetPartyDisplayContext( _originalContext );

        //--Events
        GameEvents.OnDialogueStateEntered                           -= PauseState;
        GameEvents.OnDialogueStateExited                            -= ResumeState;
        EvolutionManager.Instance.OnEvolutionStateEntered           -= PauseState;
        EvolutionManager.Instance.OnEvolutionStateExited            -= ResumeState;
        GlobalReferences.Instance.PlayerInput.UI.Navigate.performed -= SelectLastOnEmptyNavigate;

        if( _bagScreen.ItemSelected != null )
        {
            var itemCategory = _bagScreen.ItemSelected.ItemSO.ItemCategory;

            if( itemCategory == ItemCategory.Training )
            {
                if( _bagScreen.ItemSelected.ItemSO is EvolutionItemsSO )
                    _bagScreen.PartyDisplay.RaiseEvolutionItemSelected( _bagScreen.ItemSelected, false );
            }

            if( itemCategory == ItemCategory.TM )
                _bagScreen.PartyDisplay.RaiseTMSelected( _bagScreen.ItemSelected, false );
        }
        else if( _bagScreen.ItemSelected == null )
        {
            _bagScreen.PartyDisplay.RaiseEvolutionItemSelected( null, false );
            _bagScreen.PartyDisplay.RaiseTMSelected( null, false );
        }

        _bagScreen.PartyDisplay.SetPartyButtons_Interactable( false );
    }

    private void SelectLastOnEmptyNavigate( InputAction.CallbackContext context )
    {
        if( EventSystem.current.currentSelectedGameObject != null )
            return;
        
        Vector2 direction = context.ReadValue<Vector2>();

        if( direction.y > 0 || direction.y < 0 )
        {
            Debug.LogError( $"Attempting to reselect last button on empty navigate... ... ..." );
            LastButton.Select();
        }
    }
}
