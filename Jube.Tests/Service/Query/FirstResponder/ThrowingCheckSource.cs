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

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder;
using Jube.Service.Query.FirstResponder.Interfaces;
using Jube.Service.Query.FirstResponder.Models;

namespace Jube.Test.Service.Query.FirstResponder
{
    public sealed class ThrowingCheckSource : IFirstResponderCheckSource
    {
        public string Name => "Throwing";

        public IReadOnlyList<FirstResponderCheck> Checks =>
        [
            FirstResponderSourceChecks.Failed("Throwing", FirstResponderFamily.Runtime, "throwing")
        ];

        public Task<IReadOnlyList<FirstResponderObservation>> ObserveAsync(DbContext dbContext,
            FirstResponderWindow window, CancellationToken token = default)
        {
            throw new InvalidOperationException("The source could not be read.");
        }
    }
}
