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

        public static EnvironmentObservations GetEnvironmentalObservations(Rigidbody player, StateParameters stateParameters)
        {
            // UnityEngine.Debug.Log($"Getting environmental observations for player at position {player.position} with radius {radius} and edge count {edgeCount}");
            EnvironmentObservations observations = new EnvironmentObservations
            {
                // pathingHeuristic = GetDistanceToCoin(), // Placeholder, replace with actual pathing heuristic calculation
                localEdges = GetLocalEdges(player, stateParameters)
            };

            return observations;
        }

        private static List<EnvironmentEdge> GetLocalEdges(Rigidbody player, StateParameters stateParameters)
        {
            int radius = stateParameters.radius;
            int edgeCount = stateParameters.edgeCount;

            Vector3 center = player.position;
            float angleStep = 360f / edgeCount;

            List<EnvironmentEdge> edges = new List<EnvironmentEdge>();
            for (int i = 0; i < edgeCount; i++)
            {
                float angle = i * angleStep * Mathf.Deg2Rad;
                // UnityEngine.Debug.Log($"Calculating edge {i} at angle {angle}");
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

                EnvironmentEdge edge = new EnvironmentEdge();
                if (Physics.Raycast(center, direction, out RaycastHit hit, radius, stateParameters.envLayerMask))
                { 
                    edge.distance = hit.distance / radius; // UnityEngine.Debug.Log($"Hit detected at distance: {hit.distance}");
                    UnityEngine.Debug.DrawLine(center, hit.point, Color.red, 0f);
                } 
                else { 
                    edge.distance = 1f; // UnityEngine.Debug.Log("No hit detected."); }
                    UnityEngine.Debug.DrawLine(center, center + direction * radius, Color.red, 0f);
                }
                edges.Add(edge);
            }
            // UnityEngine.Debug.Log($"Local edges: {edges.Count}, \nEdge distances: {string.Join(", ", edges.Select(e => e.distance))}");
            return edges;
        }
    }
}