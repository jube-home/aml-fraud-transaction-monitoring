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
using Jube.Analytics.Categorical;
using Jube.Dictionary;
using Jube.Engine.Exhaustive.Utilities;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Audit.Features.Exhaustive
{
    [Trait("Category", "Unit")]
    public sealed class CategoricalValueTests
    {
        private static readonly Guid sampleGuid = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e");

        public static IEnumerable<object?[]> Tokens()
        {
            yield return [null, null];
            yield return [new JValue("GB"), "GB"];
            yield return [new JValue(42), "42"];
            yield return [new JValue(1.5), CategoricalNormaliser.ToRaw(1.5)];
            yield return [new JValue(true), CategoricalNormaliser.ToRaw(true)];
            yield return [new JObject { ["a"] = 1 }, null];
            yield return [new JArray(1, 2), null];
            yield return [JValue.CreateNull(), null];
            yield return [new JValue(sampleGuid), sampleGuid.ToString()];
        }

        [Theory]
        [MemberData(nameof(Tokens))]
        public void ATokenIsReducedToTheTextTheCategoricalEncoderKeysOn(JToken? token, string? expected)
        {
            CategoricalValue.FromToken(token!).Should().Be(expected);
        }

        public static IEnumerable<object[]> Pairs()
        {
            yield return [new JValue("GB"), new InternalValue("GB")];
            yield return [new JValue(42), new InternalValue(42)];
            yield return [new JValue(1.5), new InternalValue(1.5)];
            yield return [new JValue(true), new InternalValue(true)];
        }

        [Theory]
        [MemberData(nameof(Pairs))]
        public void TrainingTokensAndRecallInternalValuesAgreeOnTheSameCategoricalText(JToken token,
            InternalValue value)
        {
            var fromToken = CategoricalValue.FromToken(token);

            fromToken.Should().NotBeNull();
            CategoricalValue.FromInternalValue(value).Should().Be(fromToken);
        }
    }
}