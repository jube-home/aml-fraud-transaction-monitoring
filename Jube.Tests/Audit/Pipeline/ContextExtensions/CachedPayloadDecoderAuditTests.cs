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
using FluentAssertions;
using FluentAssertions.Execution;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.AbstractionRulesWithSearchKeys;
using Xunit;

namespace Jube.Test.Audit.Pipeline.ContextExtensions
{
    [Trait("Category", "Unit")]
    public sealed class CachedPayloadDecoderAuditTests
    {
        [Fact]
        public void TheReferenceDateIndexAndMappedIndexesAreDecodedByNameAndUnmappedOrNegativeIndexesAreSkipped()
        {
            var date = new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc);
            var raw = new DictionaryNoBoxing<int>();
            raw.Add(-1, date);
            raw.Add(0, 12.5);
            raw.Add(99, "unmapped");
            raw.Add(-2, "negative");

            var decoded = CachedPayloadDecoder.Decode(new Dictionary<string, DictionaryNoBoxing<int>> { ["k"] = raw },
                new Dictionary<int, string> { [0] = "Amount" }, "TxnDateTime");

            using var scope = new AssertionScope();
            decoded.Should().ContainKey("k");
            decoded["k"]["TxnDateTime"].AsDateTime().Should().Be(date);
            decoded["k"]["Amount"].AsDouble().Should().Be(12.5);
            decoded["k"].Count.Should().Be(2);
        }

        [Fact]
        public void AMissingParseIndexStillDecodesTheReferenceDateAndDropsEveryOtherIndex()
        {
            var date = new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc);
            var raw = new DictionaryNoBoxing<int>();
            raw.Add(-1, date);
            raw.Add(0, 12.5);

            var decoded = CachedPayloadDecoder.Decode(new Dictionary<string, DictionaryNoBoxing<int>> { ["k"] = raw },
                null!, "TxnDateTime");

            decoded["k"].Count.Should().Be(1);
            decoded["k"]["TxnDateTime"].AsDateTime().Should().Be(date);
        }
    }
}
