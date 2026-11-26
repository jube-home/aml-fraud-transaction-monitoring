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

namespace Jube.Data.Helpers
{
    using System;
    using System.Globalization;
    using Poco;
    using Jube.Data.Helpers.Models;

    public static class CaseEventValueGuard
    {
        public static string Violation(CaseEvent model)
        {
            var (before, after) = KindsFor(model.CaseEventTypeId.GetValueOrDefault());

            return Check(before, model.Before, "Before", model.CaseEventTypeId)
                   ?? Check(after, model.After, "After", model.CaseEventTypeId);
        }

        public static void EnsureCanonical(CaseEvent model)
        {
            var violation = Violation(model);

            if (violation != null)
            {
                throw new InvalidOperationException(violation);
            }
        }

        private static (CaseEventValueKind Before, CaseEventValueKind After) KindsFor(int typeId)
        {
            return typeId switch
            {
                5 => (CaseEventValueKind.None, CaseEventValueKind.Date),
                7 => (CaseEventValueKind.EnumerationId, CaseEventValueKind.EnumerationId),
                9 => (CaseEventValueKind.Guid, CaseEventValueKind.Guid),
                10 => (CaseEventValueKind.Date, CaseEventValueKind.Date),
                11 => (CaseEventValueKind.Number, CaseEventValueKind.Number),
                12 => (CaseEventValueKind.Date, CaseEventValueKind.Date),
                13 => (CaseEventValueKind.Date, CaseEventValueKind.Date),
                15 => (CaseEventValueKind.EnumerationId, CaseEventValueKind.EnumerationId),
                17 => (CaseEventValueKind.Guid, CaseEventValueKind.Guid),
                19 => (CaseEventValueKind.EnumerationId, CaseEventValueKind.None),
                20 => (CaseEventValueKind.None, CaseEventValueKind.Number),
                29 => (CaseEventValueKind.None, CaseEventValueKind.EnumerationId),
                30 => (CaseEventValueKind.EnumerationId, CaseEventValueKind.None),
                31 => (CaseEventValueKind.EnumerationId, CaseEventValueKind.Free),
                34 => (CaseEventValueKind.EnumerationId, CaseEventValueKind.EnumerationId),
                35 => (CaseEventValueKind.EnumerationId, CaseEventValueKind.None),
                _ => (CaseEventValueKind.Free, CaseEventValueKind.Free)
            };
        }

        private static string Check(CaseEventValueKind kind, string value, string side, int? typeId)
        {
            if (string.IsNullOrEmpty(value) || kind == CaseEventValueKind.Free)
            {
                return null;
            }

            var ok = kind switch
            {
                CaseEventValueKind.None => false,
                CaseEventValueKind.Date => IsIsoUtcDate(value),
                CaseEventValueKind.EnumerationId => IsDigits(value),
                CaseEventValueKind.Guid => Guid.TryParse(value, out _),
                CaseEventValueKind.Number => double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _),
                _ => true
            };

            return ok
                ? null
                : $"Case event type {typeId} must store {side} as {Describe(kind)} and never display text; got '{value}'.";
        }

        private static bool IsDigits(string value)
        {
            foreach (var c in value)
            {
                if (c is < '0' or > '9')
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsIsoUtcDate(string value)
        {
            return value.Length >= 20
                   && value[4] == '-' && value[10] == 'T'
                   && value.EndsWith('Z')
                   && DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out _);
        }

        private static string Describe(CaseEventValueKind kind)
        {
            return kind switch
            {
                CaseEventValueKind.None => "nothing",
                CaseEventValueKind.Date => "an ISO 8601 UTC date such as 2026-11-05T09:00:00.0000000Z",
                CaseEventValueKind.EnumerationId => "the integer enumeration id",
                CaseEventValueKind.Guid => "the Guid",
                CaseEventValueKind.Number => "an invariant-culture number",
                _ => "a value"
            };
        }
    }
}
