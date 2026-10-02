using UnityEngine;

namespace Assets.Main.Code.AI.Observation
{
    public struct State
    {
        EndoInterface observation;
        ExoInterface exoObservations;
        EnvironmentInterface environmentInterface;
    }

    
}