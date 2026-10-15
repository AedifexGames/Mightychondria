// GraphEditor.cs
using UnityEditor;
using UnityEngine;

public class GraphEditor : EditorWindow
{
    private string selectedGraph;
    private int lastVersion = -1;
    private bool clearOnPlay = true;

    private static readonly Color[] Palette =
    {
        new(0.30f, 0.75f, 1.00f), new(1.00f, 0.55f, 0.20f), new(0.45f, 0.90f, 0.45f),
        new(0.95f, 0.35f, 0.45f), new(0.75f, 0.55f, 1.00f), new(1.00f, 0.90f, 0.30f),
        new(0.40f, 0.90f, 0.85f), new(0.90f, 0.60f, 0.80f),
    };

    [MenuItem("Window/GraphEditor")]
    public static void ShowExample()
    {
        var wnd = GetWindow<GraphEditor>();
        wnd.titleContent = new GUIContent("GraphEditor");
        wnd.minSize = new Vector2(300, 200);
    }

    private void OnEnable()
    {
        wantsMouseMove = true;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    private void OnDisable()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
    }

    private void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (clearOnPlay && state == PlayModeStateChange.EnteredPlayMode)
            GraphRegistry.Clear();
    }

    // Called ~10x/second; only repaint when there is new data.
    private void OnInspectorUpdate()
    {
        if (GraphRegistry.Version != lastVersion) Repaint();
    }

    private void OnGUI()
    {
        DrawToolbar();

        var graphs = GraphRegistry.Graphs;
        lastVersion = GraphRegistry.Version;

        if (graphs.Count == 0)
        {
            EditorGUILayout.HelpBox(
                "No data yet. Call GraphRegistry.Add(...) from your code.",
                MessageType.Info);
            return;
        }

        // Tabs, generated from whatever graphs exist (wraps onto multiple rows)
        var names = new string[graphs.Count];
        int selected = 0;
        for (int i = 0; i < graphs.Count; i++)
        {
            names[i] = graphs[i].Name;
            if (graphs[i].Name == selectedGraph) selected = i;
        }

        int columns = Mathf.Max(1, (int)(position.width / 110f));
        selected = GUILayout.SelectionGrid(selected, names, columns, EditorStyles.toolbarButton);
        selectedGraph = names[selected];

        DrawGraph(graphs[selected]);
    }

    private void DrawToolbar()
    {
        GUILayout.BeginHorizontal(EditorStyles.toolbar);
        if (GUILayout.Button("Clear", EditorStyles.toolbarButton, GUILayout.Width(50)))
            GraphRegistry.Clear();
        clearOnPlay = GUILayout.Toggle(clearOnPlay, "Clear on Play", EditorStyles.toolbarButton);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
    }

    private void DrawGraph(GraphRegistry.Graph graph)
    {
        // Legend (same layout calls on every event type)
        GUILayout.BeginHorizontal();
        for (int s = 0; s < graph.SeriesList.Count; s++)
        {
            var style = new GUIStyle(EditorStyles.boldLabel);
            style.normal.textColor = Palette[s % Palette.Length];
            GUILayout.Label("■ " + graph.SeriesList[s].Name, style, GUILayout.ExpandWidth(false));
        }
        GUILayout.EndHorizontal();

        Rect outer = GUILayoutUtility.GetRect(0, 10000, 0, 10000,
            GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

        if (Event.current.type == EventType.MouseMove) Repaint();
        if (Event.current.type != EventType.Repaint) return;

        // Data bounds across every series in this graph
        float xMin = float.MaxValue, xMax = float.MinValue;
        float yMin = float.MaxValue, yMax = float.MinValue;
        foreach (var series in graph.SeriesList)
            foreach (var p in series.Points)
            {
                xMin = Mathf.Min(xMin, p.x); xMax = Mathf.Max(xMax, p.x);
                yMin = Mathf.Min(yMin, p.y); yMax = Mathf.Max(yMax, p.y);
            }
        if (xMin > xMax) return; // no points

        if (Mathf.Approximately(xMin, xMax)) { xMin -= 0.5f; xMax += 0.5f; }
        if (Mathf.Approximately(yMin, yMax)) { yMin -= 0.5f; yMax += 0.5f; }
        float yPad = (yMax - yMin) * 0.05f;
        yMin -= yPad; yMax += yPad;

        var inner = new Rect(outer.x + 55, outer.y + 10, outer.width - 70, outer.height - 35);
        if (inner.width < 10 || inner.height < 10) return;

        EditorGUI.DrawRect(inner, new Color(0, 0, 0, 0.25f));

        Vector2 ToScreen(Vector2 p) => new(
            inner.x + (p.x - xMin) / (xMax - xMin) * inner.width,
            inner.yMax - (p.y - yMin) / (yMax - yMin) * inner.height);

        // Grid + axis labels
        const int ticks = 5;
        for (int i = 0; i <= ticks; i++)
        {
            float t = i / (float)ticks;

            float gy = Mathf.Lerp(inner.yMax, inner.y, t);
            EditorGUI.DrawRect(new Rect(inner.x, gy, inner.width, 1), new Color(1, 1, 1, 0.08f));
            GUI.Label(new Rect(outer.x, gy - 8, 52, 16),
                Mathf.Lerp(yMin, yMax, t).ToString("0.##"), EditorStyles.miniLabel);

            float gx = Mathf.Lerp(inner.x, inner.xMax, t);
            EditorGUI.DrawRect(new Rect(gx, inner.y, 1, inner.height), new Color(1, 1, 1, 0.08f));
            GUI.Label(new Rect(gx - 25, inner.yMax + 4, 50, 16),
                Mathf.Lerp(xMin, xMax, t).ToString("0.#"), EditorStyles.miniLabel);
        }

        // Lines
        for (int s = 0; s < graph.SeriesList.Count; s++)
        {
            var pts = graph.SeriesList[s].Points;
            Handles.color = Palette[s % Palette.Length];

            if (pts.Count == 1)
            {
                var sp = ToScreen(pts[0]);
                EditorGUI.DrawRect(new Rect(sp.x - 2, sp.y - 2, 4, 4), Handles.color);
                continue;
            }

            var line = new Vector3[pts.Count];
            for (int i = 0; i < pts.Count; i++) line[i] = ToScreen(pts[i]);
            Handles.DrawAAPolyLine(2f, line);
        }

        // Hover: nearest point within 12 px
        Vector2 mouse = Event.current.mousePosition;
        if (inner.Contains(mouse))
        {
            float best = 12f;
            Vector2 bestScreen = default, bestValue = default;
            int bestSeries = -1;

            for (int s = 0; s < graph.SeriesList.Count; s++)
                foreach (var p in graph.SeriesList[s].Points)
                {
                    var sp = ToScreen(p);
                    float d = Vector2.Distance(sp, mouse);
                    if (d < best) { best = d; bestScreen = sp; bestValue = p; bestSeries = s; }
                }

            if (bestSeries >= 0)
            {
                EditorGUI.DrawRect(new Rect(bestScreen.x - 4, bestScreen.y - 4, 8, 8), Color.white);
                string text = $"{graph.SeriesList[bestSeries].Name}: ({bestValue.x:0.##}, {bestValue.y:0.##})";
                var size = EditorStyles.helpBox.CalcSize(new GUIContent(text));
                var box = new Rect(
                    Mathf.Min(bestScreen.x + 10, outer.xMax - size.x),
                    Mathf.Max(bestScreen.y - size.y - 6, inner.y), size.x, size.y);
                GUI.Box(box, text, EditorStyles.helpBox);
            }
        }

        Handles.color = Color.white;
    }
}