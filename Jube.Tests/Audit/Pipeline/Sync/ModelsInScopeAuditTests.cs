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

using System.Linq;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Extensions;
using Xunit;
using ModelContext = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Context;
using Model = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Audit.Pipeline.Sync
{
    [Trait("Category", "Unit")]
    public sealed class ModelsInScopeAuditTests
    {
        private static ModelContext ContextWithModels(System.Collections.Generic.HashSet<int>? scope)
        {
            var context = new ModelContext();

            foreach (var id in new[] { 1, 2, 3 })
            {
                context.EntityAnalysisModels.ActiveEntityAnalysisModels[id] = new Model();
            }

            context.EntityAnalysisModels.SynchronisationScope = scope;

            return context;
        }

        [Theory]
        [InlineData(null, new[] { 1, 2, 3 })]
        [InlineData(new[] { 2 }, new[] { 2 })]
        [InlineData(new[] { 9 }, new int[0])]
        [InlineData(new int[0], new int[0])]
        public void ASynchronisationScopeRestrictsTheModelsAndNullMeansEveryActiveModel(int[]? scope, int[] expected)
        {
            var context = ContextWithModels(scope == null ? null : [.. scope]);

            context.ModelsInScope().Select(m => m.Key).Should().BeEquivalentTo(expected);
            expected.All(context.IsInScope).Should().BeTrue();
        }

        [Fact]
        public void AModelOutsideAScopeIsNotInScope()
        {
            ContextWithModels([2]).IsInScope(1).Should().BeFalse();
        }
    }
}
