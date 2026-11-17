using UnityEngine;
using System.Collections.Generic;

namespace AI.Controller
{
    public struct wieghtsLists
    {
        public List<float> weightsList;
        public List<float> mWeightsList;
        public List<float> vWeightsList;
        public List<float> biasesList;
        public List<float> mBiasesList;
        public List<float> vBiasesList;
        public List<float> preActivationsList;
        public List<float> activationsList;
        public List<float> activationGradsList;
        public List<float> preActivationGradsList;
        public List<float> weightGradsList;
        public List<float> biasGradsList;
    }
}