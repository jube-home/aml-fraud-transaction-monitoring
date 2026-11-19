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

using Jube.AskJooby.Settings.Models;

namespace Jube.AskJooby.Settings
{
    public static class AskJoobySettingResolver
    {
        public static AskJoobySettingsSnapshot Resolve(IEnumerable<AskJoobySettingOverride> overrides,
            Func<string, string?> explicitEnvironment)
        {
            var tenantRows = new Dictionary<string, AskJoobySettingOverride>(StringComparer.Ordinal);
            var globalRows = new Dictionary<string, AskJoobySettingOverride>(StringComparer.Ordinal);

            foreach (var row in overrides)
            {
                (row.TenantRegistryId is null ? globalRows : tenantRows)[row.Key] = row;
            }

            var resolved = new Dictionary<string, ResolvedAskJoobySetting>(StringComparer.Ordinal);

            foreach (var definition in AskJoobySettingCatalogue.All)
            {
                tenantRows.TryGetValue(definition.Key, out var tenantRow);
                globalRows.TryGetValue(definition.Key, out var globalRow);

                var one = ResolveOne(definition, tenantRow, globalRow, explicitEnvironment);

                resolved[definition.Key] = definition.Secret ? one with { Value = null } : one;
            }

            return new AskJoobySettingsSnapshot(resolved);
        }

        private static ResolvedAskJoobySetting ResolveOne(AskJoobySettingDefinition definition,
            AskJoobySettingOverride? tenantRow, AskJoobySettingOverride? globalRow,
            Func<string, string?> explicitEnvironment)
        {
            var environment = Environment(definition, explicitEnvironment);
            var note = AskJoobySettingNote.None;

            var globalAllowed = definition.Editable ? globalRow : null;
            var tenantAllowed = definition.Editable && definition.TenantMayOverride ? tenantRow : null;

            var globalValue = Accept(definition, globalAllowed);
            var tenantValue = Accept(definition, tenantAllowed);

            if ((globalAllowed is not null && globalValue is null) || (tenantAllowed is not null && tenantValue is null))
            {
                note = AskJoobySettingNote.InvalidIgnored;
            }

            var beneathTenant = globalValue ?? environment ?? definition.Default;

            if (tenantValue is not null && definition.IsLimit && definition.IsNumeric
                && AskJoobySettingValues.TryNumber(tenantValue, out var tenantNumber)
                && AskJoobySettingValues.TryNumber(beneathTenant, out var ceiling) && tenantNumber > ceiling)
            {
                tenantValue = null;
                note = AskJoobySettingNote.AboveCeilingIgnored;
            }

            if (tenantValue is not null)
            {
                return new ResolvedAskJoobySetting(definition.Key, tenantValue, AskJoobySettingSource.Tenant,
                    tenantAllowed!.Version, tenantValue, globalValue, environment, note);
            }

            if (globalValue is not null)
            {
                return new ResolvedAskJoobySetting(definition.Key, globalValue, AskJoobySettingSource.Global,
                    globalAllowed!.Version, tenantRow?.Value, globalValue, environment, note);
            }

            return environment is not null
                ? new ResolvedAskJoobySetting(definition.Key, environment, AskJoobySettingSource.Environment, 0,
                    tenantRow?.Value, globalRow?.Value, environment, note)
                : new ResolvedAskJoobySetting(definition.Key, definition.Default, AskJoobySettingSource.Default, 0,
                    tenantRow?.Value, globalRow?.Value, null, note);
        }

        private static string? Accept(AskJoobySettingDefinition definition, AskJoobySettingOverride? row)
        {
            return row is not null
                   && AskJoobySettingValues.Validate(definition, row.Value, out var normalised)
                   == AskJoobySettingProblem.None
                ? normalised
                : null;
        }

        private static string? Environment(AskJoobySettingDefinition definition,
            Func<string, string?> explicitEnvironment)
        {
            var raw = explicitEnvironment(definition.Key);

            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            if (definition.Type == AskJoobySettingType.String)
            {
                return raw;
            }

            return AskJoobySettingValues.Validate(definition, raw, out var normalised) == AskJoobySettingProblem.None
                ? normalised
                : null;
        }
    }
}
