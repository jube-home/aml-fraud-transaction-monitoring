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

using System.Threading;
using System.Threading.Tasks;
using Jube.Migrations.Upgrade.Exceptions;
using Jube.Migrations.Upgrade.Interfaces;
using Jube.Migrations.Upgrade.Models;
using log4net;

namespace Jube.Migrations.Upgrade
{
    public sealed class UpgradePreflight(IUpgradePreflightProbe probe)
    {
        public async Task<UpgradePreflightReport> RunAsync(CancellationToken token)
        {
            return UpgradePreflightEvaluator.Evaluate(await probe.ProbeAsync(token).ConfigureAwait(false));
        }

        public async Task<UpgradePreflightReport> EnsureAsync(ILog log, CancellationToken token)
        {
            var report = await RunAsync(token).ConfigureAwait(false);

            foreach (var notice in report.Notices)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"Upgrade preflight: {notice}");
                }
            }

            if (!report.Refused)
            {
                return report;
            }

            foreach (var refusal in report.Refusals)
            {
                log.Error($"Upgrade preflight refused: {refusal}");
            }

            throw new UpgradePreflightRefusedException(report.Refusals);
        }
    }
}
