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
using Jube.Data.Reporting.Models;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Newtonsoft.Json.Linq;

namespace Jube.Engine.EntityAnalysisModelInvoke.Replay
{
    public sealed class ReplayPayloadBuilder
    {
        private readonly Dictionary<string, int> definitions = new(StringComparer.Ordinal);
        private readonly HashSet<string> recomputed = new(StringComparer.Ordinal);
        private readonly string referenceDateName;

        public ReplayPayloadBuilder(ModelSnapshot snapshot, References references)
        {
            referenceDateName = references.ReferenceDateName;

            foreach (var xPath in snapshot.EntityAnalysisModelRequestXPaths)
            {
                definitions.TryAdd(xPath.Name, xPath.DataTypeId);
            }

            foreach (var inlineFunction in snapshot.EntityAnalysisModelInlineFunctions)
            {
                recomputed.Add(inlineFunction.Name);
            }

            foreach (var script in snapshot.EntityAnalysisModelInlineScripts)
            {
                foreach (var (name, attribute) in script.EntityAnalysisModelInlineScriptPropertyAttributes)
                {
                    definitions.TryAdd(name, DataTypeOf(attribute.PropertyType));
                }
            }
        }

        public ReplayPayloadResult Build(ArchivedTransactionRow row)
        {
            JObject document;
            ReplayArchivedTransaction archived;

            try
            {
                document = ReplayArchivedTransactionReader.Parse(row.Json ?? string.Empty);
                archived = ReplayArchivedTransactionReader.Read(row, document);
            }
            catch (Exception ex) when (ex is Newtonsoft.Json.JsonException or ArgumentException or InvalidCastException
                                           or FormatException)
            {
                return new ReplayPayloadResult(null, null, ReplayRowError.DocumentUnreadable, null);
            }

            var archivedPayload = document["payload"] as JObject;
            var payload = new DictionaryNoBoxing<string>(Math.Max((archivedPayload?.Count ?? 0) + 8, 16));

            if (!string.IsNullOrEmpty(referenceDateName))
            {
                payload.TryAdd(referenceDateName, row.ReferenceDate);
            }

            if (archivedPayload == null)
            {
                return new ReplayPayloadResult(payload, archived, ReplayRowError.None, null);
            }

            foreach (var property in archivedPayload.Properties())
            {
                if (property.Name == referenceDateName || recomputed.Contains(property.Name))
                {
                    continue;
                }

                if (definitions.TryGetValue(property.Name, out var dataTypeId))
                {
                    if (!ReplayFieldConverter.TryAddTyped(payload, property.Name, property.Value, dataTypeId))
                    {
                        return new ReplayPayloadResult(null, archived, ReplayRowError.FieldDoesNotConvert,
                            property.Name);
                    }
                }
                else
                {
                    ReplayFieldConverter.AddCarried(payload, property.Name, property.Value);
                }
            }

            return new ReplayPayloadResult(payload, archived, ReplayRowError.None, null);
        }

        public static int DataTypeOf(Type propertyType)
        {
            var type = Nullable.GetUnderlyingType(propertyType) ?? propertyType;

            if (type == typeof(int))
            {
                return 2;
            }

            if (type == typeof(double))
            {
                return 3;
            }

            if (type == typeof(DateTime))
            {
                return 4;
            }

            return type == typeof(bool) ? 5 : 1;
        }
    }
}
