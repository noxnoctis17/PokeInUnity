using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Eflatun.SceneReference;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneHandler : MonoBehaviour
{
    public static SceneHandler Instance;
    [SerializeField] private SceneDetails _stadiumScene;
    [SerializeField] private SceneDetails _gameplayScene;
    [SerializeField] private List<SceneDetails> _overworldScenes;
    [SerializeField] private List<SceneDetails> _indoorScenes;
    public SceneDetails ActiveScene { get; private set; }
    public SceneDetails StadiumScene => _stadiumScene;
    public SceneDetails GameplayScene => _gameplayScene;
    public List<SceneDetails> OverworldScenes => _overworldScenes;

    private void Awake()
    {
        Instance = this;
        SceneEvents.OnNewActiveScene += SetActiveScene;
    }

    private void OnDisable()
    {
        SceneEvents.OnNewActiveScene -= SetActiveScene;
    }

    private void SetActiveScene( SceneDetails scene )
    {
        ActiveScene = scene;
    }

    public IEnumerator LoadOverworld( SceneDetails indoorScene = null )
    {
        if( indoorScene != null )
            SceneManager.UnloadSceneAsync( indoorScene.SceneName );

        foreach( var scene in _overworldScenes )
        {
            scene.LoadSceneAdditively();
        }

        yield return null;
    }

    public IEnumerator LoadIndoorScene( SceneDetails scene )
    {

        foreach( var overworldScene in _overworldScenes )
        {
            overworldScene.UnloadScene();
        }

        scene.LoadSceneAdditively();

        yield return null;
    }

    public List<SavableEntity> GetSceneSavables( SceneDetails sceneDetails )
    {
        var thisScene = SceneManager.GetSceneByName( sceneDetails.SceneName );
        var savableEntities = FindObjectsByType<SavableEntity>( FindObjectsSortMode.None ).Where( s => s.gameObject.scene == thisScene ).ToList();

        return savableEntities;
    }
}
