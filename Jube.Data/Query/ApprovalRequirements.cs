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

namespace Jube.Data.Query
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Newtonsoft.Json;
    using Repository.Models;

    public sealed class ApprovalRequirements
    {
        public const int Default = 1;
        public const int Minimum = 0;
        public const int Maximum = 10;
        public const string Setting = "ApprovalsRequired";

        private readonly Dictionary<EntityApprovalKind, int> byKind;

        private ApprovalRequirements(Dictionary<EntityApprovalKind, int> byKind)
        {
            this.byKind = byKind;
        }

        public static ApprovalRequirements Defaults { get; } = new([]);

        public static string SettingOf(EntityApprovalKind kind)
        {
            return string.Concat(Setting, kind.ToString());
        }

        public static ApprovalRequirements FromSettings(Func<string, string> setting)
        {
            ArgumentNullException.ThrowIfNull(setting);

            var everyKind = Resolve(setting(Setting)) ?? Default;
            var resolved = new Dictionary<EntityApprovalKind, int>();

            foreach (var kind in Enum.GetValues<EntityApprovalKind>())
            {
                resolved[kind] = Resolve(setting(SettingOf(kind))) ?? everyKind;
            }

            return new ApprovalRequirements(resolved);
        }

        public ApprovalRequirements WithModel(string modelRequirements)
        {
            var merged = new Dictionary<EntityApprovalKind, int>(byKind);

            foreach (var (kind, required) in Parse(modelRequirements))
            {
                merged[kind] = required;
            }

            return new ApprovalRequirements(merged);
        }

        public int For(EntityApprovalKind kind)
        {
            return byKind.GetValueOrDefault(kind, Default);
        }

        public bool AnyWithoutApproval()
        {
            return byKind.Values.Any(required => required == Minimum);
        }

        public static Dictionary<EntityApprovalKind, int> Parse(string modelRequirements)
        {
            var parsed = new Dictionary<EntityApprovalKind, int>();

            if (string.IsNullOrWhiteSpace(modelRequirements))
            {
                return parsed;
            }

            Dictionary<string, int?> raw;

            try
            {
                raw = JsonConvert.DeserializeObject<Dictionary<string, int?>>(modelRequirements);
            }
            catch (JsonException)
            {
                return parsed;
            }

            if (raw == null)
            {
                return parsed;
            }

            foreach (var (key, value) in raw)
            {
                if (!int.TryParse(key, NumberStyles.None, CultureInfo.InvariantCulture, out var kindId)
                    || !Enum.IsDefined(typeof(EntityApprovalKind), kindId)
                    || value is not (>= Minimum and <= Maximum))
                {
                    continue;
                }

                parsed[(EntityApprovalKind)kindId] = value.Value;
            }

            return parsed;
        }

        public static string Format(IReadOnlyDictionary<EntityApprovalKind, int> requirements)
        {
            if (requirements == null || requirements.Count == 0)
            {
                return null;
            }

            return JsonConvert.SerializeObject(requirements
                .OrderBy(o => (int)o.Key)
                .ToDictionary(k => ((int)k.Key).ToString(CultureInfo.InvariantCulture), v => v.Value));
        }

        private static int? Resolve(string value)
        {
            if (string.Equals(value, Minimum.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal))
            {
                return Minimum;
            }

            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
                   && parsed > Minimum
                ? parsed
                : null;
        }
    }
}
