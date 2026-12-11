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
using Jube.Migrations.Upgrade.Interfaces;
using Jube.Test.Infrastructure;

namespace Jube.Test.Migrations.Upgrade
{
    public sealed class ScriptedAppliedMigrationVersionReader(
        ManualUtcTimeProvider clock,
        TimeSpan advance,
        params Func<long, bool>[] answers) : IAppliedMigrationVersionReader
    {
        private readonly Queue<Func<long, bool>> remaining = new(answers);

        public int Reads { get; private set; }

        public Task<bool> HoldsAsync(long version, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Reads++;
            clock.Advance(advance);

            var answer = remaining.Count > 1 ? remaining.Dequeue() : remaining.Peek();

            return Task.FromResult(answer(version));
        }
    }
}
