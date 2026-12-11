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
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace Jube.App.Wire
{
    public static class WireMediaType
    {
        public const string MessagePack = "application/x-msgpack";
        public const string Json = "application/json";
        public const string ColumnarJson = "application/vnd.jube.columnar+json";
        public const string Encrypted = "application/x-jube-encrypted";
        public const string KeyHeader = "X-Wire-Key";
        public const string TimeHeader = "X-Wire-Time";
        public const string InnerHeader = "X-Wire-Inner";
        public const string CompressionHeader = "X-Wire-Compression";
        public const string Lz4 = "lz4";
        public const string ShapeHeader = "X-Wire-Shape";
        public const string SchemaHeader = "X-Wire-Schema";

        public static bool IsMessagePack(string contentType)
        {
            return IsMediaType(contentType, MessagePack);
        }

        public static bool IsEncrypted(string contentType)
        {
            return IsMediaType(contentType, Encrypted);
        }

        public static bool AcceptsColumnarJson(HttpRequest request)
        {
            return Accepts(request, ColumnarJson);
        }

        public static bool AcceptsMessagePack(HttpRequest request)
        {
            return Accepts(request, MessagePack);
        }

        private static bool IsMediaType(string contentType, string mediaType)
        {
            return MediaTypeHeaderValue.TryParse(contentType, out var parsed)
                   && parsed.MediaType.Equals(mediaType, StringComparison.OrdinalIgnoreCase);
        }

        private static bool Accepts(HttpRequest request, string mediaType)
        {
            return MediaTypeHeaderValue.TryParseList(request.Headers.Accept, out var parsed)
                   && parsed.Any(value => value.MediaType.Equals(mediaType, StringComparison.OrdinalIgnoreCase)
                                          && value.Quality is not 0);
        }
    }
}
