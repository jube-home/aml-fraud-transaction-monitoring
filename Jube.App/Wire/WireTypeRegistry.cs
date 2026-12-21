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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using Jube.App.Wire.Models;
using Jube.Dto.Query.WireSchema;
using MessagePack;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;

namespace Jube.App.Wire
{
    public sealed class WireTypeRegistry(WireOptions options = null)
    {
        private const string NotEncodable = "";

        private static readonly Dictionary<Type, string> primitives = new()
        {
            { typeof(bool), "bool" },
            { typeof(sbyte), "int" },
            { typeof(byte), "int" },
            { typeof(short), "int" },
            { typeof(ushort), "int" },
            { typeof(int), "int" },
            { typeof(uint), "int" },
            { typeof(long), "int" },
            { typeof(ulong), "int" },
            { typeof(float), "double" },
            { typeof(double), "double" },
            { typeof(decimal), "double" },
            { typeof(string), "string" },
            { typeof(char), "char" },
            { typeof(Guid), "guid" },
            { typeof(DateTime), "date" },
            { typeof(DateTimeOffset), "date" },
            { typeof(object), "any" },
            { typeof(byte[]), "bytes" }
        };

        private static readonly Type[] wireTypes =
        [
            .. typeof(WireSchemaDto).Assembly.GetTypes()
                .Where(t => !t.IsGenericTypeDefinition && t.GetCustomAttribute<MessagePackObjectAttribute>() != null)
        ];

        private static readonly HashSet<string> dtoTypeNames = wireTypes
            .Select(t => t.FullName ?? t.Name)
            .ToHashSet(StringComparer.Ordinal);

        private readonly Lock gate = new();
        private readonly ConcurrentDictionary<Type, string> shapes = new();
        private readonly ConcurrentDictionary<string, WireSchemaTypeDto> types = new();
        private readonly ConcurrentDictionary<string, bool> rowCarriers = new();
        private readonly ConcurrentDictionary<string, Dictionary<string, object>> defaults = new();

        private HashSet<string> generatedNames = [];
        private ICollection<EndpointDataSource> dataSources = [];
        private WireSchemaDto schema;
        private int schemaTypeCount = -1;

        public WireMode Mode { get; } = options?.Mode ?? WireMode.MessagePack;
        public WireCompression Compression { get; } = options?.Compression ?? WireCompression.None;
        public bool GeneratedDecoders { get; } = options?.GeneratedDecoders ?? true;

        public IReadOnlySet<string> GeneratedTypeNames
        {
            get
            {
                GetSchema();

                return generatedNames;
            }
        }

        public string Hash => GetSchema().Hash;

        public static bool IsDtoType(string name)
        {
            return dtoTypeNames.Contains(name);
        }

        public static string TypesHashOf(IEnumerable<KeyValuePair<string, WireSchemaTypeDto>> generatedTypes)
        {
            var ordered = new SortedDictionary<string, WireSchemaTypeDto>(
                generatedTypes.ToDictionary(type => type.Key, type => type.Value), StringComparer.Ordinal);

            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(ordered))))
                [..16];
        }

        public bool CarriesRows(string shape)
        {
            return rowCarriers.GetOrAdd(shape, key => CarriesRows(key, []));
        }

        public void Attach(ICollection<EndpointDataSource> sources)
        {
            lock (gate)
            {
                dataSources = sources;
                schema = null;
                schemaTypeCount = -1;
            }
        }

        public string ShapeOf(Type type)
        {
            if (shapes.TryGetValue(type, out var known))
            {
                return known == NotEncodable ? null : known;
            }

            lock (gate)
            {
                var shape = Resolve(type, []);
                shapes[type] = shape ?? NotEncodable;

                return shape;
            }
        }

        public WireSchemaDto GetSchema()
        {
            lock (gate)
            {
                if (schema != null && schemaTypeCount == types.Count)
                {
                    return schema;
                }

                var routes = new List<WireSchemaRouteDto>();

                List<string> roots =
                [
                    .. wireTypes.Select(Register),
                    .. WireEndpointCatalogue.PayloadTypes.Select(Register)
                ];

                foreach (var endpoint in dataSources.SelectMany(source => source.Endpoints).OfType<RouteEndpoint>())
                {
                    foreach (var produces in endpoint.Metadata.GetOrderedMetadata<IProducesResponseTypeMetadata>())
                    {
                        if (produces.Type != null && produces.Type != typeof(void))
                        {
                            Register(produces.Type);
                        }
                    }

                    var accepts = endpoint.Metadata.GetMetadata<IAcceptsMetadata>();
                    var methods = endpoint.Metadata.GetMetadata<IHttpMethodMetadata>();

                    if (accepts?.RequestType == null || methods == null
                                                     || !accepts.ContentTypes.Any(c =>
                                                         c.Contains("json", StringComparison.OrdinalIgnoreCase)))
                    {
                        continue;
                    }

                    var shape = Register(accepts.RequestType);

                    if (shape == null || endpoint.RoutePattern.RawText == null)
                    {
                        continue;
                    }

                    routes.AddRange(methods.HttpMethods.Select(method => new WireSchemaRouteDto
                    {
                        Method = method.ToUpperInvariant(),
                        Template = endpoint.RoutePattern.RawText.Trim('/'),
                        Shape = shape
                    }));
                }

                var ordered = new SortedDictionary<string, WireSchemaTypeDto>(types, StringComparer.Ordinal);
                var orderedRoutes = routes
                    .DistinctBy(route => (route.Method, route.Template))
                    .OrderBy(route => route.Template, StringComparer.Ordinal)
                    .ThenBy(route => route.Method, StringComparer.Ordinal)
                    .ToList();

                var built = new WireSchemaDto
                {
                    ModeId = (int)Mode,
                    GeneratedDecoders = GeneratedDecoders,
                    Encryption = options?.Encryption ?? false,
                    EncryptionPublicKey = options?.EncryptionPublicKey ?? string.Empty,
                    Types = new Dictionary<string, WireSchemaTypeDto>(ordered),
                    Routes = orderedRoutes
                };

                generatedNames = ClosureOf(roots);
                built.Defaults = DefaultsOf(ClosureOf(orderedRoutes.Select(route => route.Shape)));
                built.TypesHash = TypesHashOf(built.Types.Where(type => generatedNames.Contains(type.Key)));
                built.Hash = Convert.ToHexString(SHA256.HashData(
                    Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
                    {
                        built.ModeId, built.GeneratedDecoders, built.Encryption, built.EncryptionPublicKey, built.Types,
                        built.Routes, built.Defaults
                    }))))[..16];

                schema = built;
                schemaTypeCount = types.Count;

                return built;
            }
        }

        private bool CarriesRows(string shape, HashSet<string> visited)
        {
            if (shape.Contains("{}#", StringComparison.Ordinal))
            {
                return true;
            }

            var name = BaseNameOf(shape);

            if (!visited.Add(name) || !types.TryGetValue(name, out var type))
            {
                return false;
            }

            return type.Fields.Any(field => CarriesRows(field.Type, visited));
        }

        private static string BaseNameOf(string shape)
        {
            while (true)
            {
                if (shape.EndsWith("{}#", StringComparison.Ordinal))
                {
                    shape = shape[..^3];
                }
                else if (shape.EndsWith("[]", StringComparison.Ordinal) ||
                         shape.EndsWith("{}", StringComparison.Ordinal))
                {
                    shape = shape[..^2];
                }
                else if (shape.EndsWith('?'))
                {
                    shape = shape[..^1];
                }
                else
                {
                    return shape;
                }
            }
        }

        private HashSet<string> ClosureOf(IEnumerable<string> roots)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);

            foreach (var root in roots)
            {
                Visit(root);
            }

            return names;

            void Visit(string shape)
            {
                if (shape == null)
                {
                    return;
                }

                var name = BaseNameOf(shape);

                if (!types.TryGetValue(name, out var type) || !names.Add(name))
                {
                    return;
                }

                foreach (var field in type.Fields)
                {
                    Visit(field.Type);
                }
            }
        }

        private Dictionary<string, Dictionary<string, object>> DefaultsOf(HashSet<string> names)
        {
            return defaults
                .Where(entry => names.Contains(entry.Key))
                .OrderBy(entry => entry.Key, StringComparer.Ordinal)
                .ToDictionary(
                    entry => entry.Key,
                    entry => entry.Value
                        .OrderBy(member => member.Key, StringComparer.Ordinal)
                        .ToDictionary(member => member.Key, member => member.Value));
        }

        private string Register(Type type)
        {
            if (shapes.TryGetValue(type, out var known))
            {
                return known == NotEncodable ? null : known;
            }

            var shape = Resolve(type, []);
            shapes[type] = shape ?? NotEncodable;

            return shape;
        }

        private string Resolve(Type type, HashSet<Type> visiting)
        {
            var underlying = Nullable.GetUnderlyingType(type);

            if (underlying != null)
            {
                return Suffix(Resolve(underlying, visiting), "?");
            }

            if (primitives.TryGetValue(type, out var primitive))
            {
                return primitive;
            }

            if (type.IsEnum)
            {
                return "int";
            }

            if (type.IsArray)
            {
                return type.GetArrayRank() == 1 && type.GetElementType() != typeof(byte)
                    ? Suffix(Resolve(type.GetElementType(), visiting), "[]")
                    : null;
            }

            if (type.GetCustomAttribute<MessagePackObjectAttribute>() != null)
            {
                return Describe(type, visiting);
            }

            if (ColumnarRows.TryGetValueType(type, out var rowValueType))
            {
                return Suffix(Resolve(rowValueType, visiting), "{}#");
            }

            if (DictionaryValueType(type) is { } valueType)
            {
                return Suffix(Resolve(valueType, visiting), "{}");
            }

            if (type != typeof(string) && EnumerableElementType(type) is { } elementType)
            {
                return Suffix(Resolve(elementType, visiting), "[]");
            }

            return null;
        }

        private string Describe(Type type, HashSet<Type> visiting)
        {
            var name = type.FullName ?? type.Name;

            if (types.ContainsKey(name) || !visiting.Add(type))
            {
                return name;
            }

            var fields = new List<WireSchemaFieldDto>();

            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var key = property.GetCustomAttribute<KeyAttribute>();

                if (key?.IntKey == null)
                {
                    continue;
                }

                var shape = Resolve(property.PropertyType, visiting);

                if (shape == null)
                {
                    visiting.Remove(type);

                    return null;
                }

                fields.Add(new WireSchemaFieldDto
                {
                    Index = key.IntKey.Value,
                    Name = property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name
                           ?? JsonNamingPolicy.CamelCase.ConvertName(property.Name),
                    Type = shape
                });
            }

            types[name] = new WireSchemaTypeDto { Fields = [.. fields.OrderBy(field => field.Index)] };

            var carried = WireDefaults.Of(type, fields);

            if (carried.Count > 0)
            {
                defaults[name] = carried;
            }

            return name;
        }

        private static string Suffix(string inner, string suffix)
        {
            return inner == null ? null : inner + suffix;
        }

        private static Type DictionaryValueType(Type type)
        {
            var dictionary = new[] { type }.Concat(type.GetInterfaces())
                .FirstOrDefault(i => i.IsGenericType
                                     && (i.GetGenericTypeDefinition() == typeof(IDictionary<,>)
                                         || i.GetGenericTypeDefinition() == typeof(IReadOnlyDictionary<,>)));

            return dictionary != null && WireDictionaryKeys.IsSupported(dictionary.GetGenericArguments()[0])
                ? dictionary.GetGenericArguments()[1]
                : null;
        }

        private static Type EnumerableElementType(Type type)
        {
            var enumerable = new[] { type }.Concat(type.GetInterfaces())
                .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>));

            return enumerable?.GetGenericArguments()[0];
        }
    }
}