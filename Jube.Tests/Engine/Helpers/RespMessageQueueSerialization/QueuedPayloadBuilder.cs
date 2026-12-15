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
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Jube.Data.Poco;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.Logs;
using Jube.GraphRecallProtocol;

namespace Jube.Test.Engine.Helpers.RespMessageQueueSerialization
{
    public sealed class QueuedPayloadBuilder(int pooledEntries)
    {
        private static readonly string[] skipped =
        [
            "ArchiveJson", "ResponseJson", "ResponseBody", "ResponseContentType", "ReprocessingArchiveBatch",
            "ArchivedTransaction", "AbstractionCoverage", "PartialHistory", "JObject", "XmlDocument",
            "SvirfdArchive", "Narrative", "RequestId", "Attribution"
        ];

        private int seed;

        public EntityAnalysisModelInstanceEntryPayload Build()
        {
            var payload = Populate<EntityAnalysisModelInstanceEntryPayload>();

            var dictionary = new DictionaryNoBoxing<string>(8);
            dictionary.Add("Text", "value");
            dictionary.Add("Integer", 42);
            dictionary.Add("Double", 12.5d);
            dictionary.Add("Whole", 3d);
            dictionary.Add("Boolean", true);
            dictionary.Add("Date", new DateTime(2026, 1, 2, 3, 4, 5, 678, DateTimeKind.Utc).AddTicks(9));
            dictionary.AddUnchecked("Identifier",
                new InternalValue(Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e")));
            dictionary.Add("Absent", null);
            payload.Payload = dictionary;

            payload.SvirfdArchiveNames = [.. payload.Svirfd.Keys];
            return payload;
        }

        public T Populate<T>()
        {
            return (T)Value(typeof(T), 0);
        }

        private object Value(Type type, int depth)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;

            if (depth > 12)
            {
                throw new InvalidOperationException($"The type graph is too deep at {type}.");
            }

            var n = ++seed;
            if (type == typeof(string))
            {
                return $"s{n}";
            }

            if (type == typeof(bool))
            {
                return true;
            }

            if (type == typeof(byte))
            {
                return (byte)(n % 200 + 1);
            }

            if (type == typeof(short))
            {
                return (short)n;
            }

            if (type == typeof(int))
            {
                return n;
            }

            if (type == typeof(long))
            {
                return 10_000_000_000L + n;
            }

            if (type == typeof(double))
            {
                return n + 0.25d;
            }

            if (type == typeof(decimal))
            {
                return n + 0.125m;
            }

            if (type == typeof(Guid))
            {
                return new Guid(n, 2, 3, [4, 5, 6, 7, 8, 9, 10, 11]);
            }

            if (type == typeof(DateTime))
            {
                return new DateTime(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc).AddTicks(n);
            }

            if (type == typeof(DateOnly))
            {
                return new DateOnly(2026, 1, 1).AddDays(n);
            }

            if (type.IsEnum)
            {
                return Enum.GetValues(type).Cast<object>().Last();
            }

            if (type == typeof(byte[]))
            {
                return new byte[] { 1, 2, (byte)n };
            }

            if (type.IsArray)
            {
                var array = Array.CreateInstance(type.GetElementType()!, 1);
                array.SetValue(Value(type.GetElementType()!, depth + 1), 0);

                return array;
            }

            if (type.IsGenericType)
            {
                var definition = type.GetGenericTypeDefinition();
                var arguments = type.GetGenericArguments();

                if (definition == typeof(PooledDictionary<,>))
                {
                    var pooled = Activator.CreateInstance(type, [null])!;

                    for (var i = 0; i < pooledEntries; i++)
                    {
                        type.GetMethod("Add")!.Invoke(pooled,
                            [$"p{n}_{i}", Value(arguments[1], depth + 1)]);
                    }

                    return pooled;
                }

                if (definition == typeof(Dictionary<,>) || definition == typeof(IReadOnlyDictionary<,>))
                {
                    var dictionary = (IDictionary)Activator.CreateInstance(
                        typeof(Dictionary<,>).MakeGenericType(arguments))!;
                    dictionary.Add($"d{n}_b", Value(arguments[1], depth + 1));
                    dictionary.Add($"d{n}_a", Value(arguments[1], depth + 1));

                    return dictionary;
                }

                if (definition == typeof(HashSet<>))
                {
                    return new HashSet<string> { $"h{n}" };
                }

                if (definition == typeof(List<>) || definition == typeof(ICollection<>)
                                                 || definition == typeof(IReadOnlyList<>) ||
                                                 definition == typeof(IReadOnlyCollection<>))
                {
                    var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(arguments[0]))!;
                    list.Add(Value(arguments[0], depth + 1));
                    list.Add(Value(arguments[0], depth + 1));

                    return list;
                }
            }

            if (type == typeof(ArchiveKey))
            {
                return new ArchiveKey
                {
                    ProcessingTypeId = 5, Key = $"k{n}", KeyValueString = "v", KeyValueInteger = n,
                    KeyValueFloat = 1.5, KeyValueBoolean = 1, KeyValueDate = new DateTime(2026, 5, 6, 7, 8, 9),
                    EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(), KeyValueLong = 4, Version = 1
                };
            }

            return Object(type, depth);
        }

        private object Object(Type type, int depth)
        {
            var constructor = type.GetConstructors().OrderByDescending(o => o.GetParameters().Length).First();

            var instance = type == typeof(GraphEntity)
                ? new GraphEntity()
                : constructor.Invoke([
                    .. constructor.GetParameters().Select(s => Value(s.ParameterType, depth + 1))
                ]);

            foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                if (property.SetMethod is not { IsPublic: true } || property.GetIndexParameters().Length > 0
                                                                 || skipped.Contains(property.Name))
                {
                    continue;
                }

                if (type == typeof(EntityAnalysisModelInstanceEntryPayload) && property.Name == "Payload")
                {
                    continue;
                }

                if (type == typeof(GraphEntity) && property.Name is "Tags" or "Patterns")
                {
                    continue;
                }

                property.SetValue(instance, Value(property.PropertyType, depth + 1));
            }

            switch (instance)
            {
                case GraphEntity entity:
                    entity.AddTag("zeta", new GraphTagProximity(7) { Within1 = 1, Known = true });
                    entity.AddTag("alpha", new GraphTagProximity(9) { Within2 = 2 });
                    entity.AddPattern("ring");
                    entity.NearestTag = "set after the tags";
                    entity.NearestTagDistance = 1234;

                    break;
                case InvocationLog log:
                    log.AddEntry(Populate<InvocationLogEntry>());
                    log.AddEntry(Populate<InvocationLogEntry>());

                    break;
            }

            return instance;
        }
    }
}