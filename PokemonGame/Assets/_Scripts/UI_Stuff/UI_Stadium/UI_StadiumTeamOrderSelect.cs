using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using System.Linq;

public class UI_StadiumTeamOrderSelect : MonoBehaviour
{
    private UI_StadiumMainMenu _mainMenu;
    [SerializeField] private StadiumTeamOrderSelectButton[] _leftTeam;
    [SerializeField] private StadiumTeamOrderSelectButton[] _rightTeam;
    [SerializeField] private Button _leftConfirm;
    [SerializeField] private Button _rightConfirm;
    private BattleType _battleType;
    private int _requiredConfirmations;
    private int _currentConfirmations;
    private bool _battleConfirmed;
    public int CurrentSelectionOrder { get; private set; }
    public Action OnTeamOrderChanged;
    public Action<int> OnTeamOrderCountReduced;

    private void OnEnable()
    {
        OnTeamOrderChanged += CheckForConfirmEnabled;
    }

    private void OnDisable()
    {
        OnTeamOrderChanged -= CheckForConfirmEnabled;
    }

    public void IncrementSelectionOrder()
    {
        CurrentSelectionOrder++;
    }

    public void DecrementSelectionOrder()
    {
        CurrentSelectionOrder--;
    }

    public void IncrementConfirmations()
    {
        _currentConfirmations++;

        if( _currentConfirmations >= _requiredConfirmations )
        {
            _battleConfirmed = true;
        }
    }

    public void DecrementConfirmations()
    {
        _currentConfirmations--;
    }

    //--Bottom team is Left, Top team is right
    public async Awaitable Setup( List<Pokemon> bottomTeam, List<Pokemon> topTeam, ControlType bottomControlType, ControlType topControlType, BattleType battleType, UI_StadiumMainMenu mainMenu, Action<List<Pokemon>, List<Pokemon>> teamOrderAssignments )
    {
        _mainMenu = mainMenu;
        _battleType = battleType;

        gameObject.SetActive( false );
        _leftConfirm.gameObject.SetActive( false );
        _rightConfirm.gameObject.SetActive( false );
        
        CurrentSelectionOrder = 0;
        _requiredConfirmations = 0;
        _currentConfirmations = 0;

        if( bottomControlType == ControlType.Player )
            _requiredConfirmations++;

        if( topControlType == ControlType.Player )
            _requiredConfirmations++;

        for( int i = 0; i< _leftTeam.Length; i++ )
        {
            _leftTeam[i].gameObject.SetActive( false );

            if( i <= bottomTeam.Count - 1 && bottomTeam[i] != null )
            {
                _leftTeam[i].Setup( this, bottomTeam[i], bottomControlType );
                _leftTeam[i].gameObject.SetActive( true );
            }
        }

        for( int i = 0; i< _rightTeam.Length; i++ )
        {
            _rightTeam[i].gameObject.SetActive( false );

            if( i <= topTeam.Count - 1 && topTeam[i] != null )
            {
                _rightTeam[i].Setup( this, topTeam[i], topControlType );
                _rightTeam[i].gameObject.SetActive( true );
            }
        }

        await Awaitable.NextFrameAsync();
        gameObject.SetActive( true );

        await _mainMenu.RequestFadeFromBlack();
        _leftTeam[0].ThisButton.Select();

        await ExtensionMethods.WaitUntil( () => _battleConfirmed );

        //--Assign teams here
        List<Pokemon> finalBottomTeam = new();
        _leftTeam = _leftTeam.OrderBy( s => s.CurrentSelectionNumber ).ToArray();
        for( int i = 0; i < _leftTeam.Length; i++ )
        {
            if( _leftTeam[i].Selected )
                finalBottomTeam.Add( _leftTeam[i].Pokemon );
        }

        List<Pokemon> finalTopTeam = new();
        _rightTeam = _rightTeam.OrderBy( s => s.CurrentSelectionNumber ).ToArray();
        for( int i = 0; i < _rightTeam.Length; i++ )
        {
            if( _rightTeam[i].Selected )
                finalTopTeam.Add( _rightTeam[i].Pokemon );
        }

        await Awaitable.NextFrameAsync();
        gameObject.SetActive( false );

        teamOrderAssignments?.Invoke( finalBottomTeam, finalTopTeam );
    }

    private void CheckForConfirmEnabled()
    {
        //--now all we need to do is actually handle adding and removing selected pokemon to the list we are going to
        //--feed to each trainer appropriately! currently there is a weird bug in which the party screen has access to the other trainer's team
        //-don't know what the fuck that is about but it needs to be fixed --10/14/26

        if( CurrentSelectionOrder <= 0 )
        {
            _leftConfirm.gameObject.SetActive( false );
            return;
        }

        if( _battleType == BattleType.TrainerSingles ) //--We will actually need to replace the singular CurrentSelectionOrder to account for two separate team trackers for pvp!
        {
            if( CurrentSelectionOrder > 0 )
                _leftConfirm.gameObject.SetActive( true );
        }

        if( _battleType == BattleType.TrainerDoubles ) //--We will actually need to replace the singular CurrentSelectionOrder to account for two separate team trackers for pvp!
        {
            if( CurrentSelectionOrder >= 2 )
                _leftConfirm.gameObject.SetActive( true );
        }
    }
}
