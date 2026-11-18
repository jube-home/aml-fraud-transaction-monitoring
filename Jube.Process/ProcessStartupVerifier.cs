/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Exceptions;

namespace Jube.Process
{
    public static class ProcessStartupVerifier
    {
        public static void Verify(IProcessDefinitionGuard? guard)
        {
            if (guard is null)
            {
                throw new ProcessFeatureStartupException(
                    "The process feature is enabled but no process definition guard is registered, so nothing " +
                    "could stop a script, class or expression reaching the engine. Register a guard or " +
                    "switch the feature off.");
            }

            var benign = guard.Inspect(ProcessGuardSelfTest.Benign);

            if (!benign.IsAccepted)
            {
                throw new ProcessFeatureStartupException(
                    "The process definition guard rejected the built-in plain process, so it is not working as " +
                    "intended: " + string.Join("; ", benign.Findings.Select(finding => finding.Code)));
            }

            foreach (var hostile in ProcessGuardSelfTest.Hostile)
            {
                if (guard.Inspect(hostile).IsAccepted)
                {
                    throw new ProcessFeatureStartupException(
                        $"The process definition guard accepted the built-in hostile document '{hostile.Name}', " +
                        "so it must not be trusted. The process feature has not been started.");
                }
            }
        }
    }
}
