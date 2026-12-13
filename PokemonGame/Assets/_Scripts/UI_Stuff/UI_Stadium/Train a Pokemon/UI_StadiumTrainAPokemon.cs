using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class UI_StadiumTrainAPokemon : MonoBehaviour
{
    public UI_StadiumMainMenu MainMenu { get; private set; }
    [SerializeField] private Image _bg;
    [SerializeField] private Image _bgFade;
    [SerializeField] private GameObject _storageContainer;
    [SerializeField] private GameObject _buttonContainer;
    [SerializeField] private Button_TrainPokemon _createNewPokemonButton;
    [SerializeField] private Button_TrainPokemon _editExistingPokemonButton;
    [SerializeField] private Button_TrainPokemon _backButton;
    [SerializeField] private UI_StadiumSpeciesSelect _speciesSelect;
    [SerializeField] private UI_StadiumTrainingScreen _trainingScreen;
    private StadiumStorage _storage;
    private Selectable _initialButton;
    public Action OnTrainPokemonExited;

    public async void Enter( UI_StadiumMainMenu mainMenu, Action onExit )
    {
        _trainingScreen.OnTrainingScreenExited += Resume;
        OnTrainPokemonExited = onExit;

        MainMenu = mainMenu;
        _storage = MainMenu.PokemonStorage;
        _storage.RequestLoadStorage();

        _createNewPokemonButton.Setup( this );
        _editExistingPokemonButton.Setup( this );
        _backButton.Setup( this );
        
        _bg.DOFade( 0f, 0f );
        _bgFade.DOFade( 0f, 0f );
        _storageContainer.SetActive( false );
        HideMainButtons();
        _speciesSelect.gameObject.SetActive( false );
        _speciesSelect.Setup( this );

        gameObject.SetActive( true );

        await Awaitable.WaitForSecondsAsync( 0.25f );
        await _bg.DOFade( 1f, 1f ).AsyncWaitForCompletion();

        await Awaitable.WaitForSecondsAsync( 0.25f );

        await Awaitable.WaitForSecondsAsync( 0.25f );
        await _bgFade.DOFade( 0.9f, 1f ).AsyncWaitForCompletion();

        await Awaitable.WaitForSecondsAsync( 0.25f );
        _buttonContainer.SetActive( true );

        _initialButton = _createNewPokemonButton.ThisButton;
        await Awaitable.NextFrameAsync();
        _initialButton.Select();
    }

    public void Exit()
    {
        _trainingScreen.OnTrainingScreenExited -= Resume;
        OnTrainPokemonExited?.Invoke();

        _speciesSelect.Cleanup();
        _storage.RequestUnloadStorage();
        gameObject.SetActive( false );
    }

    public void Resume()
    {
        ShowMainButtons();
    }

    private void ShowMainButtons()
    {
        _buttonContainer.gameObject.SetActive( true );
        _createNewPokemonButton.ThisButton.Select();
    }

    public void HideMainButtons()
    {
        _buttonContainer.gameObject.SetActive( false );
    }

    public async void CreateNewPokemon()
    {
        HideMainButtons();

        bool speciesSelectComplete = false;
        PokemonSO selectedSpecies = null;

        void AwaitSpeciesSelection( PokemonSO pokeSO )
        {
            selectedSpecies = pokeSO;
            speciesSelectComplete = true;
        }

        _speciesSelect.OnSpeciesChosen += AwaitSpeciesSelection;
        _speciesSelect.Enter();

        await ExtensionMethods.WaitUntil( () => speciesSelectComplete );

        _speciesSelect.OnSpeciesChosen -= AwaitSpeciesSelection;

        await Awaitable.NextFrameAsync();

        if( selectedSpecies != null )
        {
            _speciesSelect.Exit( false );
            //--Trigger create new TrainerPokemon, enter training menu
            TrainerPokemon newPokemon = new( selectedSpecies );
            _trainingScreen.Enter( newPokemon, true );
        }
        else
        {
            _speciesSelect.Exit();
        }
    }

    public void VisitStorage()
    {
        HideMainButtons();

        var storageState = MainMenu.GetStateClass( StadiumMenuStates.Storage ) as UI_StadiumStorage;
        storageState.OnStorageExited += ReturnFromStorage;

        MainMenu.PushState( StadiumMenuStates.Storage );

        //--right now when we leave storage after loading it this way, it unloads itself. we don't actually
        //--want storage to be unloaded until after we've left the Train A Pokemon state, and really, maybe not even
        //--until after we've returned to the main menu. perhaps we can leave storage unloading to the "resume" function
        //--on the main menu's base state, rather than letting the storage unload itself every time it's exited.
    }

    private void ReturnFromStorage()
    {
        var storageState = MainMenu.GetStateClass( StadiumMenuStates.Storage ) as UI_StadiumStorage;
        storageState.OnStorageExited -= ReturnFromStorage;

        Resume();
    }
}
