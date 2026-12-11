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
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelInvoke.Replay;
using Xunit;

namespace Jube.Test.Audit.Workers.Reprocessing
{
    [Trait("Category", "Unit")]
    public sealed class ReplayPayloadBuilderDataTypeAuditTests
    {
        [Theory]
        [InlineData(typeof(int), 2)]
        [InlineData(typeof(int?), 2)]
        [InlineData(typeof(double), 3)]
        [InlineData(typeof(double?), 3)]
        [InlineData(typeof(DateTime), 4)]
        [InlineData(typeof(DateTime?), 4)]
        [InlineData(typeof(bool), 5)]
        [InlineData(typeof(bool?), 5)]
        [InlineData(typeof(string), 1)]
        [InlineData(typeof(Guid), 1)]
        [InlineData(typeof(long), 1)]
        public void APropertyTypeMapsToItsPayloadDataTypeWithNullableUnwrapped(Type type, int expected)
        {
            ReplayPayloadBuilder.DataTypeOf(type).Should().Be(expected);
        }
    }
}
