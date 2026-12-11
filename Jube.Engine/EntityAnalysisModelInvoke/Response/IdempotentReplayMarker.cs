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

namespace Jube.Engine.EntityAnalysisModelInvoke.Response
{
    using System;
    using System.Text;

    public static class IdempotentReplayMarker
    {
        public const string Name = "IdempotentReplayed";

        public static byte[] Mark(byte[] body, string contentType)
        {
            if (body is not { Length: > 0 })
            {
                return body;
            }

            var mediaType = (contentType ?? string.Empty).Split(';')[0].Trim();

            if (mediaType.EndsWith("json", StringComparison.OrdinalIgnoreCase))
            {
                return MarkJson(body);
            }

            return mediaType.EndsWith("xml", StringComparison.OrdinalIgnoreCase) ? MarkXml(body) : body;
        }

        private static byte[] MarkJson(byte[] body)
        {
            var text = Encoding.UTF8.GetString(body);
            var open = text.IndexOf('{');
            var close = text.LastIndexOf('}');

            if (open < 0 || close <= open || text.AsSpan(0, open).Trim().Length > 0
                || text.AsSpan(close + 1).Trim().Length > 0)
            {
                return body;
            }

            var empty = text.AsSpan(open + 1, close - open - 1).Trim().Length == 0;

            return Encoding.UTF8.GetBytes(string.Concat(text.AsSpan(0, close),
                empty ? string.Empty : ",", $"\"{Name}\":true", text.AsSpan(close)));
        }

        private static byte[] MarkXml(byte[] body)
        {
            var text = Encoding.UTF8.GetString(body);
            var close = text.LastIndexOf("</", StringComparison.Ordinal);

            if (close < 0 || text.AsSpan(close).Trim().Length == 0 || text.AsSpan(close).IndexOf('>') < 0)
            {
                return body;
            }

            return Encoding.UTF8.GetBytes(string.Concat(text.AsSpan(0, close), $"<{Name}>true</{Name}>",
                text.AsSpan(close)));
        }
    }
}
