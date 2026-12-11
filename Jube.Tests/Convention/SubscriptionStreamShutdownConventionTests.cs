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
using System.IO;
using System.Linq;
using FluentAssertions;
using Jube.Test.Security.PenTest;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Convention")]
    public sealed class SubscriptionStreamShutdownConventionTests
    {
        [Fact]
        public void EveryStreamHeldOpenForASubscriberEndsWhenTheHostIsStopping()
        {
            var streams = Directory.EnumerateFiles(Path.Combine(PenTestPaths.RepositoryRoot, "Jube.App", "Endpoints"),
                    "*.cs", SearchOption.AllDirectories)
                .Select(File.ReadAllText)
                .Where(text => text.Contains("registry.Track(", StringComparison.Ordinal))
                .ToList();

            streams.Should().HaveCountGreaterThanOrEqualTo(2);
            streams.Should().OnlyContain(text =>
                    text.Contains("CreateLinkedTokenSource(token, lifetime.ApplicationStopping)",
                        StringComparison.Ordinal),
                "a subscription never ends by itself, so an open tab would hold the web server open for the whole shutdown budget");
        }
    }
}
