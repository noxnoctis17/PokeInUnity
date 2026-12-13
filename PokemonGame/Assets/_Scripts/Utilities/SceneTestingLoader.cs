#if UNITY_EDITOR
using System.Collections;
using EasyButtons;
using UnityEditor.SceneManagement;
using UnityEngine;

public class SceneTestingLoader : MonoBehaviour
{
    [SerializeField] private SceneHandler _sceneManager;
    [SerializeField] private bool _standardTesting; //--Check this to simply start in InitiaTown with adjacent routes loaded

    private void OnEnable()
    {
        if( _standardTesting )
            StartCoroutine( LoadOverworld() );
    }

    //--Open refers to in-editor. Load refers to in-game.
    [Button]
    private void OpenGameplayScene()
    {
        EditorSceneManager.OpenScene( _sceneManager.GameplayScene.SceneReference.Path, OpenSceneMode.Additive );
    }

    [Button]
    private void OpenStadiumScene()
    {
        EditorSceneManager.OpenScene( _sceneManager.StadiumScene.SceneReference.Path, OpenSceneMode.Additive );
    }

    [Button]
    private void OpenGameplayAndStadiumScene()
    {
        EditorSceneManager.OpenScene( _sceneManager.GameplayScene.SceneReference.Path, OpenSceneMode.Additive );
        EditorSceneManager.OpenScene( _sceneManager.StadiumScene.SceneReference.Path, OpenSceneMode.Additive );
    }

    [Button]
    private void OpenOverworldAndGameplay()
    {
        EditorSceneManager.OpenScene( _sceneManager.GameplayScene.SceneReference.Path, OpenSceneMode.Additive );

        foreach( var scene in _sceneManager.OverworldScenes )
        {
            EditorSceneManager.OpenScene( scene.SceneReference.Path, OpenSceneMode.Additive );
        }
    }

    [Button]
    private void OpenOverworld()
    {
        foreach( var scene in _sceneManager.OverworldScenes )
        {
            EditorSceneManager.OpenScene( scene.SceneReference.Path, OpenSceneMode.Additive );
        }
    }

    [Button]
    private void CloseOverworld()
    {
        foreach( var scene in _sceneManager.OverworldScenes )
        {
            EditorSceneManager.CloseScene( scene.SceneReference.LoadedScene, true );
        }
    }

    private IEnumerator LoadOverworld()
    {
        yield return _sceneManager.LoadOverworld();
    }
}
#endif