using UnityEngine;
using Eflatun.SceneReference;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DG.Tweening;

public class BootstrapInitializer : MonoBehaviour
{
    [SerializeField] private GlobalReferences _globalRefs;
    [SerializeField] private ControlSchemeManager _controlSchemeManager;
    [SerializeField] private bool _freeRoamTesting;
    [SerializeField] private bool _stadiumTesting;
    [SerializeField] private SceneReference _gameplaySceneRef;
    [SerializeField] private Image _loadingScreen;
    [SerializeField] private GameObject _loadingScreenContainer;
    public string GameplaySceneName => _gameplaySceneRef.Name;

    private async void OnEnable()
    {   
        _loadingScreenContainer.SetActive( true );
        await Init();
    }

    private async Awaitable Init()
    {
        _globalRefs.gameObject.SetActive( true );
        
        await Awaitable.NextFrameAsync();

        _controlSchemeManager.Initialize();

        //--Load Essential Gameplay Scene
        if( !_freeRoamTesting )
        {
            await SceneManager.LoadSceneAsync( GameplaySceneName, LoadSceneMode.Additive );
        }

        var gameplayScene = SceneManager.GetSceneByName( GameplaySceneName );
        SceneManager.SetActiveScene( gameplayScene );

        TypeColorsDB.Init();
        SevereConditionsDB.Init();
        VolatileConditionsDB.Init();
        TransientConditionsDB.Init();
        BindingConditionsDB.Init();
        WeatherConditionsDB.Init();
        TerrainDB.Init();
        PokemonDB.Init();
        ItemsDB.Init();
        MoveDB.Init();

        await Awaitable.EndOfFrameAsync();

        if( _freeRoamTesting )
            GameStateController.Instance.StartCampaign();
        else if( _stadiumTesting )
            GameStateController.Instance.StartStadium();
        else
            GameStateController.Instance.StartTitleScreen();

        await Awaitable.EndOfFrameAsync();
        await Awaitable.EndOfFrameAsync();

        await _loadingScreen.DOFade( 0f, 5f ).AsyncWaitForCompletion();
    }
}
