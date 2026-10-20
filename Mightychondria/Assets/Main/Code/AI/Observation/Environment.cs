using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace AI.Observation
{
    public static class EnvironmentInterface
    {
        public struct EnvironmentEdge
        {
            public float distance; // TODO: How to give a good representation of the local environment?
            // public Vector3 velocity;
            // public float dangerRating;
        }

        // Define a struct to customizably store all environmental obervation values.
        public struct EnvironmentObservations
        {
            // public Vector3 pathingHeuristic; // TODO: Granular map view or A* pathfinding. How to select what to go to?
            public List<EnvironmentEdge> localEdges;
        }

        public static EnvironmentObservations GetEnvironmentalObservations(Rigidbody player, int radius=10, float edgeCount=16)
        {
            // UnityEngine.Debug.Log($"Getting environmental observations for player at position {player.position} with radius {radius} and edge count {edgeCount}");
            EnvironmentObservations observations = new EnvironmentObservations
            {
                // pathingHeuristic = GetDistanceToCoin(), // Placeholder, replace with actual pathing heuristic calculation
                localEdges = GetLocalEdges(player, radius, edgeCount)
            };

            return observations;
        }

        private static List<EnvironmentEdge> GetLocalEdges(Rigidbody player, float radius = 10f, float edgeCount = 16)
        {
            Vector3 center = player.position;
            float angleStep = 360f / edgeCount;

            List<EnvironmentEdge> edges = new List<EnvironmentEdge>();
            for (int i = 0; i < edgeCount; i++)
            {
                float angle = i * angleStep;
                // UnityEngine.Debug.Log($"Calculating edge {i} at angle {angle}");
                Vector3 direction = center + new Vector3(
                    radius * Mathf.Cos(angle * Mathf.Deg2Rad),
                    0f,
                    radius * Mathf.Sin(angle * Mathf.Deg2Rad)
                );

                EnvironmentEdge edge = new EnvironmentEdge();
                if (Physics.Raycast(center, direction, out RaycastHit hit, radius))
                { edge.distance = hit.distance > 0 ? hit.distance / radius : 1f; // UnityEngine.Debug.Log($"Hit detected at distance: {hit.distance}");
                  UnityEngine.Debug.DrawLine(center, direction * (hit.distance > 0 ? hit.distance : radius), Color.red, 0f);
                } else { edge.distance = 1f; } // UnityEngine.Debug.Log("No hit detected."); }
                edges.Add(edge);
            }
            // UnityEngine.Debug.Log($"Local edges: {edges.Count}, \nEdge distances: {string.Join(", ", edges.Select(e => e.distance))}");
            return edges;
        }
    }
}