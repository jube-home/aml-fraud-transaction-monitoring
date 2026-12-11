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
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code;
using Jube.BackgroundJobs;
using Jube.Svirfd;
using Jube.Test.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;
using Svirfd;
using Xunit;

namespace Jube.Test.Svirfd
{
    [Trait("Category", "Unit")]
    public sealed class SvirfdStartupTests
    {
        private static readonly TimeSpan soon = TimeSpan.FromSeconds(30);
        private readonly BackgroundJobRegistry registry = new();
        private readonly TestLog log = new();

        private SvirfdStartup Startup(SvirfdSettings settings)
        {
            return new SvirfdStartup(new SvirfdHost(settings, new HttpClient(), NullLogger.Instance), settings, log,
                registry);
        }

        private static SvirfdSettings Fixture(bool waitForReady, TimeSpan? startupWait = null)
        {
            return new SvirfdSettings
            {
                Mode = SvirfdMode.Directory,
                Directory = SvirfdFixture.Directory,
                BackgroundStart = false,
                WaitForReady = waitForReady,
                StartupWait = startupWait ?? TimeSpan.FromMinutes(5)
            };
        }

        [Fact]
        public async Task ADisabledIndexIsNeitherStartedNorWaitedForAsync()
        {
            await using var startup = Startup(new SvirfdSettings { Enabled = false, WaitForReady = true });

            startup.Prepare().Should().BeFalse();
            startup.WaitForIndexAsync(CancellationToken.None).IsCompletedSuccessfully.Should().BeTrue();
            registry.All.Should().BeEmpty();
        }

        [Fact]
        public async Task WithoutWaitForReadyTheStartIsNotHeldAsync()
        {
            await using var startup = Startup(Fixture(false));

            startup.Prepare().Should().BeTrue();
            startup.WaitForIndexAsync(CancellationToken.None).IsCompletedSuccessfully.Should().BeTrue();
        }

        [Fact]
        public async Task WithWaitForReadyTheStartIsHeldUntilTheIndexHasLoadedAsync()
        {
            await using var startup = Startup(Fixture(true));
            startup.Prepare().Should().BeTrue();

            var wait = startup.WaitForIndexAsync(CancellationToken.None);

            wait.IsCompleted.Should().BeFalse();

            await startup.StartAsync(CancellationToken.None);
            await wait.WaitAsync(soon, CancellationToken.None);

            log.Entries.Should().NotContain(e => e.Level == "WARN");
            registry.All.Should().ContainSingle().Which.Sample().Failures.Should().Be(0);
        }

        [Fact]
        public async Task AnIndexThatDoesNotLoadInTimeLetsTheStartGoOnWithAWarnAsync()
        {
            await using var startup = Startup(Fixture(true, TimeSpan.FromMilliseconds(200)));

            await startup.WaitForIndexAsync(CancellationToken.None).WaitAsync(soon, CancellationToken.None);

            log.Entries.Should().ContainSingle(e => e.Level == "WARN" && e.Message.Contains("did not load within"));
        }

        [Fact]
        public async Task AStopSignalEndsTheWaitWithoutAnErrorAsync()
        {
            await using var startup = Startup(Fixture(true));
            using var stopping = new CancellationTokenSource();

            var wait = startup.WaitForIndexAsync(stopping.Token);
            wait.IsCompleted.Should().BeFalse();

            await stopping.CancelAsync();
            await wait.WaitAsync(soon, CancellationToken.None);

            log.Entries.Where(w => w.Level is "WARN" or "ERROR").Should().BeEmpty();
        }

        [Fact]
        public async Task ALoadThatFailsReleasesTheStartAsync()
        {
            var settings = new SvirfdSettings
            {
                Mode = SvirfdMode.Directory,
                Directory = "/zz-no-such-svirfd-directory",
                BackgroundStart = false,
                WaitForReady = true,
                StartupWait = TimeSpan.FromMinutes(5)
            };
            await using var startup = Startup(settings);
            startup.Prepare().Should().BeTrue();

            await startup.StartAsync(CancellationToken.None).WaitAsync(soon, CancellationToken.None);
            await startup.WaitForIndexAsync(CancellationToken.None).WaitAsync(soon, CancellationToken.None);
        }
    }
}
