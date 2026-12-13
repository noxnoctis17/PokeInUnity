using UnityEngine;
using UnityEngine.EventSystems;
using System;
using System.Collections.Generic;

public class Button_TrainPokemon : Button_Basic
{
    private UI_StadiumTrainAPokemon _trainMenu;

    public void Setup( UI_StadiumTrainAPokemon trainMenu )
    {
        _trainMenu = trainMenu;
    }

    public override void OnCancel( BaseEventData baseEventData )
    {
        base.OnSubmit( baseEventData );
        _trainMenu.Exit();
    }

    public override void OnBack()
    {
        base.OnBack();
        _trainMenu.Exit();
    }
}
