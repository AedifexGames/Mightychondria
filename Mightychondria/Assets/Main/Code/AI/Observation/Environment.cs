using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace AI.Observation
{
    public static class EnvironmentInterface
    {
        public struct EnvironmentEdge
        {
            public float distance; // TODO: How to give a good representation of the local environment?
            public float layerType;
            // public Vector3 velocity;
            // public float dangerRating;
        }

        // Define a struct to customizably store all environmental obervation values.
        public struct EnvironmentObservations
        {
            // public Vector3 pathingHeuristic; // TODO: Granular map view or A* pathfinding. How to select what to go to?
            public List<EnvironmentEdge> localEdges;
        }

        private static readonly float[] fanElevations = { -30f, -15f, 0f, 15f, 30f };
        private const float bandLimit = 30f;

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

        // Number of edges GetLocalEdges returns for this ray count, independent of the stage (low stages cast zero-length rays)
        // SACTrainer sizes the networks' input layers from this
        public static int CountEdges(int edgeCount)
        {
            if (edgeCount <= 0) return 0;
            float angleStep = 360f / edgeCount;
            int thetaSteps = Mathf.RoundToInt(180f / angleStep);
            int phiSteps = Mathf.RoundToInt(360f / angleStep);

            int count = 0;
            for (int i = 0; i <= thetaSteps; i++)
            {
                float thetaDeg = -90f + i * angleStep;
                if (i == 0 || i == thetaSteps) { count++; continue; }
                if (Mathf.Abs(thetaDeg) <= bandLimit + 0.01f) continue;
                count += phiSteps;
            }
            return count + phiSteps * fanElevations.Length;
        }

        private static List<EnvironmentEdge> GetLocalEdges(Rigidbody player, StateParameters stateParameters)
        {

            EnvironmentEdge CastEdge(Vector3 center, Vector3 dir, float radius)
            {
                EnvironmentEdge edge = new EnvironmentEdge();

                if (radius == 0) 
                {
                    edge.distance = 0f;
                    edge.layerType = 0f;
                    return edge;
                }
                else if (UnityEngine.Physics.Raycast(center, dir, out RaycastHit hit, radius, stateParameters.envLayerMask))
                {
                    edge.distance = hit.distance / radius;
                    edge.layerType = (hit.collider.gameObject.layer == 3) ? 1f : -1f; // 1 for ground, -1 for hazard
                    Debug.DrawLine(center, hit.point, (edge.layerType == 1f) ? Color.blue : Color.red, 0f); 
                }
                else
                {
                    edge.distance = 1f;
                    edge.layerType = 0f; // No hit
                    Debug.DrawLine(center, center + dir * radius, Color.blue, 0f);
                }
                return edge;
            }

            int radius = stateParameters.radius;
            int edgeCount = stateParameters.edgeCount;
            List<EnvironmentEdge> edges = new List<EnvironmentEdge>();
            if (edgeCount <= 0) return edges;

            Vector3 center = player.position;
            float angleStep = 360f / edgeCount;

            // Measure edges in a spherical pattern around the player, starting from forward, shifting it by the andleStep, then rotating by the angleStep until a full circle is completed. Then shifting again until 180 degrees is completed.
            Vector3 forward = Vector3.forward;
            Vector3 up = Vector3.up;
            Vector3 right = Vector3.Cross(up, forward).normalized;
            forward = Vector3.Cross(right, up).normalized;

            int thetaSteps = Mathf.RoundToInt(180f / angleStep);
            int phiSteps = Mathf.RoundToInt(360f / angleStep);

            for (int i = 0; i <= thetaSteps; i++)
            {
                float thetaDeg = -90f + i * angleStep;

                if (i == 0 || i == thetaSteps)
                {
                    edges.Add(CastEdge(center, up * Mathf.Sign(thetaDeg), (stateParameters.stage <= 1 && thetaDeg != 0) ? 0 : radius));
                    continue;
                }

                if (Mathf.Abs(thetaDeg) <= bandLimit + 0.01f) continue;

                float theta = thetaDeg * Mathf.Deg2Rad;
                for (int j = 0; j < phiSteps; j++)
                {
                    float phi = j * angleStep * Mathf.Deg2Rad;
                    edges.Add(CastEdge(center, Direction(theta, phi, forward, right, up), (stateParameters.stage <= 1 && thetaDeg != 0) ? 0 : radius));
                }
            }

            for (int j = 0; j < phiSteps; j++)
            {
                float phi = j * angleStep * Mathf.Deg2Rad;

                foreach (float elevDeg in fanElevations)
                {
                    float theta = elevDeg * Mathf.Deg2Rad;
                    bool horizontal = Mathf.Abs(elevDeg) < 0.01f;
                    edges.Add(CastEdge(center, Direction(theta, phi, forward, right, up), (stateParameters.stage <= 1 && !horizontal) ? 0 : radius));
                }
            }

            return edges;
        }

        static Vector3 Direction(float theta, float phi, Vector3 forward, Vector3 right, Vector3 up)
        {
            Vector3 horizontal = forward * Mathf.Cos(phi) + right * Mathf.Sin(phi);
            return (horizontal * Mathf.Cos(theta) + up * Mathf.Sin(theta)).normalized;
        }
    }
}