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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Platform.DynamicEnvironment
{
    [Trait("Category", "Unit")]
    [Collection("AuditEnvironmentVariables")]
    public sealed class ApplyConcurrencyAuditTests
    {
        [Fact]
        public async Task ReadersNeverSeeNullOrAMixedPairWhileAWriterAppliesAndWithdrawsOverridesAsync()
        {
            var environment = TestDynamicEnvironment.Create(applyHostDefaults: false);
            var defaults = (Attempts: environment.AppSettings("PasswordAttempts"),
                Interval: environment.AppSettings("PasswordLockoutIntervalValue"));
            var overridden = new Dictionary<string, string>
                { ["PasswordAttempts"] = "5", ["PasswordLockoutIntervalValue"] = "50" };
            IReadOnlyDictionary<string, string> empty = new Dictionary<string, string>();
            using var barrier = new Barrier(5);
            var illegal = new System.Collections.Concurrent.ConcurrentBag<string>();

            var readers = Enumerable.Range(0, 4).Select(_ => Task.Run(() =>
            {
                // ReSharper disable once AccessToDisposedClosure
                barrier.SignalAndWait();

                for (var i = 0; i < 50000; i++)
                {
                    var attempts = environment.AppSettings("PasswordAttempts");
                    var interval = environment.AppSettings("PasswordLockoutIntervalValue");

                    if (attempts is null || interval is null
                                         || (attempts != defaults.Attempts && attempts != "5")
                                         || (interval != defaults.Interval && interval != "50"))
                    {
                        illegal.Add($"{attempts}/{interval}");
                    }
                }
            })).ToList();

            var writer = Task.Run(() =>
            {
                // ReSharper disable once AccessToDisposedClosure
                barrier.SignalAndWait();

                for (var i = 0; i < 500; i++)
                {
                    environment.Apply(overridden);
                    environment.Apply(empty);
                }
            });

            await Task.WhenAll(readers.Append(writer));

            illegal.Should().BeEmpty();
        }
    }
}