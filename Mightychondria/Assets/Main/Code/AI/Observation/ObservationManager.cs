using UnityEngine;

namespace Assets.Main.Code.AI.Observation
{
    public class ObservationManager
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
            public int radius;
            public float edgeCount;
        }

        public State GetState(StateParameters stateParameters)
        {
            return new State
            {
                endoObservation = EndoInterface.GetEndoObservations(stateParameters.player),
                exoObservations = ExoInterface.GetExoObservations(stateParameters.player),
                environmentObservations = EnvironmentInterface.GetEnvironmentalObservations(stateParameters.player, stateParameters.radius, stateParameters.edgeCount)
            };
        }
    }
}