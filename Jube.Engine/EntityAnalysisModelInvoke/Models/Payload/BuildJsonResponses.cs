/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.IO;
using System.Linq;
using Jube.Data.Extensions;
using Jube.Dictionary;
using Jube.Dto.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Jube.Svirfd;

namespace Jube.Engine.EntityAnalysisModelInvoke.Models.Payload
{
    public static class BuildJsonResponses
    {
        public static byte[] BuildFullJson(AsyncInvocationCallbackToken.AsyncInvocationCallbackToken payload,
            JsonSerializer serializer)
        {
            using var stream = new MemoryStream();
            using var streamWriter = new StreamWriter(stream);
            using var jsonWriter = new JsonTextWriter(streamWriter);

            serializer.Serialize(jsonWriter, payload);
            jsonWriter.Flush();
            streamWriter.Flush();
            stream.Seek(0, SeekOrigin.Begin);

            return stream.ToArray();
        }

        public static byte[] BuildFullJson(
            EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryPayload payload,
            JsonSerializer serializer)
        {
            using var stream = new MemoryStream();
            using var streamWriter = new StreamWriter(stream);
            using var jsonWriter = new JsonTextWriter(streamWriter);

            serializer.Serialize(jsonWriter, payload);
            jsonWriter.Flush();
            streamWriter.Flush();
            stream.Seek(0, SeekOrigin.Begin);

            return stream.ToArray();
        }

        public static byte[] BuildPartialResponsePayloadJson(Context.Context context, JsonSerializer serializer)
        {
            var jObject = CreateJObject(context);
            AddHoldToJObject(context, jObject);
            AddCreateCaseToJObject(context, jObject);
            AddPayloadToJObject(context, jObject);
            AddInlineScriptPropertyPayloadToJObject(context, jObject);
            AddInlineFunctionToJObject(context, jObject);
            AddDictionaryToJObject(context, jObject);
            AddTtlCounterToJObject(context, jObject);
            AddSanctionToJObject(context, jObject);
            AddAbstractionToJObject(context, jObject);
            AddAbstractionCalculationToJObject(context, jObject);
            AddHttpAdaptationToJObject(context, jObject);
            AddExhaustiveAdaptationToJObject(context, jObject);
            AddAdvancedAnalyticsAdaptationToJObject(context, jObject);
            AddGraphToJObject(context, jObject, serializer);
            AddSvirfdToJObject(context, jObject);
            AddActivationToJObject(context, jObject);
            AddThresholdBreachToJObject(context, jObject);
            AddInvokeTaskPerformanceToJObject(context, jObject, serializer);
            AddLogsToJObject(context, jObject, serializer);
            AddResponseTimePipelineToJObject(context, jObject, serializer);

            using var stream = new MemoryStream();
            using var streamWriter = new StreamWriter(stream);
            using var jsonWriter = new JsonTextWriter(streamWriter);

            jObject.WriteTo(jsonWriter);
            jsonWriter.Flush();
            streamWriter.Flush();
            stream.Seek(0, SeekOrigin.Begin);

            return stream.ToArray();
        }

        private static void AddInlineScriptPropertyPayloadToJObject(Context.Context context, JObject jObject)
        {
            var kvpEntityAnalysisModelPayloadJObject = (JObject)jObject["Payload"];

            if (kvpEntityAnalysisModelPayloadJObject == null)
            {
                kvpEntityAnalysisModelPayloadJObject = new JObject();
                jObject.Add("Payload", kvpEntityAnalysisModelPayloadJObject);
            }

            foreach (var entityAnalysisModelInlineScript in context.Snapshot
                         .EntityAnalysisModelInlineScripts)
            {
                foreach (var entityAnalysisModelInlineScriptPropertyAttribute in entityAnalysisModelInlineScript
                             .EntityAnalysisModelInlineScriptPropertyAttributes)
                {
                    if (!entityAnalysisModelInlineScriptPropertyAttribute.Value.ResponsePayload
                        || kvpEntityAnalysisModelPayloadJObject.ContainsKey(
                            entityAnalysisModelInlineScriptPropertyAttribute.Key))
                    {
                        continue;
                    }

                    var value = context.EntityAnalysisModelInstanceEntryPayload.Payload.FirstOrDefault(f =>
                        f.Key == entityAnalysisModelInlineScriptPropertyAttribute.Key);

                    if (value.Key != null)
                    {
                        switch (value.Value.Type)
                        {
                            case InternalValue.ValueType.String:
                            {
                                kvpEntityAnalysisModelPayloadJObject.Add(new JProperty(
                                    entityAnalysisModelInlineScriptPropertyAttribute.Key, value.Value.AsString()));

                                break;
                            }
                            case InternalValue.ValueType.Guid:
                            {
                                kvpEntityAnalysisModelPayloadJObject.Add(new JProperty(
                                    entityAnalysisModelInlineScriptPropertyAttribute.Key, value.Value.AsGuid()));

                                break;
                            }
                            case InternalValue.ValueType.DateTime:
                            {
                                kvpEntityAnalysisModelPayloadJObject.Add(new JProperty(
                                    entityAnalysisModelInlineScriptPropertyAttribute.Key,
                                    value.Value.AsDateTime().ToString("O")));

                                break;
                            }
                            case InternalValue.ValueType.Bool:
                            {
                                kvpEntityAnalysisModelPayloadJObject.Add(new JProperty(
                                    entityAnalysisModelInlineScriptPropertyAttribute.Key, value.Value.AsBool()));

                                break;
                            }
                            case InternalValue.ValueType.Int:
                            {
                                kvpEntityAnalysisModelPayloadJObject.Add(new JProperty(
                                    entityAnalysisModelInlineScriptPropertyAttribute.Key, value.Value.AsInt()));

                                break;
                            }
                            case InternalValue.ValueType.Double:
                            {
                                kvpEntityAnalysisModelPayloadJObject.Add(new JProperty(
                                    entityAnalysisModelInlineScriptPropertyAttribute.Key, value.Value.AsDouble()));

                                break;
                            }
                            case InternalValue.ValueType.None:
                                break;
                            default:
                                throw new ArgumentOutOfRangeException(null,
                                    "The internal value type is not supported.");
                        }
                    }
                }
            }
        }

        private static void AddPayloadToJObject(Context.Context context, JObject jObject)
        {
            var kvpEntityAnalysisModelRequestXPaths = context.Snapshot
                .EntityAnalysisModelRequestXPaths.Where(w => w.ResponsePayload).ToArray();

            if (kvpEntityAnalysisModelRequestXPaths.Length == 0)
            {
                return;
            }

            var kvpEntityAnalysisModelPayloadJObject = (JObject)jObject["Payload"];

            if (kvpEntityAnalysisModelPayloadJObject == null)
            {
                kvpEntityAnalysisModelPayloadJObject = new JObject();
                jObject.Add("Payload", kvpEntityAnalysisModelPayloadJObject);
            }

            foreach (var kvpEntityAnalysisModelRequestXPath in kvpEntityAnalysisModelRequestXPaths)
            {
                var value = context.EntityAnalysisModelInstanceEntryPayload.Payload.FirstOrDefault(f =>
                    f.Key == kvpEntityAnalysisModelRequestXPath.Name);

                if (value.Key != null)
                {
                    switch (value.Value.Type)
                    {
                        case InternalValue.ValueType.String:
                        {
                            kvpEntityAnalysisModelPayloadJObject.Add(
                                new JProperty(kvpEntityAnalysisModelRequestXPath.Name, value.Value.AsString()));

                            break;
                        }
                        case InternalValue.ValueType.Guid:
                        {
                            kvpEntityAnalysisModelPayloadJObject.Add(
                                new JProperty(kvpEntityAnalysisModelRequestXPath.Name, value.Value.AsGuid()));

                            break;
                        }
                        case InternalValue.ValueType.DateTime:
                        {
                            kvpEntityAnalysisModelPayloadJObject.Add(new JProperty(
                                kvpEntityAnalysisModelRequestXPath.Name, value.Value.AsDateTime().ToString("O")));

                            break;
                        }
                        case InternalValue.ValueType.Bool:
                        {
                            kvpEntityAnalysisModelPayloadJObject.Add(
                                new JProperty(kvpEntityAnalysisModelRequestXPath.Name, value.Value.AsBool()));

                            break;
                        }
                        case InternalValue.ValueType.Int:
                        {
                            kvpEntityAnalysisModelPayloadJObject.Add(
                                new JProperty(kvpEntityAnalysisModelRequestXPath.Name, value.Value.AsInt()));

                            break;
                        }
                        case InternalValue.ValueType.Double:
                        {
                            kvpEntityAnalysisModelPayloadJObject.Add(
                                new JProperty(kvpEntityAnalysisModelRequestXPath.Name, value.Value.AsDouble()));

                            break;
                        }
                        case InternalValue.ValueType.None:
                            break;
                        default:
                            throw new ArgumentOutOfRangeException(null, "The internal value type is not supported.");
                    }
                }
            }
        }

        private static void AddInlineFunctionToJObject(Context.Context context, JObject jObject)
        {
            var kvpEntityAnalysisModelInlineFunctions = context.Snapshot
                .EntityAnalysisModelInlineFunctions.Where(w => w.ResponsePayload).ToArray();

            if (kvpEntityAnalysisModelInlineFunctions.Length == 0)
            {
                return;
            }

            var kvpEntityAnalysisModelPayloadJObject = (JObject)jObject["Payload"];

            if (kvpEntityAnalysisModelPayloadJObject == null)
            {
                kvpEntityAnalysisModelPayloadJObject = new JObject();
                jObject.Add("Payload", kvpEntityAnalysisModelPayloadJObject);
            }

            foreach (var kvpEntityAnalysisModelInlineFunction in kvpEntityAnalysisModelInlineFunctions)
            {
                if (kvpEntityAnalysisModelPayloadJObject.ContainsKey(kvpEntityAnalysisModelInlineFunction.Name))
                {
                    continue;
                }

                var value = context.EntityAnalysisModelInstanceEntryPayload.Payload.FirstOrDefault(f =>
                    f.Key == kvpEntityAnalysisModelInlineFunction.Name);

                if (value.Key != null)
                {
                    switch (value.Value.Type)
                    {
                        case InternalValue.ValueType.String:
                        {
                            kvpEntityAnalysisModelPayloadJObject.Add(
                                new JProperty(kvpEntityAnalysisModelInlineFunction.Name, value.Value.AsString()));

                            break;
                        }
                        case InternalValue.ValueType.Guid:
                        {
                            kvpEntityAnalysisModelPayloadJObject.Add(
                                new JProperty(kvpEntityAnalysisModelInlineFunction.Name, value.Value.AsGuid()));

                            break;
                        }
                        case InternalValue.ValueType.DateTime:
                        {
                            kvpEntityAnalysisModelPayloadJObject.Add(new JProperty(
                                kvpEntityAnalysisModelInlineFunction.Name, value.Value.AsDateTime().ToString("O")));

                            break;
                        }
                        case InternalValue.ValueType.Bool:
                        {
                            kvpEntityAnalysisModelPayloadJObject.Add(
                                new JProperty(kvpEntityAnalysisModelInlineFunction.Name, value.Value.AsBool()));

                            break;
                        }
                        case InternalValue.ValueType.Int:
                        {
                            kvpEntityAnalysisModelPayloadJObject.Add(
                                new JProperty(kvpEntityAnalysisModelInlineFunction.Name, value.Value.AsInt()));

                            break;
                        }
                        case InternalValue.ValueType.Double:
                        {
                            kvpEntityAnalysisModelPayloadJObject.Add(
                                new JProperty(kvpEntityAnalysisModelInlineFunction.Name, value.Value.AsDouble()));

                            break;
                        }
                        case InternalValue.ValueType.None:
                            break;
                        default:
                            throw new ArgumentOutOfRangeException(null, "The internal value type is not supported.");
                    }
                }
            }
        }

        private static void AddActivationToJObject(Context.Context context, JObject jObject)
        {
            var kvpModelActivationRules = context.Snapshot.ModelActivationRules
                .Where(w => w.ResponsePayload).ToArray();

            if (kvpModelActivationRules.Length == 0)
            {
                return;
            }

            var kvpModelActivationRulesJObject = new JObject();
            jObject.Add("Activation", kvpModelActivationRulesJObject);

            foreach (var kvpModelActivationRule in kvpModelActivationRules)
            {
                var (key, value) =
                    context.EntityAnalysisModelInstanceEntryPayload.Activation.FirstOrDefault(f =>
                        f.Key == kvpModelActivationRule.Name);

                if (key != null)
                {
                    kvpModelActivationRulesJObject.Add(new JProperty(kvpModelActivationRule.Name,
                        JObject.FromObject(value)));
                }
            }
        }

        private static void AddThresholdBreachToJObject(Context.Context context, JObject jObject)
        {
            var breaches = context.EntityAnalysisModelInstanceEntryPayload.ThresholdBreach;

            if (breaches == null)
            {
                return;
            }

            var returned = context.Snapshot.ExhaustiveModels.Where(w => w.ResponsePayload).Select(s => s.Name)
                .Concat(context.Snapshot.AdvancedAnalyticsModels.Where(w => w.ResponsePayload).Select(s => s.Name))
                .Concat(context.Snapshot.EntityAnalysisModelAdaptations.Where(w => w.ResponsePayload)
                    .Select(s => s.Name))
                .Where(breaches.ContainsKey).Distinct().ToArray();

            if (returned.Length == 0)
            {
                return;
            }

            var thresholdBreachJObject = new JObject();
            jObject.Add("ThresholdBreach", thresholdBreachJObject);

            foreach (var name in returned)
            {
                thresholdBreachJObject.Add(new JProperty(name, breaches[name]));
            }
        }

        private static void AddExhaustiveAdaptationToJObject(Context.Context context, JObject jObject)
        {
            var kvpExhaustiveModels = context.Snapshot.ExhaustiveModels
                .Where(w => w.ResponsePayload).ToArray();

            if (kvpExhaustiveModels.Length == 0)
            {
                return;
            }

            var kvpExhaustiveModelsJObject = new JObject();
            jObject.Add("ExhaustiveAdaptation", kvpExhaustiveModelsJObject);

            foreach (var kvpExhaustiveModel in kvpExhaustiveModels)
            {
                var (key, value) =
                    context.EntityAnalysisModelInstanceEntryPayload.ExhaustiveAdaptation.FirstOrDefault(f =>
                        f.Key == kvpExhaustiveModel.Name);

                if (key != null)
                {
                    kvpExhaustiveModelsJObject.Add(new JProperty(kvpExhaustiveModel.Name, value.AsDouble()));
                }
            }
        }

        private static void AddAdvancedAnalyticsAdaptationToJObject(Context.Context context, JObject jObject)
        {
            var models = context.Snapshot.AdvancedAnalyticsModels
                .Where(w => w.ResponsePayload).ToArray();

            if (models.Length == 0)
            {
                return;
            }

            var modelsJObject = new JObject();
            jObject.Add("AdvancedAnalyticsAdaptation", modelsJObject);

            foreach (var model in models)
            {
                var (key, value) =
                    context.EntityAnalysisModelInstanceEntryPayload.AdvancedAnalyticsAdaptation.FirstOrDefault(f =>
                        f.Key == model.Name);

                if (key != null)
                {
                    modelsJObject.Add(new JProperty(model.Name, value));
                }
            }
        }

        private static void AddGraphToJObject(Context.Context context, JObject jObject, JsonSerializer serializer)
        {
            var entities = context.Snapshot.GraphRecall.Entities.Where(w => w.ResponsePayload).ToArray();

            if (entities.Length == 0)
            {
                return;
            }

            var graphJObject = new JObject();
            jObject.Add("Graph", graphJObject);

            foreach (var entity in entities)
            {
                if (context.EntityAnalysisModelInstanceEntryPayload.Graph.TryGetValue(entity.Name, out var value) &&
                    value != null)
                {
                    graphJObject.Add(new JProperty(entity.Name, JObject.FromObject(value, serializer)));
                }
            }
        }

        private static void AddSvirfdToJObject(Context.Context context, JObject jObject)
        {
            var entities = context.Snapshot.Svirfd.Entities.Where(w => w.ResponsePayload).ToArray();

            if (entities.Length == 0)
            {
                return;
            }

            var svirfdJObject = new JObject();
            jObject.Add("Svirfd", svirfdJObject);

            foreach (var entity in entities)
            {
                svirfdJObject.Add(new JProperty(entity.Name,
                    context.EntityAnalysisModelInstanceEntryPayload.Svirfd.TryGetValue(entity.Name, out var record) &&
                    record != null
                        ? JObject.Parse(SvirfdJson.Serialize(record))
                        : null));
            }
        }

        private static void AddHttpAdaptationToJObject(Context.Context context, JObject jObject)
        {
            var kvpEntityAnalysisModelAdaptations = context.Snapshot
                .EntityAnalysisModelAdaptations.Where(w => w.ResponsePayload).ToArray();

            if (kvpEntityAnalysisModelAdaptations.Length == 0)
            {
                return;
            }

            var kvpEntityAnalysisModelAdaptationsJObject = new JObject();
            jObject.Add("HttpAdaptation", kvpEntityAnalysisModelAdaptationsJObject);

            foreach (var kvpEntityAnalysisModelAdaptation in kvpEntityAnalysisModelAdaptations)
            {
                var (key, value) =
                    context.EntityAnalysisModelInstanceEntryPayload.HttpAdaptation.FirstOrDefault(f =>
                        f.Key == kvpEntityAnalysisModelAdaptation.Name);

                if (key != null)
                {
                    kvpEntityAnalysisModelAdaptationsJObject.Add(new JProperty(kvpEntityAnalysisModelAdaptation.Name,
                        value.Value));
                }
            }
        }

        private static void AddAbstractionCalculationToJObject(Context.Context context, JObject jObject)
        {
            var kvpEntityAnalysisModelAbstractionCalculations = context.Snapshot
                .EntityAnalysisModelAbstractionCalculations.Where(w => w.ResponsePayload).ToArray();

            if (kvpEntityAnalysisModelAbstractionCalculations.Length == 0)
            {
                return;
            }

            var kvpEntityAnalysisModelAbstractionCalculationsJObject = new JObject();
            jObject.Add("AbstractionCalculation", kvpEntityAnalysisModelAbstractionCalculationsJObject);

            foreach (var kvpEntityAnalysisModelAbstractionCalculation in kvpEntityAnalysisModelAbstractionCalculations)
            {
                var (key, value) =
                    context.EntityAnalysisModelInstanceEntryPayload.AbstractionCalculation.FirstOrDefault(f =>
                        f.Key == kvpEntityAnalysisModelAbstractionCalculation.Name);

                if (key != null)
                {
                    kvpEntityAnalysisModelAbstractionCalculationsJObject.Add(
                        new JProperty(kvpEntityAnalysisModelAbstractionCalculation.Name, value.AsDouble()));
                }
            }
        }

        private static void AddAbstractionToJObject(Context.Context context, JObject jObject)
        {
            var kvpAbstractions = context.Snapshot.ModelAbstractionRules
                .Where(w => w.ResponsePayload).ToArray();

            if (kvpAbstractions.Length == 0)
            {
                return;
            }

            var kvpAbstractionsJObject = new JObject();
            jObject.Add("Abstraction", kvpAbstractionsJObject);

            foreach (var kvpAbstraction in kvpAbstractions)
            {
                var (key, value) =
                    context.EntityAnalysisModelInstanceEntryPayload.Abstraction.FirstOrDefault(f =>
                        f.Key == kvpAbstraction.Name);

                if (key != null)
                {
                    kvpAbstractionsJObject.Add(new JProperty(kvpAbstraction.Name, value.AsDouble()));
                }
            }
        }

        private static void AddSanctionToJObject(Context.Context context, JObject jObject)
        {
            var kvpEntityAnalysisModelSanctions = context.Snapshot.EntityAnalysisModelSanctions
                .Where(w => w.ResponsePayload).ToArray();

            if (kvpEntityAnalysisModelSanctions.Length == 0)
            {
                return;
            }

            var kvpEntityAnalysisModelSanctionsJObject = new JObject();
            jObject.Add("Sanction", kvpEntityAnalysisModelSanctionsJObject);

            foreach (var kvpEntityAnalysisModelSanction in kvpEntityAnalysisModelSanctions)
            {
                var (key, value) =
                    context.EntityAnalysisModelInstanceEntryPayload.Sanction.FirstOrDefault(f =>
                        f.Key == kvpEntityAnalysisModelSanction.Name);

                if (key != null)
                {
                    kvpEntityAnalysisModelSanctionsJObject.Add(new JProperty(kvpEntityAnalysisModelSanction.Name,
                        value.AsDouble()));
                }
            }
        }

        private static void AddTtlCounterToJObject(Context.Context context, JObject jObject)
        {
            var kvpModelTtlCounters = context.Snapshot.ModelTtlCounters
                .Where(w => w.ResponsePayload).ToArray();

            if (kvpModelTtlCounters.Length == 0)
            {
                return;
            }

            var kvpModelTtlCountersJObject = new JObject();
            jObject.Add("TtlCounter", kvpModelTtlCountersJObject);

            foreach (var kvpModelTtlCounter in kvpModelTtlCounters)
            {
                var (key, value) =
                    context.EntityAnalysisModelInstanceEntryPayload.TtlCounter.FirstOrDefault(f =>
                        f.Key == kvpModelTtlCounter.Name);

                if (key != null)
                {
                    kvpModelTtlCountersJObject.Add(new JProperty(kvpModelTtlCounter.Name, value.AsDouble()));
                }
            }
        }

        private static void AddDictionaryToJObject(Context.Context context, JObject jObject)
        {
            var responsePayloadDictionaryNames = context.Snapshot.KvpDictionaries
                .Where(w => w.Value.ResponsePayload)
                .Select(s => s.Value.Name)
                .ToHashSet();

            if (responsePayloadDictionaryNames.Count <= 0)
            {
                return;
            }

            var kvpDictionariesJObject = new JObject();
            jObject.Add("Dictionary", kvpDictionariesJObject);

            foreach (var kvpDictionary in context.EntityAnalysisModelInstanceEntryPayload.Dictionary
                         .Where(w => responsePayloadDictionaryNames.Contains(w.Key)))
            {
                kvpDictionariesJObject.Add(new JProperty(kvpDictionary.Key, kvpDictionary.Value.AsDouble()));
            }
        }

        private static void AddInvokeTaskPerformanceToJObject(Context.Context context, JObject jObject,
            JsonSerializer serializer)
        {
            var invokeTaskPerformance = context.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance;

            var invokeTaskPerformanceJObject = new JObject
            {
                { "totalDurationMicroseconds", invokeTaskPerformance.TotalDurationMicroseconds },
                { "memory", invokeTaskPerformance.Memory }
            };

            if (invokeTaskPerformance.TaskWrapperStats != null)
            {
                invokeTaskPerformanceJObject.Add("taskWrapperStats",
                    JToken.FromObject(invokeTaskPerformance.TaskWrapperStats, serializer));
            }

            if (context.EntityAnalysisModel.Flags.EnableTrace && invokeTaskPerformance.Stages != null)
            {
                invokeTaskPerformanceJObject.Add("stages", JToken.FromObject(invokeTaskPerformance.Stages, serializer));
            }

            jObject.Add("invokeTaskPerformance", invokeTaskPerformanceJObject);
        }

        private static void AddLogsToJObject(Context.Context context, JObject jObject, JsonSerializer serializer)
        {
            if (!context.EntityAnalysisModel.Flags.EnableLogsInResponse)
            {
                return;
            }

            var logs = context.EntityAnalysisModelInstanceEntryPayload.Logs;

            if (logs != null)
            {
                jObject.Add("logs", JToken.FromObject(logs, serializer));
            }
        }

        private static void AddResponseTimePipelineToJObject(Context.Context context, JObject jObject,
            JsonSerializer serializer)
        {
            var responseTimePipeline = context.EntityAnalysisModelInstanceEntryPayload.ResponseTimePipeline;

            if (responseTimePipeline != null)
            {
                jObject.Add("responseTimePipeline", JToken.FromObject(responseTimePipeline, serializer));
            }
        }

        private static void AddHoldToJObject(Context.Context context, JObject jObject)
        {
            var hold = context.EntityAnalysisModelInstanceEntryPayload.Hold;

            if (hold == null)
            {
                return;
            }

            jObject.Add("Hold", new JObject
            {
                { "StateId", hold.StateId },
                { "State", ((ResponseHoldState)hold.StateId).ToString() },
                { "RangeName", hold.RangeName },
                { "Elevation", hold.Elevation },
                { "StampedDate", hold.StampedDate }
            });
        }

        private static void AddCreateCaseToJObject(Context.Context context, JObject jObject)
        {
            if (context.EntityAnalysisModelInstanceEntryPayload.CreateCase != null)
            {
                jObject.Add("CreateCase",
                    JToken.FromObject(context.EntityAnalysisModelInstanceEntryPayload.CreateCase));
            }
        }

        private static JObject CreateJObject(Context.Context context)
        {
            var jObject = new JObject
            {
                {
                    "CreatedDate", context.EntityAnalysisModelInstanceEntryPayload.CreatedDate
                },
                {
                    "EntityAnalysisModelInstanceEntryGuid",
                    context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid
                },
                {
                    "EntityInstanceEntryId", context.EntityAnalysisModelInstanceEntryPayload.EntityInstanceEntryId
                },
                {
                    "ReferenceDate", context.EntityAnalysisModelInstanceEntryPayload.ReferenceDate
                },
                {
                    "ResponseElevation",
                    JToken.FromObject(context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation)
                },
                {
                    "ImplicitAsyncTimedOut", context.EntityAnalysisModelInstanceEntryPayload.ImplicitAsyncTimedOut
                }
            };

            return jObject;
        }
    }
}