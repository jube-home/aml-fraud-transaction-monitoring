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
    public sealed record ProcessBacktestStoppedDto(
        [property: Key(0)]
        [property: Description("Identifier of the case.")]
        int CaseId,
        [property: Key(1)]
        [property: Description("The case key value of the case.")]
        string CaseKeyValue,
        [property: Key(2)]
        [property: Description("Identifier of the element the walk stopped at, when it is known.")]
        string? ElementId,
        [property: Key(3)]
        [property: Description("A short code for why the walk stopped.")]
        string Code,
        [property: Key(4)]
        [property: Description("Why the walk stopped, in a sentence.")]
        string Message);
}