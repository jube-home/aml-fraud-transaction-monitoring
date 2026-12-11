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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Schema.PocoSchema.Vector
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class PocoVectorColumnTests(DatabaseFixture fx)
    {
        public static IEnumerable<object[]> VectorClasses()
        {
            yield return [typeof(AskJoobyCompaction)];
            yield return [typeof(AskJoobyMemory)];
            yield return [typeof(AskJoobyMessage)];
            yield return [typeof(AskJoobyRagChunk)];
        }

        [Theory]
        [MemberData(nameof(VectorClasses))]
        public async Task AnEntityInsertNeverWritesTheVectorAndAnEntityUpdateNeverTouchesItAsync(Type type)
        {
            await using var db = fx.GetDbContext();

            var probe = await VectorColumnObserver.ObserveAsync(db, type);

            probe.InsertLeftTheVectorNull.Should().BeTrue();
            probe.UpdateLeftTheVectorAlone.Should().BeTrue();
        }

        [Theory]
        [MemberData(nameof(VectorClasses))]
        public async Task AnEntityReadNeverSelectsOrMaterialisesTheVectorAsync(Type type)
        {
            await using var db = fx.GetDbContext();

            var probe = await VectorColumnObserver.ObserveAsync(db, type);

            probe.EntityReadWorked.Should().BeTrue();
            probe.EntityReadSelectNamesTheVector.Should().BeFalse();
            probe.EntityReadVector.Should().BeNull();
        }

        [Theory]
        [MemberData(nameof(VectorClasses))]
        public async Task OnlySqlThatCastsTheVectorToTextCanReadItBecauseNoVectorTypeIsRegisteredAsync(Type type)
        {
            await using var db = fx.GetDbContext();

            var probe = await VectorColumnObserver.ObserveAsync(db, type);

            probe.ExplicitProjection.Should().Be("THROWS InvalidCastException");
        }
    }
}
