using UnityEngine;

namespace Assets.Main.Code.AI.Observation
{
    public struct State
    {
        Endo.EndoObservation observation;
        Exo.ExoObservations exoObservations;
        Environment.EnvironmentalObservations environmentalObservations;
    }
}