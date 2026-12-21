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
using System.IO;
using System.Linq;
using System.Buffers;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using Jube.App.Code.Models;
using Microsoft.Extensions.FileProviders;

namespace Jube.App.Code
{
    public sealed class ClientRouteTable
    {
        public const string FileName = "client-routes.json";

        private static readonly ConditionalWeakTable<IFileProvider, ClientRouteTable> cache = new();

        private static readonly ClientRouteTable empty = new([]);

        private static readonly Regex parameterSyntax = new(
            @"^:(?<name>[A-Za-z_][A-Za-z0-9_]*)(?:\((?<pattern>.+)\))?$",
            RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

        private static readonly SearchValues<char> reservedLiteralCharacters = SearchValues.Create(":()*?+{}\\");

        private readonly IReadOnlyList<ClientRouteSegment[]> routes;

        private ClientRouteTable(IReadOnlyList<ClientRouteSegment[]> routes)
        {
            this.routes = routes;
        }

        public static ClientRouteTable Read(IFileProvider webRootFileProvider)
        {
            if (cache.TryGetValue(webRootFileProvider, out var cached))
            {
                return cached;
            }

            var file = webRootFileProvider.GetFileInfo(FileName);

            if (!file.Exists)
            {
                return empty;
            }

            using var stream = file.CreateReadStream();

            var paths = JsonSerializer.Deserialize<string[]>(stream)
                        ?? throw new InvalidDataException($"{FileName} holds no route paths.");

            var table = Parse(paths);

            cache.AddOrUpdate(webRootFileProvider, table);

            return table;
        }

        public static ClientRouteTable Parse(IEnumerable<string> paths)
        {
            return new ClientRouteTable([.. paths.Select(ParsePath)]);
        }

        public bool Matches(string path)
        {
            if (string.IsNullOrEmpty(path) || path[0] != '/')
            {
                return false;
            }

            var segments = Segments(path.Length > 1 && path[^1] == '/' ? path[..^1] : path);

            return routes.Any(route => route.Length == segments.Length
                                       && route.Zip(segments).All(pair => pair.First.Matches(pair.Second)));
        }

        private static string[] Segments(string path)
        {
            return path == "/" ? [] : path[1..].Split('/');
        }

        private static ClientRouteSegment[] ParsePath(string path)
        {
            if (string.IsNullOrEmpty(path) || path[0] != '/')
            {
                throw new InvalidDataException($"The client route {path} does not start with a slash.");
            }

            return [.. Segments(path).Select(segment => ParseSegment(path, segment))];
        }

        private static ClientRouteSegment ParseSegment(string path, string segment)
        {
            if (segment.Length == 0)
            {
                throw new InvalidDataException($"The client route {path} has an empty segment.");
            }

            if (segment[0] == ':')
            {
                var parameter = parameterSyntax.Match(segment);

                if (!parameter.Success)
                {
                    throw new InvalidDataException(
                        $"The client route {path} has a parameter {segment} that is not a single segment.");
                }

                var pattern = parameter.Groups["pattern"];

                return ClientRouteSegment.Parameter(pattern.Success ? pattern.Value : null);
            }

            if (segment.AsSpan().ContainsAny(reservedLiteralCharacters))
            {
                throw new InvalidDataException(
                    $"The client route {path} has a segment {segment} that is neither a literal nor a parameter.");
            }

            return ClientRouteSegment.Literal(segment);
        }
    }
}