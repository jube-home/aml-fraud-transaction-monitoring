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

using System.Collections.Generic;
using Jube.Analytics.Anomaly;
using Jube.Analytics.Anomaly.Interfaces;
using Jube.Analytics.Anomaly.Models;
using log4net;

namespace Jube.Engine.Exhaustive.Anomaly
{
    internal sealed class EngineAnomalyDetectorSupplier(ILog log) : IAnomalyDetectorSupplier
    {
        public double BudgetSeconds => AnomalyCandidates.DefaultBudgetSeconds;

        public IAnomalyDetector Create(AnomalyAlgorithm algorithm, AnomalyParameters parameters)
        {
            return AnomalyCandidates.Create(algorithm, parameters, log);
        }

        public IReadOnlyList<AutoCandidate> Candidates(int dimensions, int rows, AnomalyParameters parameters)
        {
            return AnomalyCandidates.For(dimensions, rows, parameters, log);
        }

        public bool ScoresAsSupportVector(IAnomalyDetector detector)
        {
            return detector is OneClassSvmDetector;
        }
    }
}
