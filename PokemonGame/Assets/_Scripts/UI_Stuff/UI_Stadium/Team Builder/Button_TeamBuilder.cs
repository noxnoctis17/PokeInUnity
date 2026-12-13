using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Button_TeamBuilder : Button_Basic
{
    private UI_StadiumTeamBuilderMain _teamBuilder;

    public void Setup( UI_StadiumTeamBuilderMain teamBuilder )
    {
        _teamBuilder = teamBuilder;
    }

    public override void OnBack()
    {
        base.OnBack();
        _teamBuilder.MainMenu.PopState();
    }

    public override void OnCancel( BaseEventData baseEventData )
    {
        base.OnCancel( baseEventData );
        _teamBuilder.MainMenu.PopState();
    }
}
