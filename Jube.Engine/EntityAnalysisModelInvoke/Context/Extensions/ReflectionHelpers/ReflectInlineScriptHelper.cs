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
using System.Threading.Tasks;
using Jube.Data.Poco;
using Jube.Dto.Options;

namespace Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.ReflectionHelpers
{
    using EntityAnalysisModelInlineScript =
        Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models.EntityAnalysisModelInlineScript;

    public static class ReflectInlineScriptHelper
    {
        public static async Task<bool> ExecuteAsync(
            EntityAnalysisModelInlineScript.EntityAnalysisModelInlineScript entityAnalysisModelInlineScript,
            Context context)
        {
            var instance = entityAnalysisModelInlineScript.ActivatorDelegate();

            try
            {
                if (!await entityAnalysisModelInlineScript.ExecuteAsyncDelegate(instance, context))
                {
                    return false;
                }
            }
            catch (Exception ex)
            {
                context.Log.Error($"Error executing Inline Script {entityAnalysisModelInlineScript.Id}:", ex);

                return false;
            }

            ExtractProperties(entityAnalysisModelInlineScript, instance, context);

            return true;
        }

        public static void ExtractProperties(
            EntityAnalysisModelInlineScript.EntityAnalysisModelInlineScript entityAnalysisModelInlineScript,
            object instance, Context context)
        {
            foreach (var prop in entityAnalysisModelInlineScript.EntityAnalysisModelInlineScriptPropertyAttributes)
            {
                try
                {
                    if (instance == null)
                    {
                        continue;
                    }

                    var value = prop.Value.GetValueDelegate(instance);

                    if (value == null)
                    {
                        continue;
                    }

                    var underlyingType = Nullable.GetUnderlyingType(prop.Value.PropertyType);
                    var isNullable = underlyingType != null;
                    var effectiveType = underlyingType ?? prop.Value.PropertyType;

                    if (isNullable && value == null)
                    {
                        continue;
                    }

                    if (effectiveType != typeof(string)
                        && effectiveType != typeof(int)
                        && effectiveType != typeof(bool)
                        && effectiveType != typeof(DateTime)
                        && effectiveType != typeof(double))
                    {
                        continue;
                    }

                    var writesKey = prop.Value.ReportTable
                                    && !context.EntityAnalysisModelInstanceEntryPayload.Payload.ContainsKey(prop.Key);

                    switch (value)
                    {
                        case string s:
                            context.EntityAnalysisModelInstanceEntryPayload.Payload.TryAdd(prop.Key, s);

                            context.EntityAnalysisModel.ResolveDictionaryValueForField(context.Snapshot,
                                context.EntityAnalysisModelInstanceEntryPayload, context.Log, prop.Key);

                            if (writesKey)
                            {
                                context.EntityAnalysisModelInstanceEntryPayload.ArchiveKeys.Add(new ArchiveKey
                                {
                                    ProcessingTypeId = (byte)ArchiveKeyProcessingType.Payload,
                                    Key = prop.Key,
                                    KeyValueString = value == null ? null : Convert.ToString(value),
                                    EntityAnalysisModelInstanceEntryGuid =
                                        context.EntityAnalysisModelInstanceEntryPayload
                                            .EntityAnalysisModelInstanceEntryGuid
                                });
                            }

                            break;

                        case int i:
                            context.EntityAnalysisModelInstanceEntryPayload.Payload.TryAdd(prop.Key, i);

                            if (writesKey)
                            {
                                context.EntityAnalysisModelInstanceEntryPayload.ArchiveKeys.Add(new ArchiveKey
                                {
                                    ProcessingTypeId = (byte)ArchiveKeyProcessingType.Payload,
                                    Key = prop.Key,
                                    KeyValueInteger = i,
                                    EntityAnalysisModelInstanceEntryGuid =
                                        context.EntityAnalysisModelInstanceEntryPayload
                                            .EntityAnalysisModelInstanceEntryGuid
                                });
                            }

                            break;

                        case bool b:
                            context.EntityAnalysisModelInstanceEntryPayload.Payload.TryAdd(prop.Key, b);

                            if (writesKey)
                            {
                                context.EntityAnalysisModelInstanceEntryPayload.ArchiveKeys.Add(new ArchiveKey
                                {
                                    ProcessingTypeId = (byte)ArchiveKeyProcessingType.Payload,
                                    Key = prop.Key,
                                    KeyValueBoolean = (byte)(b ? 1 : 0),
                                    EntityAnalysisModelInstanceEntryGuid =
                                        context.EntityAnalysisModelInstanceEntryPayload
                                            .EntityAnalysisModelInstanceEntryGuid
                                });
                            }

                            break;

                        case double d:
                            context.EntityAnalysisModelInstanceEntryPayload.Payload.TryAdd(prop.Key, d);

                            if (writesKey)
                            {
                                context.EntityAnalysisModelInstanceEntryPayload.ArchiveKeys.Add(new ArchiveKey
                                {
                                    ProcessingTypeId = (byte)ArchiveKeyProcessingType.Payload,
                                    Key = prop.Key,
                                    KeyValueFloat = d,
                                    EntityAnalysisModelInstanceEntryGuid =
                                        context.EntityAnalysisModelInstanceEntryPayload
                                            .EntityAnalysisModelInstanceEntryGuid
                                });
                            }

                            break;

                        case DateTime dt:
                            context.EntityAnalysisModelInstanceEntryPayload.Payload.TryAdd(prop.Key, dt);

                            if (writesKey)
                            {
                                context.EntityAnalysisModelInstanceEntryPayload.ArchiveKeys.Add(new ArchiveKey
                                {
                                    ProcessingTypeId = (byte)ArchiveKeyProcessingType.Payload,
                                    Key = prop.Key,
                                    KeyValueDate = dt,
                                    EntityAnalysisModelInstanceEntryGuid =
                                        context.EntityAnalysisModelInstanceEntryPayload
                                            .EntityAnalysisModelInstanceEntryGuid
                                });
                            }

                            break;

                        default:
                            context.EntityAnalysisModelInstanceEntryPayload.Payload.TryAdd(prop.Key, value.ToString());

                            if (writesKey)
                            {
                                context.EntityAnalysisModelInstanceEntryPayload.ArchiveKeys.Add(new ArchiveKey
                                {
                                    ProcessingTypeId = (byte)ArchiveKeyProcessingType.Payload,
                                    Key = prop.Key,
                                    KeyValueString = value.ToString(),
                                    EntityAnalysisModelInstanceEntryGuid =
                                        context.EntityAnalysisModelInstanceEntryPayload
                                            .EntityAnalysisModelInstanceEntryGuid
                                });
                            }

                            break;
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    context.Log.Error(ex.ToString());
                }
            }
        }
    }
}