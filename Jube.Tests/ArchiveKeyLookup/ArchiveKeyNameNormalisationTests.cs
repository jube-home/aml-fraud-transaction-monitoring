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
using Jube.Data.Query.ArchiveKeyLookup;
using Jube.Dto.Options;
using Jube.Engine.Integrity;
using Xunit;

namespace Jube.Test.ArchiveKeyLookup
{
    [Trait("Category", "Unit")]
    public sealed class ArchiveKeyNameNormalisationTests
    {
        [Theory]
        [InlineData("Customer Ref", "Customer_Ref")]
        [InlineData("Plain", "Plain")]
        [InlineData("Two  Spaces", "Two__Spaces")]
        [InlineData("Already_Done", "Already_Done")]
        public void TheEnginesFormOfAKeyReplacesEverySpaceWithAnUnderscore(string name, string key)
        {
            ArchiveKeyKindDescriptor.KeyOf(name).Should().Be(key);
        }

        [Theory]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelRequestXPath)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelInlineFunction)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelAbstractionRule)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelAbstractionCalculation)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelTtlCounter)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelHttpAdaptation)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelActivationRule)]
        public void TheFieldTheEngineDeclaresAndTheFieldTheQueryBuildsAgreeForANameWithASpaceForEveryKind(
            ArchiveKeySourceKind kind)
        {
            var field = ArchiveKeyField.Of(kind, Guid.NewGuid(), "Some Name", 1, true, null);
            var declared = EngineModelStateBuilder.Declare(kind, field.Guid, "Some Name", 1);

            field.Name.Should().Be("Some_Name");
            field.DisplayName.Should().Be("Some Name");
            declared.Key.Should().Be(field.Name);
            declared.JsonPath.Should().Equal(field.PathSegments);
            field.PathSegments.Should().Contain("Some_Name").And.NotContain("Some Name");
        }

        [Fact]
        public void AFieldIsFoundByItsRawNameItsEngineFormAndNothingElse()
        {
            var field = ArchiveKeyField.Of(ArchiveKeySourceKind.EntityAnalysisModelRequestXPath, Guid.NewGuid(),
                "Customer Ref", 1, true, null);

            field.Matches("Customer Ref").Should().BeTrue();
            field.Matches("Customer_Ref").Should().BeTrue();
            field.Matches("customer_ref").Should().BeFalse();
            field.Matches("Customer").Should().BeFalse();
            field.Matches(null).Should().BeFalse();
        }

        [Fact]
        public void TheEntryKeyKeepsItsRawNameBecauseTheEngineKeysTheEntryUnderItsRawName()
        {
            var field = ArchiveKeyField.ForEntryKey(Guid.NewGuid(), "Txn Id");

            field.Name.Should().Be("Txn Id");
            field.PathSegments.Should().Equal("payload", "Txn Id");
            field.Matches("Txn Id").Should().BeTrue();
            field.Matches("Txn_Id").Should().BeFalse();
        }
    }
}
