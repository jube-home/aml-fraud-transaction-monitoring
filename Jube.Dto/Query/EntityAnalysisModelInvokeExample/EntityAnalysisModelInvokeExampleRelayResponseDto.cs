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

using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.EntityAnalysisModelInvokeExample
{
    [MessagePackObject]
    public class EntityAnalysisModelInvokeExampleRelayResponseDto
    {
        [Description("The URL the request was relayed to.")]
        [Key(0)]
        public string Url { get; set; } = string.Empty;

        [Description("HTTP status code of the response, or 0 when there was no response.")]
        [Key(1)]
        public int StatusCode { get; set; }

        [Description("HTTP reason phrase of the response.")]
        [Key(2)]
        public string ReasonPhrase { get; set; } = string.Empty;

        [Description(
            "Why there was no response: 0 a response was received, 1 timed out, 2 the address could not be reached.")]
        [Key(3)]
        public int FailureId { get; set; }

        [Description("Time taken in milliseconds.")]
        [Key(4)]
        public long ElapsedMilliseconds { get; set; }

        [Description("Size of the response body in bytes.")]
        [Key(5)]
        public long SizeBytes { get; set; }

        [Description("Whether the response body was cut short.")]
        [Key(6)]
        public bool Truncated { get; set; }

        [Description("Response headers.")]
        [Key(7)]
        public List<EntityAnalysisModelInvokeExampleRelayHeaderDto> Headers { get; set; } = [];

        [Description("Response body as text.")]
        [Key(8)]
        public string Body { get; set; } = string.Empty;
    }
}