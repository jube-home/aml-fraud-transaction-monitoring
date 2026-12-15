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
using Jube.Dto.Repository.Preservation;
using Jube.Preservation.Models;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.Preservation
{
    internal static class PreservationInFlightWarning
    {
        public static List<PreservationImportWarningDto> ForExport(IStringLocalizer strings,
            IReadOnlyList<InFlightInstance> instances)
        {
            return instances.Count == 0
                ? []
                :
                [
                    Warning(strings, "InstancesNotFinished", PreservationResources.WarningInstancesNotFinished,
                        instances)
                ];
        }

        public static List<PreservationImportWarningDto> ForImport(IStringLocalizer strings,
            IReadOnlyList<InFlightInstance> instances)
        {
            var warnings = new List<PreservationImportWarningDto>();
            var queued = instances.Where(w => w.Queued).ToList();
            var interrupted = instances.Where(w => !w.Queued).ToList();

            if (queued.Count > 0)
            {
                warnings.Add(Warning(strings, "InstancesQueued", PreservationResources.WarningInstancesQueued, queued));
            }

            if (interrupted.Count > 0)
            {
                warnings.Add(Warning(strings, "InstancesInterrupted", PreservationResources.WarningInstancesInterrupted,
                    interrupted));
            }

            return warnings;
        }

        private static PreservationImportWarningDto Warning(IStringLocalizer strings, string code, string resource,
            IReadOnlyList<InFlightInstance> instances)
        {
            return new PreservationImportWarningDto
            {
                Code = code,
                Message = string.Format(CultureInfo.CurrentUICulture, strings[resource].Value,
                    string.Join(", ", instances.Select(s => s.Name)))
            };
        }
    }
}