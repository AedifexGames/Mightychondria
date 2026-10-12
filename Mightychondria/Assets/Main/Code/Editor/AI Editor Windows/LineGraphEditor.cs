using UnityEditor;

namespace QuickEditor.Graphic
{
    [CustomEditor(typeof(LineGraphTest))]
    public class LineGraphTestEditor : Editor
    {
        private LineGraph graph;

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            LineGraphTest graphTest = (LineGraphTest)target;

            if (graph == null)
            {
                graph = new LineGraph("test plotting graph", graphTest.graphData);
            }
            else
            {
                graph.UpdateGraphData(graphTest.graphData);
            }

            graph.DrawLineGraph(this);
        }
    }
}