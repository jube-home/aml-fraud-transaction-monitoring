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

namespace Jube.Dictionary.Extensions
{
    public static partial class Extensions
    {
        extension(Flow<string?> flow)
        {
            [Description("True when: the value is null. Decides matched if so; otherwise continues.")]
            public Flow<string?> MatchIsNull()
            {
                return flow.IsDecided
                    ? flow
                    : flow.Apply(FlowKind.Match, FlowPredicates.StringIsNull(flow.Value));
            }

            [Description("True when: the value is null. Decides rejected if so; otherwise continues.")]
            public Flow<string?> RejectIsNull()
            {
                return flow.IsDecided
                    ? flow
                    : flow.Apply(FlowKind.Reject, FlowPredicates.StringIsNull(flow.Value));
            }

            [Description("True when: the value is null. Decides broken if so; otherwise continues.")]
            public Flow<string?> BreakIsNull()
            {
                return flow.IsDecided
                    ? flow
                    : flow.Apply(FlowKind.Break, FlowPredicates.StringIsNull(flow.Value));
            }

            [Description("True when: the value is null. Continues if so; otherwise decides rejected.")]
            public Flow<string?> RequireIsNull()
            {
                return flow.IsDecided
                    ? flow
                    : flow.Apply(FlowKind.Require, FlowPredicates.StringIsNull(flow.Value));
            }

            [Description("True when: the value is null. Continues if so; otherwise decides broken.")]
            public Flow<string?> EnsureIsNull()
            {
                return flow.IsDecided
                    ? flow
                    : flow.Apply(FlowKind.Ensure, FlowPredicates.StringIsNull(flow.Value));
            }
        }

        extension(string? value)
        {
            [Description(
                "Begins a pipeline from the value. True when: the value is null. Decides matched if so; otherwise continues.")]
            public Flow<string?> MatchIsNull()
            {
                return value.Start().MatchIsNull();
            }

            [Description(
                "Begins a pipeline from the value. True when: the value is null. Decides rejected if so; otherwise continues.")]
            public Flow<string?> RejectIsNull()
            {
                return value.Start().RejectIsNull();
            }

            [Description(
                "Begins a pipeline from the value. True when: the value is null. Decides broken if so; otherwise continues.")]
            public Flow<string?> BreakIsNull()
            {
                return value.Start().BreakIsNull();
            }

            [Description(
                "Begins a pipeline from the value. True when: the value is null. Continues if so; otherwise decides rejected.")]
            public Flow<string?> RequireIsNull()
            {
                return value.Start().RequireIsNull();
            }

            [Description(
                "Begins a pipeline from the value. True when: the value is null. Continues if so; otherwise decides broken.")]
            public Flow<string?> EnsureIsNull()
            {
                return value.Start().EnsureIsNull();
            }
        }
    }
}