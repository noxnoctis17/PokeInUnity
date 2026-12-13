using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NoxNoctisDev.StateMachine;
using UnityEngine;
using UnityEngine.UI;

public enum OptionMenuType { SwitchPokemon, EvolvePokemon, FollowerPokemon, GiveItem, EditPokemon, Back }
public class UI_PokemonScreen_Pause_ContextMenu : State<MenuManager>
{
    public MenuManager MenuManager { get; private set; }
    [SerializeField] private Button_PartyScreen_Pause_ContextMenu[] _optionButtons;
    [SerializeField] private UI_PokemonScreen _partyScreen;
    private Pokemon _contextPokemon;
    private Pokemon _switchToPokemon;
    private PokemonButton _pkmnButton;
    public UI_PokemonScreen PartyScreen => _partyScreen;
    public Pokemon ContextPokemon => _contextPokemon;
    public Pokemon SwitchToPokemon => _switchToPokemon;

    public override void EnterState( MenuManager menuManager )
    {
        Debug.Log( "EnterState: " + this );
        //--Set State Machine
        MenuManager = menuManager;

        //--Open Menu
        Open();

        //--Select first button
        if( _optionButtons[0].gameObject.activeSelf )
            _optionButtons[0].Select();
        else
            _optionButtons[1].Select();
    }

    public override void ResumeState()
    {
        gameObject.SetActive( true );
        _optionButtons[1].Select();
    }

    public override void PauseState()
    {
        gameObject.SetActive( false );
    }

    public override void ExitState()
    {
        gameObject.SetActive( false );
    }

    public void Initialize( Pokemon pokemon, PokemonButton button )
    {
        _contextPokemon = pokemon;
        _pkmnButton = button;
    }

    private void Open()
    {
        //--Enable appropriate buttons
        SetButtons();

        //--Move to appropriate pokemon first!
        Vector3[] corners = new Vector3[4];
        _pkmnButton.Container.GetWorldCorners( corners );

        var rect = gameObject.GetComponent<RectTransform>().parent as RectTransform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle( rect, RectTransformUtility.WorldToScreenPoint( null, corners[3] ), null, out Vector2 localPoint );
        
        gameObject.GetComponent<RectTransform>().anchoredPosition = localPoint;
        gameObject.SetActive( true );
    }

    public void Close()
    {
        if( _partyScreen.MenuManager.CurrentState == this )
            _partyScreen.MenuManager.Pop();
    }

    private void SetButtons()
    {
        for( int i = 0; i < _optionButtons.Length; i++ )
        {
            if( _optionButtons[i].OptionMenuType == OptionMenuType.EvolvePokemon && !_contextPokemon.CanEvolveByLevelUp )
                continue;
            else
                _optionButtons[i].Setup( _partyScreen, this );
        }
    }

    public void SetSwitchToPokemon( Pokemon pokemon )
    {
        _switchToPokemon = pokemon;
    }

    public void SetButtons_Interactable( bool value )
    {
        foreach( var button in _optionButtons )
        {
            if( button.isActiveAndEnabled )
                button.ThisButton.interactable = value;
        }
    }
}
