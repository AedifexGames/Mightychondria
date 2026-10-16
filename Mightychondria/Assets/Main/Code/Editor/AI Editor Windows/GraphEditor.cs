using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using AI.Saving;

public class GraphEditor : EditorWindow
{
    MetricsLog log;
    int tab;

    static readonly Color[] Colors =
    {
        new(0.30f, 0.75f, 1.00f), new(1.00f, 0.55f, 0.20f), new(0.45f, 0.90f, 0.45f),
        new(0.95f, 0.35f, 0.45f), new(0.75f, 0.55f, 1.00f), new(1.00f, 0.90f, 0.30f),
    };

    [MenuItem("Window/GraphEditor")]
    static void Open() => GetWindow<GraphEditor>("GraphEditor");

    void OnInspectorUpdate() => Repaint();   // ~10x/sec, so it updates live during Play

    void OnGUI()
    {
        log = (MetricsLog)EditorGUILayout.ObjectField("Log", log, typeof(MetricsLog), false);
        if (log == null) return;

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Save JSON"))
        {
            var p = EditorUtility.SaveFilePanel("Save metrics", "", log.name, "json");
            if (p != "") log.Save(p);
            GUIUtility.ExitGUI();
        }
        if (GUILayout.Button("Load JSON"))
        {
            var p = EditorUtility.OpenFilePanel("Load metrics", "", "json");
            if (p != "") log.Load(p);
            GUIUtility.ExitGUI();
        }
        if (GUILayout.Button("Clear")) log.metrics.Clear();
        GUILayout.EndHorizontal();

        // One graph per tab name; metrics sharing a tab name are drawn together
        var graphs = log.metrics.Where(m => m.values.Count > 0).GroupBy(m => m.Tab).ToList();
        if (graphs.Count == 0) { EditorGUILayout.HelpBox("No data yet.", MessageType.Info); return; }

        var names = graphs.Select(g => g.Key).ToArray();
        tab = Mathf.Clamp(tab, 0, names.Length - 1);
        tab = EditorGUILayout.Popup(tab, names);

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("<", GUILayout.Width(25))) tab = (tab - 1 + names.Length) % names.Length;
        tab = EditorGUILayout.Popup(tab, names);
        if (GUILayout.Button(">", GUILayout.Width(25))) tab = (tab + 1) % names.Length;
        GUILayout.EndHorizontal();

        GUILayout.Label(names[tab], new GUIStyle(EditorStyles.boldLabel) { wordWrap = true });

        var series = graphs[tab].ToList();
        DrawGraph(series);
    }

    void DrawGraph(List<MetricsLog.Metric> series)
    {
        var legend = string.Join("   ", series.Select((m, i) =>
            $"<color=#{ColorUtility.ToHtmlStringRGB(Colors[i % Colors.Length])}>■ {m.name}</color>"));
        GUILayout.Label(legend, new GUIStyle(EditorStyles.label) { richText = true });

        Rect r = GUILayoutUtility.GetRect(0, 10000, 0, 10000);   // fills remaining space
        if (Event.current.type != EventType.Repaint) return;

        float lo = series.Min(m => m.values.Min());
        float hi = series.Max(m => m.values.Max());
        if (hi == lo) hi = lo + 1;
        int n = series.Max(m => m.values.Count);
        int step = Mathf.Max(1, n / 1000);                       // thin out very long series

        var inner = new Rect(r.x + 50, r.y + 5, r.width - 60, r.height - 25);
        EditorGUI.DrawRect(inner, new Color(0, 0, 0, 0.25f));
        GUI.Label(new Rect(r.x, inner.y, 48, 16), hi.ToString("0.##"), EditorStyles.miniLabel);
        GUI.Label(new Rect(r.x, inner.yMax - 16, 48, 16), lo.ToString("0.##"), EditorStyles.miniLabel);
        GUI.Label(new Rect(inner.xMax - 50, inner.yMax + 2, 50, 16), n.ToString(), EditorStyles.miniLabel);

        for (int i = 0; i < series.Count; i++)
        {
            var v = series[i].values;
            var pts = new List<Vector3>();
            for (int k = 0; k < v.Count; k += step)
                pts.Add(new Vector3(
                    inner.x + k / (float)Mathf.Max(1, n - 1) * inner.width,
                    inner.yMax - Mathf.InverseLerp(lo, hi, v[k]) * inner.height));

            Handles.color = Colors[i % Colors.Length];
            if (pts.Count > 1) Handles.DrawAAPolyLine(2f, pts.ToArray());
        }
        Handles.color = Color.white;
    }
}