using UnityEngine;
using System;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "MetricsLog", menuName = "RL/MetricsLog")]
public class MetricsLog : ScriptableObject
{
    [Serializable]
    public class Metric
    {
        public string name;
        public List<float> values = new();
    }

    public List<Metric> metrics = new();

    public void Add(string metric, float value)
    {
        var metricObj = metrics.Find(m => m.name == metric);
        if (metricObj == null)
        {
            metricObj = new Metric { name = metric };
            metrics.Add(metricObj);
        }
        metricObj.values.Add(value);
    }

    public IReadOnlyList<float> Get(string metric)
    {
        var metricObj = metrics.Find(m => m.name == metric);
        return metricObj?.values ?? new List<float>();
    }
}