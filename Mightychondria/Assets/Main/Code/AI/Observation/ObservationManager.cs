using UnityEngine;
using Unity.Collections;

namespace AI.Observation
{
    public struct State
    {
        public EndoInterface.EndoObservations endoObservation;
        public ExoInterface.ExoObservations exoObservations;
        public EnvironmentInterface.EnvironmentObservations environmentObservations;
    }

    public struct StateParameters
    {
        public Rigidbody player;
        public NativeSlice<float> lastControllerInputs;
        public int radius;
        public float edgeCount;
    }
    public class ObservationManager
    {
        public State GetState(StateParameters stateParameters)
        {
            return new State
            {
                endoObservation = EndoInterface.GetEndoObservations(stateParameters.player, stateParameters.lastControllerInputs),
                exoObservations = ExoInterface.GetExoObservations(stateParameters.player),
                environmentObservations = EnvironmentInterface.GetEnvironmentalObservations(stateParameters.player, stateParameters.radius, stateParameters.edgeCount)
            };
        }
    }
}