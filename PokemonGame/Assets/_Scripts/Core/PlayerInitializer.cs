using UnityEngine;

public class PlayerInitializer : MonoBehaviour
{
    //--This class will need to handle initializing the player based on the game mode
    //--Free roam game mode will need to initialize things like inventory and the party screen
    //--The stadium mode will need its own set of things to handle for player access.

    //--It may be worthwhile having a player prefab for each game mode.
    //--Though, realistically, the "player" doesn't exactly exist in the stadium mode
    //--They just gain menu control and occupy the bottom slot during a player vs cpu battle
    //--player vs player battles can just let players choose top/bottom trainer slot.

    //--So the plan for now is to start building out the stadium mode. make sure we can navigate the menus while the player object is inactive.
    //--And see how far into the mode itself we can get without the player object active. it should be entirely.
    //--then we can focus on decoupling certain things such as the party screen from requiring the player to be active
    //--the party screen and bag screen systems will need a major refactor anyway. but we can do that when we get there.
    //--09/29/26
}
