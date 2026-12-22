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

using System;
using System.Linq;
using FluentAssertions;
using Jube.AskJooby.Governance.Models;
using Jube.Data.Repository.Models;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    public sealed class TurnStopReasonParityTests
    {
        [Fact]
        public void TheStoredStopReasonCodesMatchTheOnesTheGovernorEmitsNameForName()
        {
            var governor = Enum.GetValues<TurnStopReason>().ToDictionary(v => v.ToString(), v => (int)v);
            var stored = Enum.GetValues<AskJoobyRunStopReason>().ToDictionary(v => v.ToString(), v => (int)v);

            stored.Should().BeEquivalentTo(governor,
                "the column holds the integer, so a code that means one thing to the governor and another "
                + "to the data layer would silently mislabel every turn that stopped early");
        }

        [Fact]
        public void EveryReasonTheGovernorCanRaiseFitsTheStoredByteColumn()
        {
            Enum.GetValues<TurnStopReason>().Select(v => (int)v).All(v => v is >= 1 and <= 255).Should().BeTrue();
        }
    }
}