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

using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.AskJoobyBenchmarkInstance
{
    [MessagePackObject]
    public class AskJoobyBenchmarkInstanceRoleVerdictDto
    {
        [Description("True when every blocking probe passed.")]
        [Key(0)]
        public bool MainChat { get; set; }

        [Description(
            "True when the validator and topic boundary probes passed and the temperature probe did not fail.")]
        [Key(1)]
        public bool Validator { get; set; }

        [Description("True when the utility format probe passed.")]
        [Key(2)]
        public bool Utility { get; set; }

        [Description("True when the JSON mode probe passed.")]
        [Key(3)]
        public bool JsonSteps { get; set; }
    }
}