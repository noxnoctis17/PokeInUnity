using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class UI_TitleScreen : MonoBehaviour
{
    public SceneHandler SceneHandler { get; private set; }

    [SerializeField] private Button _freeRoamButton;
    [SerializeField] private Button _stadiumButton;
    [SerializeField] private Button _optionsButton;
    [SerializeField] private Button _quitButton;
    [SerializeField] private Image _fade;
    [SerializeField] private GameObject _playerPlatform;

    private Button[] _buttons;
    private Button _initialButton;
    public Button LastButton { get; private set; }

    private void OnEnable()
    {
        SceneHandler = SceneHandler.Instance;

        _buttons = new Button[]{ _freeRoamButton, _stadiumButton, _optionsButton, _quitButton };

        foreach( var b in _buttons)
        {
            if( b.TryGetComponent<UI_TitleScreenSceneLoaderButton>( out var tsslb ) )
                tsslb.Setup( this );
        }

        _initialButton = _freeRoamButton;
        StartCoroutine( SetInitialButton() );
    }

    public void LoadScene( SceneDetails scene )
    {
        StartCoroutine( LoadGameMode( scene ) );
    }

    public IEnumerator LoadOverworld()
    {
        yield return null;
        yield return _fade.DOFade( 255, 2f ).WaitForCompletion();

        yield return SceneHandler.LoadOverworld();
        yield return null;

        GameStateController.Instance.StartFreeRoam();
        gameObject.SetActive( false );

        yield return _fade.DOFade( 0, 2f ).WaitForCompletion();
        yield return null;

        _playerPlatform.SetActive( false );
    }

    private IEnumerator LoadGameMode( SceneDetails scene )
    {
        yield return null;
        yield return _fade.DOFade( 255, 2f ).WaitForCompletion();

        scene.LoadSceneAdditively();
        yield return null;

        gameObject.SetActive( false );

        yield return _fade.DOFade( 0, 2f ).WaitForCompletion();
        yield return null;

        _playerPlatform.SetActive( false );
    }

    private IEnumerator SetInitialButton()
    {
        yield return new WaitForSeconds( 0.15f );
        if( LastButton != null )
            SelectMemoryButton();
        else{
            SetMemoryButton( _initialButton );
        }
    }

    public void SetMemoryButton( Button lastButton )
    {
        LastButton = lastButton;
        SelectMemoryButton();
    }

    private void SelectMemoryButton()
    {
        LastButton.Select();
    }

    public void ClearMemoryButton()
    {
        LastButton = null;
        _initialButton.Select();
    }
}
