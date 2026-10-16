using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Eflatun.SceneReference;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DG.Tweening;

public class GameInitiator : MonoBehaviour
{
    [SerializeField] private bool _freeRoamTesting;
    [SerializeField] private bool _stadiumTesting;
    [SerializeField] private SceneReference _sceneReference;
    [SerializeField] private Image _loadingScreen;
    [SerializeField] private GameObject _loadingScreenContainer;
    public string SceneName => _sceneReference.Name;

    private async void OnEnable()
    {
        // if( _stadiumTesting )
            // return;
        
        _loadingScreenContainer.SetActive( true );
        
        await Init();
    }

    private async Awaitable Init()
    {
        //--Load Essential Gameplay Scene
        if( !_freeRoamTesting )
            await SceneManager.LoadSceneAsync( SceneName, LoadSceneMode.Additive );

        var gameplayScene = SceneManager.GetSceneByName( SceneName );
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
        await InitializeInactives();

        if( _freeRoamTesting )
            GameStateController.Instance.StartFreeRoam();
        else
            GameStateController.Instance.StartTitleScreen();

        await _loadingScreen.DOFade( 0f, 5f ).AsyncWaitForCompletion();
    }

    private async Awaitable InitializeInactives()
    {
        var partyDisplays = FindObjectsByType<PartyDisplay>( FindObjectsInactive.Include, FindObjectsSortMode.None );
        var bagDisplays = FindObjectsByType<BagDisplay>( FindObjectsInactive.Include, FindObjectsSortMode.None );

        //--Party Displays
        foreach( var obj in partyDisplays )
            obj.Init();

        //--Bag Displays
        foreach( var obj in bagDisplays )
            obj.Init();

        await Awaitable.EndOfFrameAsync();
    }
}
