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
using Jube.Dto.Query.EntityAnalysisModelInvocationContext;
using Jube.Dto.Validation;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.RuleExecution
{
    [Description("The outcome of running an inline script against an invocation context outside the engine: the " +
                 "public properties it would add to the payload, or why it did not run.")]
    [MessagePackObject]
    public class InlineScriptExecutionResultDto
    {
        [Description("True when the script compiled and exposes a class implementing IInlineScript.")]
        [Key(0)]
        public bool Compiled { get; set; }

        [Description("Why the script did not run: disabled by configuration, not found, or compile errors.")]
        [Key(1)]
        public List<ValidationErrorDto> Errors { get; set; } = [];

        [Description("True when the script's ExecuteAsync returned true, so the engine would use its properties.")]
        [Key(2)]
        public bool Succeeded { get; set; }

        [Description("The public properties the engine would add to the payload, by completion name (Payload.X), " +
                     "ready to set in a context with the Overlay operation.")]
        [Key(3)]
        public List<EntityAnalysisModelInvocationContextValueDto> Properties { get; set; } = [];

        [Description("The error the script raised while running, when it did; otherwise null.")]
        [Key(4)]
        public string? RuntimeError { get; set; }

        [Description("True when the script did not finish within the time limit and was abandoned.")]
        [Key(5)]
        public bool TimedOut { get; set; }

        [Description("How long the script took to run, in microseconds.")]
        [Key(6)]
        public long DurationMicroseconds { get; set; }

        [Description("How the engine itself behaves for this outcome.")]
        [Key(7)]
        public string? EngineBehaviour { get; set; }

        [Description("For a Response Inline Script, the body the script set with SetResponse, as the engine would " +
                     "send it in place of the platform response, or null when the script set none.")]
        [Key(8)]
        public string? ResponseBody { get; set; }

        [Description("For a Response Inline Script, the content type the engine would send with the body: the one " +
                     "the script set, or the default of the model's payload format when it set none.")]
        [Key(9)]
        public string? ResponseContentType { get; set; }
    }
}