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
using FluentAssertions;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Ingestion.DynamicEnvironment
{
    [Trait("Category", "Unit")]
    public sealed class InvokeConfigurationDefaultsAuditTests
    {
        [Theory]
        [InlineData("MaxInvokeControllerRequestBytes", "4000")]
        [InlineData("MaximumModelInvokeAsyncQueue", "10000")]
        [InlineData("CallbackTimeout", "1000")]
        [InlineData("PartialResponseMessageSerialisation", "True")]
        [InlineData("AssumeLocalDateInPayloadExtraction", "True")]
        [InlineData("EnablePublicInvokeController", "True")]
        [InlineData("AMQP", "False")]
        [InlineData("ModelInvokeAsynchronousThreads", "1")]
        [InlineData("EnableEngine", "True")]
        [InlineData("NegotiateAuthentication", "False")]
        [InlineData("CsrfOriginCheck", "True")]
        public void AnUnconfiguredSettingTakesTheDefaultTheInvokePathRelaysOn(string key, string expected)
        {
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>());

            environment.AppSettings(key).Should().Be(expected);
        }
    }
}
