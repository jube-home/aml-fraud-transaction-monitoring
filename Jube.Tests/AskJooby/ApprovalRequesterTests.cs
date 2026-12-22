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
using Jube.AskJooby.Security;
using Jube.AskJooby.Security.Models;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    public sealed class ApprovalRequesterTests
    {
        private static readonly Dictionary<int, string> agents = new()
        {
            [1] = "model-risk",
            [2] = "advanced-analytics-training-data"
        };

        [Fact]
        public void AnApprovedCallGoesBackToTheAgentThatAskedForIt()
        {
            ApprovalRequester.AgentFor("Put",
                    [new RequestedToolCall(5, 2, "Put"), new RequestedToolCall(6, 1, "HandBack")], agents)
                .Should().Be("advanced-analytics-training-data");
        }

        [Fact]
        public void AToolNobodyCalledIsRoutedAsUsual()
        {
            ApprovalRequester.AgentFor("Put", [new RequestedToolCall(5, 1, "Get")], agents).Should().BeNull();
        }
    }
}