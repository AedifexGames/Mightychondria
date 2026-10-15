using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

public static class GraphRegistry
{
    public class Series
    {
        public string Name;
        public readonly List<Vector2> Points = new();
    }

    public class Graph
    {
        public string Name;
        public readonly List<Series> SeriesList = new();
        internal readonly Dictionary<string, Series> SeriesMap = new();
    }

    public static int maxPoints = 1000;

    public static int Version { get; private set; }

    private static readonly List<Graph> graphs = new();
    private static readonly Dictionary<string, Graph> graphMap = new();

    public static IReadOnlyList<Graph> Graphs => graphs;

    [Conditional("UNITY_EDITOR")]
    public static void Add(string seriesName, float y, string graphName = null)
        => AddPoint(graphName, seriesName, new Vector2(Time.time, y));

    [Conditional("UNITY_EDITOR")]
    public static void Add(string seriesName, float x, float y, string graphName = null)
        => AddPoint(graphName, seriesName, new Vector2(x, y));

    public static void AddPoint(string graphName, string seriesName, Vector2 point)
    {
        graphName ??= seriesName; // Default to series name if graph name is not provided

        if (!graphMap.TryGetValue(graphName, out var graph))
        {
            graph = new Graph { Name = graphName };
            graphs.Add(graph);
            graphMap[graphName] = graph;
        }

        if (!graph.SeriesMap.TryGetValue(seriesName, out var series))
        {
            series = new Series { Name = seriesName };
            graph.SeriesList.Add(series);
            graph.SeriesMap[seriesName] = series;
        }

        series.Points.Add(point);

        // Limit the number of points to maxPoints
        if (series.Points.Count > maxPoints)
        {
            series.Points.RemoveAt(0);
        }

        Version++;
    }

    public static void Clear()
    {
        graphs.Clear();
        graphMap.Clear();
        Version++;
    }
}