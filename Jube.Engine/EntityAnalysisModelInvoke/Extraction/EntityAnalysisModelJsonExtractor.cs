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
using System.IO;
using Jube.Cryptography;
using Jube.Data.Poco;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.Engine.EntityAnalysisModelInvoke.Extraction.Extensions.YourNamespace.Extensions;
using Jube.Engine.EntityAnalysisModelInvoke.Extraction.Helpers;
using Jube.Engine.EntityAnalysisModelInvoke.Extraction.Interfaces;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using System.Linq;
using log4net;
using Jube.TaskCancellation.TaskHelper;

namespace Jube.Engine.EntityAnalysisModelInvoke.Extraction
{
    using EntityAnalysisModel = EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

    public class EntityAnalysisModelJsonExtractor(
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
            MemoryStream inputStream, Guid entityAnalysisModelInstanceEntryGuid = default,
            DateTime? receivedReferenceDate = null)
        {
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            var entityAnalysisModelInstanceEntryPayload =
                EntityAnalysisModelInstanceEntryPayloadHelpers.Create(entityAnalysisModel,
                    entityAnalysisModelInstanceEntryGuid, snapshot);

            entityAnalysisModelInstanceEntryPayload.Payload =
                new DictionaryNoBoxing<string>(snapshot.PayloadInitialSize);

            var reportDatabaseValues = new List<ArchiveKey>();
            entityAnalysisModelInstanceEntryPayload.ArchiveKeys = reportDatabaseValues;

            var requestJson = ParseJson(inputStream, entityAnalysisModel,
                entityAnalysisModelInstanceEntryPayload);

            requestJson.AttachDocument(entityAnalysisModelInstanceEntryPayload);

            var (entryId, referenceDate) = ExtractEntryAndReferenceDate(requestJson,
                entityAnalysisModel, entityAnalysisModelInstanceEntryPayload.Payload, receivedReferenceDate);

            entityAnalysisModelInstanceEntryPayload.EntityInstanceEntryId = entryId;
            entityAnalysisModelInstanceEntryPayload.ReferenceDate = referenceDate;

            ProcessRequestXPaths(requestJson,
                entityAnalysisModelInstanceEntryPayload, entityAnalysisModelInstanceEntryPayload.Payload,
                reportDatabaseValues);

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

        private IRequestFieldAccessor ParseJson(MemoryStream inputStream, EntityAnalysisModel model,
            EntityAnalysisModelInstanceEntryPayload payload)
        {
            if (inputStream.Length == 0)
            {
                log.Info(
                    $"Json to Context Extractor: GUID payload {payload.EntityAnalysisModelInstanceEntryGuid} model id is {model.Instance.Id} has zero content length.");

                return RequestAccessorFactory.Create(model, snapshot, inputStream);
            }

            inputStream.Position = 0;
            var json = RequestAccessorFactory.Create(model, snapshot, inputStream);

            log.Info(
                $"Json to Context Extractor: GUID payload {payload.EntityAnalysisModelInstanceEntryGuid} model id is {model.Instance.Id} {model.Flags.PayloadFormat.ToString().ToUpperInvariant()} parsed successfully.");

            return json;
        }

        private (string entryId, DateTime referenceDate) ExtractEntryAndReferenceDate(
            IRequestFieldAccessor json,
            EntityAnalysisModel model,
            DictionaryNoBoxing<string> payload,
            DateTime? receivedReferenceDate)
        {
            var modelEntryValue = "";
            var referenceDateValue = DateTime.UtcNow;

            try
            {
                var entryValue = json.SelectToString(model.References.EntryXPath);

                if (entryValue != null)
                {
                    modelEntryValue = entryValue;
                }

                log.Info(
                    $"Json to Context Extractor: Entity {model.Instance.Id}: extracted entry via {model.References.EntryXPath}");
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"Json to Context Extractor: Could not extract entry path {model.References.EntryXPath}: {ex.GetType().Name}");
                }
            }

            try
            {
                referenceDateValue = json.ReferenceDate(
                    model.References.ReferenceDatePayloadLocationTypeId, model.References.ReferenceDateXpath,
                    AssumeLocalDates(), DateTime.UtcNow);

                log.Info(
                    $"Json to Context Extractor: Entity {model.Instance.Id}: extracted reference date {referenceDateValue}");
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"Json to Context Extractor: Could not extract reference date: {ex.GetType().Name}");
                }
            }

            referenceDateValue = receivedReferenceDate ?? referenceDateValue;

            payload.TryAdd(model.References.ReferenceDateName, referenceDateValue);
            payload.TryAdd(model.References.EntryName, modelEntryValue);

            return (modelEntryValue, referenceDateValue);
        }

        private void ProcessRequestXPaths(
            IRequestFieldAccessor json,
            EntityAnalysisModelInstanceEntryPayload entityInstanceEntryPayloadStore,
            DictionaryNoBoxing<string> payload,
            List<ArchiveKey> reportDatabaseValues)
        {
            if (snapshot?.EntityAnalysisModelRequestXPaths == null)
            {
                return;
            }

            if (log.IsInfoEnabled)
            {
                log.Info(
                    $"Json to Context Extractor: GUID payload {entityInstanceEntryPayloadStore.EntityAnalysisModelInstanceEntryGuid} model id {entityAnalysisModel.Instance.Id} beginning request XPath extraction.");
            }

            foreach (var xPath in snapshot.EntityAnalysisModelRequestXPaths)
            {
                try
                {
                    if (payload.ContainsKey(xPath.Name))
                    {
                        if (log.IsInfoEnabled)
                        {
                            log.Info(
                                $"Json to Context Extractor: GUID payload {entityInstanceEntryPayloadStore.EntityAnalysisModelInstanceEntryGuid} duplicate key {xPath.Name} detected, skipping extraction.");
                        }

                        continue;
                    }

                    if (log.IsInfoEnabled)
                    {
                        log.Info(
                            $"Json to Context Extractor: GUID payload {entityInstanceEntryPayloadStore.EntityAnalysisModelInstanceEntryGuid} evaluating {xPath.Name} with path {xPath.XPath}.");
                    }

                    if (TryProcessDirectTypedInsertion(json, entityInstanceEntryPayloadStore, xPath, payload,
                            reportDatabaseValues))
                    {
                        continue;
                    }

                    var (value, defaultFallback, error) = json.Select(xPath.XPath, xPath.DefaultValue);

                    if (error != null && log.IsInfoEnabled)
                    {
                        log.Info(defaultFallback
                            ? $"Json to Context Extractor: GUID payload {entityInstanceEntryPayloadStore.EntityAnalysisModelInstanceEntryGuid} XPath {xPath.XPath} failed: {error.Message}. Using default {xPath.DefaultValue}."
                            : $"Json to Context Extractor: GUID payload {entityInstanceEntryPayloadStore.EntityAnalysisModelInstanceEntryGuid} XPath {xPath.XPath} failed: {error.Message}. Default value is null and will be skipped.");
                    }

                    if (value == null)
                    {
                        continue;
                    }

                    ProcessTypedInsertion(entityInstanceEntryPayloadStore,
                        xPath,
                        value,
                        defaultFallback,
                        payload,
                        reportDatabaseValues);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    log.Error(
                        $"Json to Context Extractor: GUID payload {entityInstanceEntryPayloadStore.EntityAnalysisModelInstanceEntryGuid} unhandled error processing {xPath.Name}: {ex}");
                }
            }
        }

        private bool AssumeLocalDates()
        {
            return environment.AppSettings("AssumeLocalDateInPayloadExtraction")
                .Equals("True", StringComparison.CurrentCultureIgnoreCase);
        }

        private bool TryProcessDirectTypedInsertion(
            IRequestFieldAccessor json,
            EntityAnalysisModelInstanceEntryPayload entityAnalysisModelInstanceEntryPayload,
            EntityAnalysisModelRequestXPath xPath,
            DictionaryNoBoxing<string> payload,
            List<ArchiveKey> reportDatabaseValues)
        {
            try
            {
                switch (xPath.DataTypeId)
                {
                    case 2:
                        if (!json.TryGetInt32(xPath.XPath, out var intVal))
                        {
                            return false;
                        }

                        payload.TryAdd(xPath.Name, intVal);

                        reportDatabaseValues.AddArchiveKey(xPath, entityAnalysisModelInstanceEntryPayload,
                            valueInt: intVal);

                        if (log.IsInfoEnabled)
                        {
                            LogDirectTypedInsertion(entityAnalysisModelInstanceEntryPayload, xPath, "integer");
                        }

                        return true;
                    case 5:
                        if (!json.TryGetBoolean(xPath.XPath, out var boolVal))
                        {
                            return false;
                        }

                        payload.TryAdd(xPath.Name, boolVal);

                        reportDatabaseValues.AddArchiveKey(xPath, entityAnalysisModelInstanceEntryPayload,
                            valueBool: boolVal);

                        if (log.IsInfoEnabled)
                        {
                            LogDirectTypedInsertion(entityAnalysisModelInstanceEntryPayload, xPath, "boolean");
                        }

                        return true;
                    case 3:
                    case 6:
                    case 7:
                        if (!json.TryGetDouble(xPath.XPath, out var dblVal))
                        {
                            return false;
                        }

                        payload.TryAdd(xPath.Name, dblVal);

                        reportDatabaseValues.AddArchiveKey(xPath, entityAnalysisModelInstanceEntryPayload,
                            valueFloat: dblVal);

                        if (log.IsInfoEnabled)
                        {
                            LogDirectTypedInsertion(entityAnalysisModelInstanceEntryPayload, xPath, "double");
                        }

                        return true;
                    default:
                        return false;
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                json.TrySelectToString(xPath.XPath, out var value);

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"Json to Context Extractor: {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} error parsing {xPath.Name}. Defaulting to string insert.");
                }

                payload.TryAdd(xPath.Name, value);

                return true;
            }
        }

        private void LogDirectTypedInsertion(
            EntityAnalysisModelInstanceEntryPayload entityAnalysisModelInstanceEntryPayload,
            EntityAnalysisModelRequestXPath xPath,
            string kind)
        {
            if (!log.IsDebugEnabled)
            {
                return;
            }

            log.Debug(
                $"Json to Context Extractor: {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} processed field {xPath.Name} of type {xPath.DataTypeId} as {kind}.");
        }

        private void ProcessTypedInsertion(
            EntityAnalysisModelInstanceEntryPayload entityAnalysisModelInstanceEntryPayload,
            EntityAnalysisModelRequestXPath xPath,
            string value,
            bool defaultFallback,
            DictionaryNoBoxing<string> payload,
            List<ArchiveKey> reportDatabaseValues)
        {
            try
            {
                switch (xPath.DataTypeId)
                {
                    case 1:
                        value = xPath.EncryptionId switch
                        {
                            1 => entityAnalysisModel.Services.AesEncryption.Encrypt(value, IvMode.Deterministic),
                            2 => entityAnalysisModel.Services.AesEncryption.Encrypt(value, IvMode.Random),
                            _ => value
                        };

                        payload.TryAdd(xPath.Name, value);

                        entityAnalysisModel.ResolveDictionaryValueForField(snapshot,
                            entityAnalysisModelInstanceEntryPayload, log,
                            xPath.Name);

                        reportDatabaseValues.AddArchiveKey(xPath, entityAnalysisModelInstanceEntryPayload, value);

                        if (log.IsInfoEnabled)
                        {
                            log.Info(
                                $"Json to Context Extractor: GUID payload {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} XPath {xPath.XPath} as string {(defaultFallback ? "is default" : string.Empty)}.");
                        }

                        break;
                    case 8:
                        payload.TryAdd(xPath.Name, value);

                        entityAnalysisModel.ResolveDictionaryValueForField(snapshot,
                            entityAnalysisModelInstanceEntryPayload, log,
                            xPath.Name);

                        reportDatabaseValues.AddArchiveKey(xPath, entityAnalysisModelInstanceEntryPayload, value);

                        if (log.IsInfoEnabled)
                        {
                            log.Info(
                                $"Json to Context Extractor: GUID payload {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} XPath {xPath.XPath} as IP {(defaultFallback ? "is default" : string.Empty)}.");
                        }

                        break;
                    case 2:
                        if (RequestFieldExtraction.TryConvert(2, value, defaultFallback, xPath.DefaultValue,
                                AssumeLocalDates(), DateTime.UtcNow, out var intConverted))
                        {
                            var intVal = (int)intConverted;
                            payload.TryAdd(xPath.Name, intVal);

                            reportDatabaseValues.AddArchiveKey(xPath, entityAnalysisModelInstanceEntryPayload,
                                valueInt: intVal);

                            if (log.IsInfoEnabled)
                            {
                                log.Info(
                                    $"Json to Context Extractor: GUID payload {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} XPath {xPath.XPath} as integer {(defaultFallback ? "is default" : string.Empty)}.");
                            }
                        }
                        else
                        {
                            if (log.IsInfoEnabled)
                            {
                                log.Info(
                                    $"Json to Context Extractor: GUID payload {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} XPath {xPath.XPath} as null integer {(defaultFallback ? "is default" : string.Empty)}.");
                            }
                        }

                        break;
                    case 4:
                        var dateValue = RequestFieldExtraction.ConvertDate(value, defaultFallback, xPath.DefaultValue,
                            AssumeLocalDates(), DateTime.UtcNow);

                        payload.TryAdd(xPath.Name, dateValue);

                        reportDatabaseValues.AddArchiveKey(xPath, entityAnalysisModelInstanceEntryPayload,
                            valueDate: dateValue);

                        if (log.IsInfoEnabled)
                        {
                            log.Info(
                                $"Json to Context Extractor: GUID payload {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} XPath {xPath.XPath} as datetime {(defaultFallback ? "is default" : string.Empty)}.");
                        }

                        break;
                    case 5:
                        RequestFieldExtraction.TryConvert(5, value, defaultFallback, xPath.DefaultValue,
                            AssumeLocalDates(), DateTime.UtcNow, out var boolConverted);

                        var boolVal = (bool)boolConverted;
                        payload.TryAdd(xPath.Name, boolVal);

                        reportDatabaseValues.AddArchiveKey(xPath, entityAnalysisModelInstanceEntryPayload,
                            valueBool: boolVal);

                        if (log.IsInfoEnabled)
                        {
                            log.Info(
                                $"Json to Context Extractor: GUID payload {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} XPath {xPath.XPath} as boolean {(defaultFallback ? "is default" : string.Empty)}.");
                        }

                        break;
                    case 6:
                    case 7:
                    case 3:
                        if (RequestFieldExtraction.TryConvert(3, value, defaultFallback, xPath.DefaultValue,
                                AssumeLocalDates(), DateTime.UtcNow, out var dblConverted))
                        {
                            var dblVal = (double)dblConverted;
                            payload.TryAdd(xPath.Name, dblVal);

                            reportDatabaseValues.AddArchiveKey(xPath, entityAnalysisModelInstanceEntryPayload,
                                valueFloat: dblVal);

                            if (log.IsInfoEnabled)
                            {
                                log.Info(
                                    $"Json to Context Extractor: GUID payload {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} XPath {xPath.XPath} as double {(defaultFallback ? "is default" : string.Empty)}.");
                            }
                        }
                        else
                        {
                            if (log.IsInfoEnabled)
                            {
                                log.Info(
                                    $"Json to Context Extractor: GUID payload {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} XPath {xPath.XPath} as null double {(defaultFallback ? "is default" : string.Empty)}.");
                            }
                        }

                        break;

                    default:
                        payload.TryAdd(xPath.Name, value);

                        reportDatabaseValues.AddArchiveKey(xPath, entityAnalysisModelInstanceEntryPayload, value);

                        if (log.IsInfoEnabled)
                        {
                            log.Info(
                                $"Json to Context Extractor: GUID payload {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} XPath {xPath.XPath} as string {(defaultFallback ? "is default" : string.Empty)}.");
                        }

                        break;
                }

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"Json to Context Extractor: {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} processed field {xPath.Name} of type {xPath.DataTypeId}");
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"Json to Context Extractor: {entityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} error parsing {xPath.Name}. Defaulting to string insert.");
                }

                payload.TryAdd(xPath.Name, value);
            }
        }
    }
}