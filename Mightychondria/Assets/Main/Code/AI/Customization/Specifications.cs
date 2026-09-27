// using UnityEngine;
// using System;
// using System.IO;
// using System.Collections.Generic;
// using UnityEditor.ShaderGraph.Serialization;

// namespace AI.Customization
// {

//     // public static class Specifications
//     // {
//     //     public static SpecificationStruct CreateSpecificationStruct(string path="Assets/Main/Code/AI/Customization/Template.json")
//     //     {
//     //         SpecificationStruct spec = new();

//     //         string jsonString = File.ReadAllText(path);
//     //         using (JsonObject doc = JsonObject.Parse(jsonString))
//     //         {
//     //             JsonElement root = doc.RootElement;
//     //             var parsedData = ParseJsonElement(root) as System.Collections.Generic.Dictionary<string, object?>;
//     //         }

//     //         spec.Versioning = CreateVersioningStruct(parsedData);
//     //         spec.HyperParameters = CreateHyperParametersStruct(parsedData);
//     //         spec.Architecture = CreateArchitectureStruct(parsedData);
//     //         spec.Observations = CreateObservationsStruct(parsedData);

//     //         return spec;
//     //     }

//     //     public static object? ParseJsonElement(JsonElement element)
//     //     {
//     //         switch (element.ValueKind)
//     //         {
//     //             case JsonValueKind.Object:
//     //                 var obj = new System.Collections.Generic.Dictionary<string, object?>();
//     //                 foreach (var property in element.EnumerateObject())
//     //                 {
//     //                     obj[property.Name] = ParseJsonElement(property.Value);
//     //                 }
//     //                 return obj;

//     //             case JsonValueKind.Array:
//     //                 var list = new System.Collections.Generic.List<object?>();
//     //                 foreach (var item in element.EnumerateArray())
//     //                 {
//     //                     list.Add(ParseJsonElement(item));
//     //                 }
//     //                 return list;

//     //             case JsonValueKind.String:
//     //                 return element.GetString();

//     //             case JsonValueKind.Number:
//     //                 if (element.TryGetInt32(out int intValue))
//     //                     return intValue;
//     //                 else if (element.TryGetDouble(out double doubleValue))
//     //                     return doubleValue;
//     //                 break;

//     //             case JsonValueKind.True:
//     //             case JsonValueKind.False:
//     //                 return element.GetBoolean();

//     //             case JsonValueKind.Null:
//     //             case JsonValueKind.Undefined:
//     //                 return null;

//     //             default:
//     //                 throw new InvalidOperationException($"Unsupported JSON value kind: {element.ValueKind}");
//     //         }
//     //     }

//     //     public static VersioningStruct CreateVersioningStruct(Dictionary<string, object?>? parsedData)
//     //     {
//     //         VersioningStruct versioning = new VersioningStruct();

//     //         if (parsedData != null && parsedData.ContainsKey("Versioning"))
//     //         {
//     //             var versioningData = parsedData["Versioning"] as System.Collections.Generic.Dictionary<string, object?>;
//     //             if (versioningData != null)
//     //             {
//     //                 versioning.Name = versioningData.ContainsKey("Name") ? versioningData["Name"]?.ToString() ?? string.Empty : string.Empty;
//     //                 versioning.Value = versioningData.ContainsKey("Value") ? versioningData["Value"]?.ToString() ?? string.Empty : string.Empty;
//     //                 versioning.ExperimentDescription = versioningData.ContainsKey("Experiment Description") ? versioningData["Experiment Description"]?.ToString() ?? string.Empty : string.Empty;
//     //             }
//     //         }

//     //         return versioning;
//     //     }

//     //     public static List<HyperParametersStruct> CreateHyperParametersStruct(Dictionary<string, object?>? parsedData)
//     //     {
//     //         List<HyperParametersStruct> hyperParametersList = new List<HyperParametersStruct>();

//     //         if (parsedData != null && parsedData.ContainsKey("Hyper-Parameters"))
//     //         {
//     //             var hyperParametersData = parsedData["Hyper-Parameters"] as List<Dictionary<string, object?>>;
//     //             if (hyperParametersData != null)
//     //             {
//     //                 foreach (var param in hyperParametersData)
//     //                 {
//     //                     HyperParametersStruct hyperParam = new HyperParametersStruct
//     //                     {
//     //                         LearningRate = param.ContainsKey("Learning Rate") ? Convert.ToSingle(param["Learning Rate"]) : 0f,
//     //                         BatchSize = param.ContainsKey("Batch Size") ? Convert.ToInt32(param["Batch Size"]) : 0,
//     //                         Epochs = param.ContainsKey("Epochs") ? Convert.ToInt32(param["Epochs"]) : 0,
//     //                         Loss = param.ContainsKey("Loss") ? Convert.ToSingle(param["Loss"]) : 0f,
//     //                         Optimizer = param.ContainsKey("Optimizer") ? param["Optimizer"]?.ToString() ?? string.Empty : string.Empty
//     //                     };
//     //                     hyperParametersList.Add(hyperParam);
//     //                 }
//     //             }
//     //         }

//     //         return hyperParametersList;
//     //     }

//     //     public static List<ArchitectureStruct> CreateArchitectureStruct(Dictionary<string, object?>? parsedData)
//     //     {
//     //         List<ArchitectureStruct> architectureList = new List<ArchitectureStruct>();

//     //         if (parsedData != null && parsedData.ContainsKey("Architecture"))
//     //         {
//     //             var architectureData = parsedData["Architecture"] as List<Dictionary<string, object?>>;
//     //             if (architectureData != null)
//     //             {
//     //                 foreach (var arch in architectureData)
//     //                 {
//     //                     ArchitectureStruct architecture = new ArchitectureStruct
//     //                     {
//     //                         SubModelName = arch.ContainsKey("Sub-Model Name") ? arch["Sub-Model Name"]?.ToString() ?? string.Empty : string.Empty,
//     //                         Layers = arch.ContainsKey("Layers") ? CreateLayerStruct(arch["Layers"] as List<Dictionary<string, object?>>) : new LayerStruct[0],
//     //                         Whistles = arch.ContainsKey("Whistles") ? CreateWhistlesDict(arch["Whistles"] as Dictionary<string, object?>) : new Dictionary<string, bool>()
//     //                     };
//     //                     architectureList.Add(architecture);
//     //                 }
//     //             }
//     //         }

//     //         return architectureList;
//     //     }

//     //     public static LayerStruct[] CreateLayerStruct(List<Dictionary<string, object?>>? layersData)
//     //     {
//     //         if (layersData == null) return new LayerStruct[0];

//     //         LayerStruct[] layers = new LayerStruct[layersData.Count];
//     //         for (int i = 0; i < layersData.Count; i++)
//     //         {
//     //             var layerData = layersData[i];
//     //             layers[i] = new LayerStruct
//     //             {
//     //                 Type = layerData.ContainsKey("Type") ? layerData["Type"]?.ToString() ?? string.Empty : string.Empty,
//     //                 Size = layerData.ContainsKey("Size") ? Convert.ToInt32(layerData["Size"]) : 0,
//     //             };
//     //         }
//     //         return layers;
//     //     }

//     //     public static Dictionary<string, bool> CreateWhistlesDict(Dictionary<string, object?>? whistlesData)
//     //     {
//     //         Dictionary<string, bool> whistlesDict = new Dictionary<string, bool>();
//     //         if (whistlesData != null)
//     //         {
//     //             foreach (var kvp in whistlesData)
//     //             {
//     //                 if (kvp.Value is bool boolValue)
//     //                 {
//     //                     whistlesDict[kvp.Key] = boolValue;
//     //                 }
//     //             }
//     //         }
//     //         return whistlesDict;
//     //     }

//     //     public static List<ObservationsStruct> CreateObservationsStruct(Dictionary<string, object?>? parsedData)
//     //     {
//     //         List<ObservationsStruct> observationsList = new List<ObservationsStruct>();

//     //         if (parsedData != null && parsedData.ContainsKey("Observations"))
//     //         {
//     //             var observationsData = parsedData["Observations"] as List<Dictionary<string, object?>>;
//     //             if (observationsData != null)
//     //             {
//     //                 foreach (var obs in observationsData)
//     //                 {
//     //                     ObservationsStruct observation = new ObservationsStruct
//     //                     {
//     //                         SubModelName = obs.ContainsKey("Sub-Model Name") ? obs["Sub-Model Name"]?.ToString() ?? string.Empty : string.Empty,
//     //                         Output = obs.ContainsKey("Output") ? CreateOutputStruct(obs["Output"] as List<Dictionary<string, object?>>) : new List<OutputStruct>(),
//     //                         Exogenous = obs.ContainsKey("Exogenous") ? CreateStringList(obs["Exogenous"] as List<object>) : new List<string>(),
//     //                         Endogenous = obs.ContainsKey("Endogenous") ? CreateStringList(obs["Endogenous"] as List<object>) : new List<string>(),
//     //                         Environment = obs.ContainsKey("Environment") ? CreateStringList(obs["Environment"] as List<object>) : new List<string>()
//     //                     };
//     //                     observationsList.Add(observation);
//     //                 }
//     //             }
//     //         }

//     //         return observationsList;
//     //     }

//     //     public static List<OutputStruct> CreateOutputStruct(List<Dictionary<string, object?>>? outputData)
//     //     {
//     //         List<OutputStruct> outputList = new List<OutputStruct>();
//     //         if (outputData != null)
//     //         {
//     //             foreach (var output in outputData)
//     //             {
//     //                 OutputStruct outputStruct = new OutputStruct
//     //                 {
//     //                     Source = output.ContainsKey("Source") ? output["Source"]?.ToString() ?? string.Empty : string.Empty,
//     //                     Mask = output.ContainsKey("Mask") ? CreateIntList(output["Mask"] as List<object>) : new List<int>()
//     //                 };
//     //                 outputList.Add(outputStruct);
//     //             }
//     //         }
//     //         return outputList;
//     //     }

//     //     public static List<string> CreateStringList(List<object>? data)
//     //     {
//     //         List<string> stringList = new List<string>();
//     //         if (data != null)
//     //         {
//     //             foreach (var item in data)
//     //             {
//     //                 if (item is string str)
//     //                 {
//     //                     stringList.Add(str);
//     //                 }
//     //             }
//     //         }
//     //         return stringList;
//     //     }

//     //     public static void SaveSpecificationStruct(SpecificationStruct spec, string path="Assets/Main/Code/AI/Customization/")
//     //     {
//     //         // Generate file name from verisoning data
//     //         if (spec.Versioning.Name != null && spec.Versioning.Value != null)
//     //         {
//     //             string fileName = $"{spec.Versioning.Name}_{spec.Versioning.Value}.json";
//     //             path = Path.Combine(path, fileName);
//     //         }
//     //         else
//     //         {
//     //             Debug.LogWarning("Versioning data is missing 'Name' or 'Value'. Using default file name.");
//     //             path = Path.Combine(path, "default_specification.json");
//     //         }

//     //         var options = new JsonSerializerOptions { WriteIndented = true };
//     //         string jsonString = JsonSerializer.Serialize(spec, options);
//     //         File.WriteAllText(path, jsonString);
//     //     }
//     // }
// }