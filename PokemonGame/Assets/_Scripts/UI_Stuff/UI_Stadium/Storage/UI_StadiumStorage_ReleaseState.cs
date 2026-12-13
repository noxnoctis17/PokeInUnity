using UnityEngine;
using System;

public class UI_StadiumStorage_ReleaseState : MonoBehaviour
{
    [SerializeField] private UI_StadiumStorage _storageScreen;
    [SerializeField] private Button_Basic[] _buttons;
    private int _id;
    private Action OnReleaseExited;

    public void Enter( Button_StadiumStorageSlot slotButton, Action releaseExited )
    {
        gameObject.SetActive( true );
        _buttons[0].Select();

        _id = slotButton.AssignedSlot.CurrentPokemonID;
        OnReleaseExited = releaseExited;
    }

    public void Exit()
    {
        _id = -1;
        OnReleaseExited?.Invoke();
        gameObject.SetActive( false );
    }

    public void YesButton()
    {
        if( _id <= 0 )
        {
            Exit();
            return;
        }

        var pokemon = _storageScreen.Storage.GetPokemonByID( _id );
        _storageScreen.Storage.RemovePokemon( pokemon );

        Exit();
    }

    public void NoButton()
    {
        Exit();
    }
}
