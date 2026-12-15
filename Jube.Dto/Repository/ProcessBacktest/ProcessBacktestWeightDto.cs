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

using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.ProcessBacktest
{
    [MessagePackObject]
    public sealed record ProcessBacktestWeightDto(
        [property: Key(0)]
        [property: Description("Identifier of the person step or wait the weight applies to.")]
        string ElementId,
        [property: Key(1)]
        [property: Description("One of the outcome keys of that step.")]
        string? Key,
        [property: Key(2)]
        [property: Description(
            "Share of the cases that take this outcome, relative to the other weights of the step, from 0 to " +
            "1,000,000.")]
        int Weight);
}