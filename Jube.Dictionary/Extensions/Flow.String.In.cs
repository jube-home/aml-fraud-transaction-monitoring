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
        [Description(
            "True when: one of the listed strings, case sensitive. Decides matched if so; otherwise continues.")]
        // ReSharper disable once ConvertToExtensionBlock
        public static Flow<string?> MatchIn(this Flow<string?> flow,
            [Description("The value list to compare with the object.")]
            params string[] values)
        {
            return flow.IsDecided
                ? flow
                : flow.Apply(FlowKind.Match, FlowPredicates.StringIn(flow.Value, values));
        }

        [Description(
            "True when: one of the listed strings, case sensitive. Decides rejected if so; otherwise continues.")]
        // ReSharper disable once ConvertToExtensionBlock
        public static Flow<string?> RejectIn(this Flow<string?> flow,
            [Description("The value list to compare with the object.")]
            params string[] values)
        {
            return flow.IsDecided
                ? flow
                : flow.Apply(FlowKind.Reject, FlowPredicates.StringIn(flow.Value, values));
        }

        [Description(
            "True when: one of the listed strings, case sensitive. Decides broken if so; otherwise continues.")]
        // ReSharper disable once ConvertToExtensionBlock
        public static Flow<string?> BreakIn(this Flow<string?> flow,
            [Description("The value list to compare with the object.")]
            params string[] values)
        {
            return flow.IsDecided
                ? flow
                : flow.Apply(FlowKind.Break, FlowPredicates.StringIn(flow.Value, values));
        }

        [Description(
            "True when: one of the listed strings, case sensitive. Continues if so; otherwise decides rejected.")]
        // ReSharper disable once ConvertToExtensionBlock
        public static Flow<string?> RequireIn(this Flow<string?> flow,
            [Description("The value list to compare with the object.")]
            params string[] values)
        {
            return flow.IsDecided
                ? flow
                : flow.Apply(FlowKind.Require, FlowPredicates.StringIn(flow.Value, values));
        }

        [Description(
            "True when: one of the listed strings, case sensitive. Continues if so; otherwise decides broken.")]
        // ReSharper disable once ConvertToExtensionBlock
        public static Flow<string?> EnsureIn(this Flow<string?> flow,
            [Description("The value list to compare with the object.")]
            params string[] values)
        {
            return flow.IsDecided
                ? flow
                : flow.Apply(FlowKind.Ensure, FlowPredicates.StringIn(flow.Value, values));
        }

        [Description(
            "Begins a pipeline from the value. True when: one of the listed strings, case sensitive. Decides matched if so; otherwise continues.")]
        // ReSharper disable once ConvertToExtensionBlock
        public static Flow<string?> MatchIn(this string? value,
            [Description("The value list to compare with the object.")]
            params string[] values)
        {
            return value.Start().MatchIn(values);
        }

        [Description(
            "Begins a pipeline from the value. True when: one of the listed strings, case sensitive. Decides rejected if so; otherwise continues.")]
        // ReSharper disable once ConvertToExtensionBlock
        public static Flow<string?> RejectIn(this string? value,
            [Description("The value list to compare with the object.")]
            params string[] values)
        {
            return value.Start().RejectIn(values);
        }

        [Description(
            "Begins a pipeline from the value. True when: one of the listed strings, case sensitive. Decides broken if so; otherwise continues.")]
        // ReSharper disable once ConvertToExtensionBlock
        public static Flow<string?> BreakIn(this string? value,
            [Description("The value list to compare with the object.")]
            params string[] values)
        {
            return value.Start().BreakIn(values);
        }

        [Description(
            "Begins a pipeline from the value. True when: one of the listed strings, case sensitive. Continues if so; otherwise decides rejected.")]
        // ReSharper disable once ConvertToExtensionBlock
        public static Flow<string?> RequireIn(this string? value,
            [Description("The value list to compare with the object.")]
            params string[] values)
        {
            return value.Start().RequireIn(values);
        }

        [Description(
            "Begins a pipeline from the value. True when: one of the listed strings, case sensitive. Continues if so; otherwise decides broken.")]
        // ReSharper disable once ConvertToExtensionBlock
        public static Flow<string?> EnsureIn(this string? value,
            [Description("The value list to compare with the object.")]
            params string[] values)
        {
            return value.Start().EnsureIn(values);
        }
    }
}