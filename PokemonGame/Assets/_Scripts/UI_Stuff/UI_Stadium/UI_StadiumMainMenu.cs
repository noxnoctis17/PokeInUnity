using System.Collections.Generic;
using NoxNoctisDev.StateMachine;
using UnityEngine;
using UnityEngine.UI;
using System;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;

public enum StadiumMenuStates { Base, GymLeaderCastle, WorldTournament, Storage, TeamBuilder, FreeBattle }
public enum StadiumBattleType { None, Singles, Doubles }
public enum StadiumParticipants { None, Player, CPU }
public class UI_StadiumMainMenu : MonoBehaviour
{
    //--State Machine--
    public StateStackMachine<UI_StadiumMainMenu> StateMachine { get; private set; }
    public Dictionary<StadiumMenuStates, State<UI_StadiumMainMenu>> MenuStates { get; private set; }

    //--States--
    [SerializeField] private Image _fadeToBlack;
    [SerializeField] private UI_StadiumTeamSelect _teamDisplay;
    [SerializeField] private UI_StadiumMenu_BaseState _baseState;
    [SerializeField] private UI_StadiumMenu_FreeBattleState _freeBattleState;

    //--Managers
    [SerializeField] private StadiumBattleManager _battleManager;
    [SerializeField] private StadiumArenaManager _arenaManager;
    
    //--Public--
    public PlayerInput PlayerInput { get; private set; }
    public Action<Button> OnMainMenuButtonPressed;
    public Action OnTeamSelectStateEnded;
    public StadiumBattleManager BattleManager => _battleManager;
    public StadiumArenaManager ArenaManager => _arenaManager;

    private void Start()
    {
        //--State Machine
        StateMachine = new( this );

        MenuStates = new() //--Replace new() states with specific states that inherit PlainState
        {
            { StadiumMenuStates.Base, _baseState },
            // { StadiumMenuStates.GymLeaderCastle, new() },
            // { StadiumMenuStates.WorldTournament, new() },
            // { StadiumMenuStates.Storage, new() }, //--I may have some generic menu items such as Effort Value Editor that will be reusable here --09/30/26
            // { StadiumMenuStates.TeamBuilder, new() }, //--I may have some generic menu items such as Effort Value Editor that will be reusable here --09/30/26
            { StadiumMenuStates.FreeBattle, _freeBattleState },
        };

        //--Reference Gathering
        PlayerInput = GlobalReferences.Instance.PlayerInput;
        
        PushState( StadiumMenuStates.Base ); //--may need a base state
    }

    private void OnDisable()
    {
        StateMachine = null;
        MenuStates.Clear();
    }

    public void PushState( StadiumMenuStates state )
    {
        StateMachine.Push( MenuStates[state] );
    }

    public void PopState()
    {
        StateMachine.Pop();
    }

    public void BeginTeamSelectState( Action<StadiumTeam> teamSelectCallback )
    {
        //--Stadium Main Menu has a function of the same name that gets called by its sub menu/sub mode's main menues.
        //--Team Selection is a shared menu, so it is handled by the Stadium Mode's main menu, which all sub menus are states of.
        //--So any sub mode that requires team selection "requests" the team select state from the main menu, which then executes
        //--this function, passing along that particular game mode's teamSelectCallback

        _teamDisplay.gameObject.SetActive( true );
        _teamDisplay.EnterTeamSelect( teamSelectCallback );
    }

    public async Awaitable RequestFadeToBlack( float duration = 0.25f )
    {
        _fadeToBlack.gameObject.SetActive( false );
        Color blackHidden = new( 0f, 0f, 0f, 0f );
        _fadeToBlack.color = blackHidden;
        _fadeToBlack.gameObject.SetActive( true );

        await _fadeToBlack.DOFade( 1, duration ).AsyncWaitForCompletion();
        await Awaitable.EndOfFrameAsync();
    }

    public async Awaitable RequestFadeFromBlack( float duration = 0.25f )
    {
        await _fadeToBlack.DOFade( 0, duration ).AsyncWaitForCompletion();
        await Awaitable.EndOfFrameAsync();
    }
}
