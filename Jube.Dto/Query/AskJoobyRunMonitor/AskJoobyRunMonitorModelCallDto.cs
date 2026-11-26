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

namespace Jube.Dto.Query.AskJoobyRunMonitor
{
    [MessagePackObject]
    public class AskJoobyRunMonitorModelCallDto
    {
        [Description("The model call.")]
        [Key(0)]
        public int Id { get; set; }

        [Description("The run that made it.")]
        [Key(1)]
        public int RunId { get; set; }

        [Description("Input tokens.")]
        [Key(2)]
        public int? InputTokens { get; set; }

        [Description("Output tokens.")]
        [Key(3)]
        public int? OutputTokens { get; set; }

        [Description("Cached input tokens.")]
        [Key(4)]
        public int? CachedInputTokens { get; set; }

        [Description("Stop, Length, ToolCalls, ContentFilter or Unknown.")]
        [Key(5)]
        public string FinishReason { get; set; } = string.Empty;

        [Description("How long it took, in milliseconds.")]
        [Key(6)]
        public long? DurationMs { get; set; }

        [Description("How long until the first output, in milliseconds.")]
        [Key(7)]
        public long? FirstChunkMs { get; set; }

        [Description("When it was made, in UTC.")]
        [Key(8)]
        public DateTime? CreatedDate { get; set; }
    }
}
