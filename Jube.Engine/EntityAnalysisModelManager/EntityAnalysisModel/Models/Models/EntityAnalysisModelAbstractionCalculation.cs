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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

using Svirfd;

namespace Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models
{
    using System;
    using System.Collections.Generic;
    using System.Reflection;
    using Dictionary;
    using log4net;

    public class EntityAnalysisModelAbstractionCalculation
    {
        public delegate double Match(DictionaryNoBoxing<string> data, PooledDictionary<string, double> ttlCounter,
            PooledDictionary<string, double> abstraction,
            Dictionary<string, List<string>> list, PooledDictionary<string, double> calculation,
            PooledDictionary<string, double> sanctions, PooledDictionary<string, double> kvp,
            PooledDictionary<string, IpResponse> svirfd, ILog log);

        public int Id { get; init; }
        public string Name { get; set; }
        public Guid Guid { get; set; }
        public bool ResponsePayload { get; set; }
        public bool ReportTable { get; set; }
        public string FunctionScript { get; set; }
        public Match FunctionCalculationCompileDelegate { get; set; }
        public Assembly FunctionCalculationCompile { get; set; }
    }
}