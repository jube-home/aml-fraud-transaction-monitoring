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
using System.Linq;
using FluentAssertions;
using Jube.Data.Query;
using Jube.Data.Repository.Models;
using Xunit;

namespace Jube.Test.Audit.Platform.EntityApproval
{
    [Trait("Category", "Unit")]
    public sealed class ApprovalRequirementSettingsAuditTests
    {
        private static readonly string[] masterKinds =
        [
            "EntityAnalysisModel", "EntityAnalysisModelList", "EntityAnalysisModelListValue",
            "EntityAnalysisModelDictionary", "EntityAnalysisModelDictionaryKvp", "EntityAnalysisModelRequestXPath",
            "EntityAnalysisModelInlineScript", "EntityAnalysisModelInlineFunction", "EntityAnalysisModelGatewayRule",
            "EntityAnalysisModelSanction", "EntityAnalysisModelAbstractionRule",
            "EntityAnalysisModelAbstractionCalculation", "EntityAnalysisModelTtlCounter",
            "EntityAnalysisModelHttpAdaptation"
        ];

        public static IEnumerable<object[]> Kinds()
        {
            return Enum.GetValues<EntityApprovalKind>().Select(k => new object[] { k });
        }

        [Theory]
        [MemberData(nameof(Kinds))]
        public void EveryKindHasARegisteredSettingNamedAfterIt(EntityApprovalKind kind)
        {
            var key = ApprovalRequirements.SettingOf(kind);

            key.Should().Be("ApprovalsRequired" + kind);
            Jube.DynamicEnvironment.DynamicEnvironment.IsRegistered(key).Should().BeTrue();
        }

        [Fact]
        public void TheFirstFourteenKindsKeepTheirMasterIdsAndAllIdsAreUnique()
        {
            for (var id = 1; id <= masterKinds.Length; id++)
            {
                ((EntityApprovalKind)id).ToString().Should().Be(masterKinds[id - 1]);
            }

            var values = Enum.GetValues<EntityApprovalKind>().Select(k => (int)k).ToList();
            values.Should().OnlyHaveUniqueItems();
        }
    }
}
