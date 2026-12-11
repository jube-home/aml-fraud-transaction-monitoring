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
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Extraction.Extensions.YourNamespace.Extensions;
using Jube.Engine.EntityAnalysisModelInvoke.Extraction.Helpers;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Replay;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using log4net;
using Jube.TaskCancellation.TaskHelper;

namespace Jube.Engine.EntityAnalysisModelInvoke.Extraction
{
    using EntityAnalysisModel = EntityAnalysisModel;

    public class EntityAnalysisModelDictionaryNoBoxingExtractor(
        EntityAnalysisModel entityAnalysisModel,
        IReadOnlyDictionary<int, EntityAnalysisModel> availableModels,
        DynamicEnvironment.DynamicEnvironment environment,
        ILog log)
    {
        private readonly Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.ModelSnapshot snapshot =
            entityAnalysisModel.Snapshot;

        private readonly
            IReadOnlyDictionary<int, Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.ModelSnapshot>
            availableSnapshots =
                availableModels.ToDictionary(kv => kv.Key, kv => kv.Value.Snapshot);

        public Context.Context CreateContext(
            DictionaryNoBoxing<string> payload, int entityAnalysisModelReprocessingRuleInstanceId,
            ReplayArchivedTransaction archived = null)
        {
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            var entityAnalysisModelInstanceEntryPayload =
                ExtractModelFieldsForInvocation(payload, entityAnalysisModelReprocessingRuleInstanceId, archived);

            ExtractRequestXPathForInvocation(entityAnalysisModelInstanceEntryPayload);
            ExtractArchiveKeysForInvocation(entityAnalysisModelInstanceEntryPayload);

            AllocationMeter.Begin();

            return new Context.Context
            {
                StartBytesUsed = AllocationMeter.AllocatedBytes(),
                EntityAnalysisModel = entityAnalysisModel,
                Snapshot = snapshot,
                AvailableEntityAnalysisModels = availableModels,
                AvailableSnapshots = availableSnapshots,
                EntityAnalysisModelInstanceEntryPayload = entityAnalysisModelInstanceEntryPayload,
                Stopwatch = stopwatch,
                Log = log,
                Random = new Random(Environment.TickCount ^ Guid.NewGuid().GetHashCode()),
                Environment = environment,
                Async = false
            };
        }

        private EntityAnalysisModelInstanceEntryPayload ExtractModelFieldsForInvocation(
            DictionaryNoBoxing<string> entry, int entityAnalysisModelReprocessingRuleInstanceId,
            ReplayArchivedTransaction archived)
        {
            var entityAnalysisModelInstanceEntryPayload =
                EntityAnalysisModelInstanceEntryPayloadHelpers.Create(entityAnalysisModel,
                    archived?.EntityAnalysisModelInstanceEntryGuid ?? entry["EntityAnalysisModelInstanceEntryGuid"],
                    snapshot);

            var modelEntryValue = string.Empty;
            DateTime referenceDateValue = default;

            try
            {
                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"Dictionary No Boxing to Context Extractor: EntityAnalysisModelInstanceEntryGUID is {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid}.");
                }

                modelEntryValue = entry[entityAnalysisModel.References.EntryName].ToString();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"Dictionary No Boxing to Context Extractor: EntityAnalysisModelInstanceEntryGUID is {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} ModelEntryValue is {modelEntryValue}.");
                }

                referenceDateValue = entry[entityAnalysisModel.References.ReferenceDateName];

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"Dictionary No Boxing to Context Extractor: EntityAnalysisModelInstanceEntryGUID is {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} ReferenceDateValue is {referenceDateValue}. Has created invoke instance.  Will now add the XPath values by looping through the XPath values configured for this model");
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Error(
                    $"Dictionary No Boxing to Context Extractor: EntityAnalysisModelInstanceEntryGUID is {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} ExtractModelFieldsForInvocation: has produced an error {ex}");
            }

            entityAnalysisModelInstanceEntryPayload.EntityInstanceEntryId = modelEntryValue;
            entityAnalysisModelInstanceEntryPayload.ReferenceDate = referenceDateValue;
            entityAnalysisModelInstanceEntryPayload.Payload = entry;
            entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelReprocessingRuleInstanceId =
                entityAnalysisModelReprocessingRuleInstanceId;

            if (archived == null)
            {
                return entityAnalysisModelInstanceEntryPayload;
            }

            entityAnalysisModelInstanceEntryPayload.ArchivedTransaction = archived;
            entityAnalysisModelInstanceEntryPayload.Tag = archived.Tag;
            entityAnalysisModelInstanceEntryPayload.CreatedDate = archived.CreatedDate;

            if (archived.ResponseElevationCreatedDate.HasValue)
            {
                entityAnalysisModelInstanceEntryPayload.ResponseElevation = new ResponseElevation
                    { CreatedDate = archived.ResponseElevationCreatedDate.Value };
            }

            return entityAnalysisModelInstanceEntryPayload;
        }

        private void ExtractArchiveKeysForInvocation(
            EntityAnalysisModelInstanceEntryPayload entityAnalysisModelInstanceEntryPayload)
        {
            var keyed = new HashSet<string>(StringComparer.Ordinal);

            foreach (var xPath in snapshot.EntityAnalysisModelRequestXPaths)
            {
                if (!xPath.ReportTable ||
                    !entityAnalysisModelInstanceEntryPayload.Payload.TryGetValue(xPath.Name, out var value))
                {
                    continue;
                }

                keyed.Add(xPath.Name);

                entityAnalysisModelInstanceEntryPayload.ArchiveKeys.AddArchiveKey(xPath,
                    entityAnalysisModelInstanceEntryPayload, value);
            }

            foreach (var (name, attribute) in snapshot.EntityAnalysisModelInlineScripts
                         .SelectMany(s => s.EntityAnalysisModelInlineScriptPropertyAttributes))
            {
                if (!attribute.ReportTable || !keyed.Add(name) ||
                    !entityAnalysisModelInstanceEntryPayload.Payload.TryGetValue(name, out var value))
                {
                    continue;
                }

                entityAnalysisModelInstanceEntryPayload.ArchiveKeys.AddArchiveKey(
                    new EntityAnalysisModelRequestXPath { Name = name, ReportTable = true },
                    entityAnalysisModelInstanceEntryPayload, value);
            }

            if (log.IsInfoEnabled)
            {
                log.Info(
                    $"Dictionary No Boxing to Context Extractor: EntityAnalysisModelInstanceEntryGUID is {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} has added {entityAnalysisModelInstanceEntryPayload.ArchiveKeys.Count} archive keys for the request XPath fields flagged as archive keys.");
            }
        }

        private void ExtractRequestXPathForInvocation(
            EntityAnalysisModelInstanceEntryPayload entityAnalysisModelInstanceEntryPayload)
        {
            try
            {
                foreach (var xPath in
                         from xPathLinq in snapshot.EntityAnalysisModelRequestXPaths
                         where !entityAnalysisModelInstanceEntryPayload.Payload.ContainsKey(xPathLinq.Name)
                         select xPathLinq)
                {
                    if (string.IsNullOrEmpty(xPath.DefaultValue))
                    {
                        if (log.IsInfoEnabled)
                        {
                            log.Info(
                                $"Dictionary No Boxing to Context Extractor: EntityAnalysisModelInstanceEntryGUID is {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} XPath {xPath.Name} was not in the original payload and no Default is configured.");
                        }

                        continue;
                    }

                    switch (xPath.DataTypeId)
                    {
                        case 1:
                        case 8:
                            entityAnalysisModelInstanceEntryPayload.Payload.TryAdd(xPath.Name, xPath.DefaultValue);
                            break;
                        case 2:
                            if (int.TryParse(xPath.DefaultValue, out var intVal))
                            {
                                entityAnalysisModelInstanceEntryPayload.Payload.TryAdd(xPath.Name, intVal);
                            }

                            break;
                        case 4:
                            break;
                        case 5:
                            entityAnalysisModelInstanceEntryPayload.Payload.TryAdd(xPath.Name,
                                xPath.DefaultValue.Equals("true", StringComparison.OrdinalIgnoreCase) ||
                                xPath.DefaultValue == "1");

                            break;
                        case 3:
                        case 6:
                        case 7:
                            if (double.TryParse(xPath.DefaultValue, NumberStyles.Float | NumberStyles.AllowThousands,
                                    CultureInfo.InvariantCulture, out var dblVal))
                            {
                                entityAnalysisModelInstanceEntryPayload.Payload.TryAdd(xPath.Name, dblVal);
                            }

                            break;
                        default:
                            entityAnalysisModelInstanceEntryPayload.Payload.TryAdd(xPath.Name, xPath.DefaultValue);
                            break;
                    }

                    if (log.IsInfoEnabled)
                    {
                        log.Info(
                            $"Dictionary No Boxing to Context Extractor: EntityAnalysisModelInstanceEntryGUID is {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} added {xPath.Name} with Default value {xPath.DefaultValue} as it was not in the original payload.");
                    }
                }

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"Dictionary No Boxing to Context Extractor: EntityAnalysisModelInstanceEntryGUID is {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} has added all request XPath fields,  will now start the invoke.");
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Error(
                    $"Dictionary No Boxing to Context Extractor: EntityAnalysisModelInstanceEntryGUID is {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} has produced an error {ex}");
            }
        }
    }
}