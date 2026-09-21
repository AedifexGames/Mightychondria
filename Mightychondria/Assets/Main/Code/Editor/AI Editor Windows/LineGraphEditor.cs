using UnityEditor;

[CustomEditor(typeof(LineGraph))]
public class LineGraphEditor : Editor
{
    private LineGraph graph;

    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();
        GraphEditor graphTest = (GraphEditor)target;

        if (graph == null)
        {
            graph = new LineGraph("test plotting graph", graphTest.);
        }
        else
        {
            graph.UpdateGraphData(graphTest.graphData);
        }

        graph.DrawLineGraph(this);
    }
}
