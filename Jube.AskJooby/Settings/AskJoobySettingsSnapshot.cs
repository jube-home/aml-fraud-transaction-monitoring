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

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Jube.AskJooby.Settings.Models;

namespace Jube.AskJooby.Settings
{
    public sealed class AskJoobySettingsSnapshot
    {
        private readonly IReadOnlyDictionary<string, ResolvedAskJoobySetting> values;

        public AskJoobySettingsSnapshot(IReadOnlyDictionary<string, ResolvedAskJoobySetting> values)
        {
            this.values = values;
            Stamp = ComputeStamp(values);
        }

        public string Stamp { get; }

        public IReadOnlyCollection<ResolvedAskJoobySetting> All => [.. values.Values];

        public static AskJoobySettingsSnapshot FromEnvironment(Func<string, string?>? explicitEnvironment)
        {
            return AskJoobySettingResolver.Resolve([], explicitEnvironment ?? (_ => null));
        }

        public AskJoobySettingsSnapshot ForAutomatedTurn()
        {
            var tightened = new Dictionary<string, ResolvedAskJoobySetting>(values);

            Tighten(tightened, "AskJoobyMaxModelCallsPerTurn", "AskJoobyAutomatedMaxModelCallsPerTurn");
            Tighten(tightened, "AskJoobyTurnTokenBudget", "AskJoobyAutomatedTurnTokenBudget");

            return new AskJoobySettingsSnapshot(tightened);
        }

        private void Tighten(Dictionary<string, ResolvedAskJoobySetting> tightened, string key, string automatedKey)
        {
            var automated = Whole(automatedKey);

            if (automated < Whole(key))
            {
                tightened[key] = Get(key) with { Value = automated.ToString(CultureInfo.InvariantCulture) };
            }
        }

        public ResolvedAskJoobySetting Get(string key)
        {
            return values.TryGetValue(key, out var found)
                ? found
                : throw new ArgumentException($"{key} is not an Ask Jooby setting.", nameof(key));
        }

        public string? Text(string key)
        {
            return Get(key).Value;
        }

        public long Whole(string key)
        {
            return long.Parse(Get(key).Value!, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        }

        public int Int32(string key)
        {
            return (int)Math.Clamp(Whole(key), int.MinValue, int.MaxValue);
        }

        public double Real(string key)
        {
            return double.Parse(Get(key).Value!, NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        public double? OptionalReal(string key)
        {
            var text = Get(key).Value;

            return string.IsNullOrEmpty(text)
                ? null
                : double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        public bool Flag(string key)
        {
            return string.Equals(Get(key).Value, "True", StringComparison.OrdinalIgnoreCase);
        }

        private static string ComputeStamp(IReadOnlyDictionary<string, ResolvedAskJoobySetting> values)
        {
            var builder = new StringBuilder();
            var highest = 0;

            foreach (var definition in AskJoobySettingCatalogue.All.Where(d => !d.Secret))
            {
                var resolved = values[definition.Key];

                builder.Append(definition.Key).Append('=').Append(resolved.Value).Append('\n');
                highest = Math.Max(highest, resolved.Version);
            }

            builder.Append('v').Append(highest.ToString(CultureInfo.InvariantCulture));

            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()));

            return Convert.ToHexString(hash, 0, 8).ToLowerInvariant();
        }
    }
}