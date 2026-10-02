using Assets.Main.Code.AI.Controller;
using UnityEngine;
using System.Collections.Generic;
using Unity.Collections;
using Assets.Main.Code.AI.Calculation;
using System.Linq;

namespace Assets.Main.Code.AI.Controller
{
    public partial struct SubModel
    {
        public void ForwardPass(
            NativeArray<float> inputs
            )
        {
            Input(inputs);

            int layerIndex = 0;
            using var layer = layerTypes.GetEnumerator();
            using var activation = layerActivations.GetEnumerator();
            while (layer.MoveNext() && activation.MoveNext())
            {
                switch (layer.Current.ToLower()) {
                    case "linear":
                        Common.CalcLayerPreactivations(ref this, layerIndex);
                        break;
                    case "head":

                        break;
                }
                switch (activation.Current.ToLower()){
                    case "relu":
                        Common.CalcReLUActivations(ref this, layerIndex + 1);
                        break;
                    case "tanh":
                        Common.CalcTanhActivations(ref this, layerIndex + 1);
                        break;
                    case "softmax":
                        Common.CalcSoftmaxHead(ref this, layerIndex + 1, 0.1f);
                        break;
                    case "bernoulli":
                        Common.CalcBernoulliHead(ref this, layerIndex + 1);
                        break;
                }
                layerIndex++;
            }
        }
    }
}