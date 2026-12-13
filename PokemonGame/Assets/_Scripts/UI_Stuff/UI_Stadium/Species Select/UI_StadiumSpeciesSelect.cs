using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class UI_StadiumSpeciesSelect : MonoBehaviour
{
    private const int ITEMS_IN_VIEWPORT = 8;
    private const int ITEMS_LEFT_BEFORE_SCROLL = 1;
    [SerializeField] private Button_SpeciesSelect _speciesSelectPrefab;
    [SerializeField] private Transform _speciesListContainer;
    private List<PokemonSO> _speciesList;
    private List<Button_SpeciesSelect> _speciesSelectButtons;
    private bool _initialized;
    public UI_StadiumTrainAPokemon TrainMenu { get; private set; }
    public Action<PokemonSO> OnSpeciesChosen;
    public Action<Button_SpeciesSelect> OnSelectionUpdated;

    private void SubscribeToEvents()
    {
        OnSelectionUpdated += HandleScrolling;
        GlobalReferences.Instance.PlayerInput.UI.SortPokemonBy.performed += DisplaySortOptions;
    }

    private void UnsubscribeFromEvents()
    {
        OnSelectionUpdated -= HandleScrolling;
        GlobalReferences.Instance.PlayerInput.UI.SortPokemonBy.performed -= DisplaySortOptions;
    }

    public void Setup( UI_StadiumTrainAPokemon trainMenu )
    {
        gameObject.SetActive( false );

        if( !_initialized )
        {
            TrainMenu = trainMenu;

            _speciesList = new();
            _speciesList = PokemonDB.RequestAllSpecies();

            _speciesSelectButtons = new();
            _speciesListContainer.gameObject.SetActive( false );

            for( int i = 0; i < _speciesList.Count; i++ )
            {
                var species = _speciesList[i];
                Button_SpeciesSelect selection = Instantiate( _speciesSelectPrefab, Vector3.zero, Quaternion.identity, _speciesListContainer );
                selection.Setup( this, species );
                _speciesSelectButtons.Add( selection );
            }

            _initialized = true;
        }

        _speciesListContainer.gameObject.SetActive( true );
    }

    public void Enter()
    {
        SubscribeToEvents();
        gameObject.SetActive( true );
        _speciesSelectButtons[0].ThisButton.Select();
    }

    public void Exit( bool resume = true )
    {
        UnsubscribeFromEvents();
        gameObject.SetActive( false );

        if( resume )
            TrainMenu.Resume();
    }

    public void Cleanup()
    {
        _speciesList.Clear();

        for( int i = _speciesSelectButtons.Count - 1; i > 0; i-- )
            Destroy( _speciesSelectButtons[i] );

        _speciesList = null;
        _speciesSelectButtons = null;

        _initialized = false;
    }

    private void HandleScrolling( Button_SpeciesSelect selected )
    {
        #if !UNITY_ANDROID

        if( selected == _speciesSelectButtons[0] )
            return;
            
        var currentPosition = selected.RectTransform.localPosition.y;
        var startScrollingPosition = ITEMS_IN_VIEWPORT - ITEMS_LEFT_BEFORE_SCROLL;
        float scrollPosition = currentPosition - startScrollingPosition * -selected.RectHeight;
        _speciesListContainer.localPosition = new Vector2( _speciesListContainer.localPosition.x, -scrollPosition );

        #endif
    }

    private void DisplaySortOptions( InputAction.CallbackContext context )
    {
        
    }

    public void CloseSortOptions()
    {
        
    }

    public void SortByName()
    {
        
    }

    public void SearchFor( string text )
    {
        
    }

    public void DisplayOnlyType( PokemonType type )
    {
        
    }

    public void SortByStat( Stat stat )
    {
        
    }
}
