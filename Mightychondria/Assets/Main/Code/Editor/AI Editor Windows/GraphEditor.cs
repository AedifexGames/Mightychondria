using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;


public class GraphEditor : EditorWindow
{
    [MenuItem("Window/UI Toolkit/GraphEditor")]
    public static void ShowExample()
    {
        GraphEditor wnd = GetWindow<GraphEditor>();
        wnd.titleContent = new GUIContent("GraphEditor");
    }

    public void CreateGUI()
    {
        // Each editor window contains a root VisualElement object
        VisualElement root = rootVisualElement;
    }
}