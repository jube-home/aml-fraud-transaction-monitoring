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

using Jube.Data.Repository.Models;
using Jube.Engine.Exhaustive.Calibration;

namespace Jube.Test.Infrastructure.ModelScaffolding
{
    public sealed record TrainedExhaustiveCalibration(
        ExhaustiveCalibrationMethod Method,
        ExhaustiveCalibrationInput Input,
        double Slope,
        double Intercept,
        double Epsilon,
        double Prior,
        double BaseRate,
        ExhaustiveBaseRateSource BaseRateSource)
    {
        public ExhaustiveCalibration ToCalibration()
        {
            return ExhaustiveCalibration.FromColumns(Method.ToString().ToLowerInvariant(),
                Input.ToString().ToLowerInvariant(), Slope, Intercept, Epsilon, Prior, BaseRate,
                BaseRateSource.ToString());
        }
    }
}
