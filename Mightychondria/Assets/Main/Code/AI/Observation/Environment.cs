using UnityEngine;
using System.Collections.Generic;
using Assets.Main.Code.AI.Observation.Entity_Tracking;

namespace Assets.Main.Code.AI.Observation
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
                Vector3 direction = center + new Vector3(
                    radius * Mathf.Cos(angle * Mathf.Deg2Rad),
                    0f,
                    radius * Mathf.Sin(angle * Mathf.Deg2Rad)
                );

                EnvironmentEdge edge = new EnvironmentEdge();
                RaycastHit2D hit = Physics2D.Raycast(center, direction, radius);
                edge.distance = hit.distance > 0 ? hit.distance / radius : 1f;
                edges.Add(edge);
            }
            return edges;
        }
    }
}