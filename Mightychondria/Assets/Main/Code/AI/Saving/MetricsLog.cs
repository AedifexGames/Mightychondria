using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "MetricsLog", menuName = "RL/MetricsLog")]
public class MetricsLog : ScriptableObject
{
    [Serializable]
    public class Metric
    {
        public string name;
        public string graph;
        public List<float> values = new();
        public string Tab => string.IsNullOrEmpty(graph) ? name : graph;
    }

    [HideInInspector]
    public List<Metric> metrics = new();

    public void Add(string metricName, float value, string graph = null)
    {
        graph ??= metricName; // If graph is null, use metricName as the graph name
        var metricObj = metrics.Find(m => m.name == metricName && m.Tab == graph);
        if (metricObj == null)
        {
            metrics.Add(metricObj = new Metric { name = metricName, graph = graph });
        }
        metricObj.values.Add(value);
    }

    public IReadOnlyList<float> Get(string metricName, string graph = null)
        => metrics.Find(m => m.name == metricName && m.Tab == (graph ?? metricName))?.values ?? new List<float>(); // Define a local variable m with attribute name and graph, and return its values if found, otherwise return an empty list.

    public void Save(string path) => File.WriteAllText(path, JsonUtility.ToJson(this, true));
    public void Load(string path) => JsonUtility.FromJsonOverwrite(File.ReadAllText(path), this);
}