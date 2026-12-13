using UnityEditor;
using UnityEngine;

[CustomEditor( typeof(Button_Basic), true )]
public class BasicButtonInspector : Editor
{
    
    public override void OnInspectorGUI()
    {
        var button = (Button_Basic)target;

        if( GUILayout.Button("Setup Button", GUILayout.Height( 40 ) ) )
            button.SetupButton();

        base.OnInspectorGUI();
    }
    
}
