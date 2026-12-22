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

using Jube.Analytics.Preparation;
using System;
using System.Linq;
using System.Threading.Tasks;
using Jube.Engine.Exhaustive.Stages.Models;
using log4net;

namespace Jube.Engine.Exhaustive.Stages
{
    internal class BootstrapStage(ILog log, Random seeded)
    {
        internal const string Method = MinorityBootstrapper.Method;

        internal async Task<bool> ExecuteAsync(InstanceRun run)
        {
            var exhaustiveSearchInstance = run.Instance;

            if (!exhaustiveSearchInstance.Bootstrap || run.ClassCount <= 0)
            {
                return true;
            }

            var data = run.Data;
            var outputs = run.Outputs;
            var variableCount = data.Length > 0 ? data[0].Length : 0;

            if (variableCount == 0)
            {
                return true;
            }

            var targetPerClass = run.BootstrapTargetPerClass;
            var result = MinorityBootstrapper.Sample(data, outputs, targetPerClass, seeded);

            if (result.Skipped)
            {
                switch (result.SkipReason)
                {
                    case "FitFailed":
                        log.Error(
                            $"Exhaustive Training: Exhaustive Search Instance ID {exhaustiveSearchInstance.Id} could not " +
                            $"fit a bootstrap vine copula on the minority class as {result.Failure}; proceeding without bootstrapping.");
                        break;
                    case "NonFinite":
                        log.Error(
                            $"Exhaustive Training: Exhaustive Search Instance ID {exhaustiveSearchInstance.Id} bootstrap " +
                            "vine copula sampled non-finite values (likely a zero-variance minority column); " +
                            "proceeding without bootstrapping.");
                        break;
                    default:
                        if (log.IsInfoEnabled)
                        {
                            log.Info(
                                $"Exhaustive Training: Exhaustive Search Instance ID {exhaustiveSearchInstance.Id} has " +
                                $"{result.MinorityRows} minority class rows against a target of {targetPerClass}; " +
                                "bootstrapping is not required.");
                        }

                        break;
                }

                return true;
            }

            var synthetic = result.Rows;
            var deficit = synthetic.Length;
            var minorityLabel = result.Label;

            run.SyntheticData = synthetic;
            run.SyntheticOutputs = [.. Enumerable.Repeat(minorityLabel, deficit)];
            run.SyntheticWeight = Math.Clamp(exhaustiveSearchInstance.BootstrapWeightFactor ?? 1, 0, 1);
            run.BootstrapRowsAdded = deficit;
            run.BootstrapMethod = Method;

            await run.RepositoryInstance.UpdateBootstrapAsync(exhaustiveSearchInstance.Id, deficit, Method,
                run.Token).ConfigureAwait(false);

            if (log.IsInfoEnabled)
            {
                log.Info(
                    $"Exhaustive Training: Exhaustive Search Instance ID {exhaustiveSearchInstance.Id} has " +
                    $"synthesised {deficit} minority class training rows via {Method}.");
            }

            return true;
        }
    }
}