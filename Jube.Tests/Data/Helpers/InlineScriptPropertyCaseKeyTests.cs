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
using Jube.Data.Helpers;
using Xunit;

// ReSharper disable once CheckNamespace
namespace Jube.Test.DataHelpers
{
    [Trait("Category", "Unit")]
    public sealed class InlineScriptPropertyCaseKeyTests
    {
        private const string CSharp = """
                                      public class Script
                                      {
                                          [ReportTable]
                                          public string CustomerGroupId { get; set; }

                                          [SearchKey]
                                          public string DeviceId { get; set; }

                                          public double? Score { get; set; }
                                      }
                                      """;

        private const string VisualBasic = """
                                           Public Class Script
                                               <ReportTable> Public Property CustomerGroupId As String
                                               Public Property DeviceId As String
                                           End Class
                                           """;

        [Fact]
        public void APropertyDecoratedWithReportTableIsRecognisedInCSharp()
        {
            var properties = SyntaxTreeHelpers.GetPublicProperties(CSharp, true);

            properties["CustomerGroupId"].ReportTable.Should().BeTrue();
            properties["DeviceId"].ReportTable.Should().BeFalse();
            properties["DeviceId"].SearchKey.Should().BeTrue();
            properties["Score"].ReportTable.Should().BeFalse();
        }

        [Fact]
        public void APropertyDecoratedWithReportTableIsRecognisedInVisualBasic()
        {
            var properties = SyntaxTreeHelpers.GetPublicProperties(VisualBasic);

            properties["CustomerGroupId"].ReportTable.Should().BeTrue();
            properties["DeviceId"].ReportTable.Should().BeFalse();
        }

        [Fact]
        public void TheGuidOfAPropertyIsTheSameEveryTime()
        {
            var registration = Guid.Parse("bc81ff60-3254-4f1a-9003-ecae5e114142");

            InlineScriptPropertyGuid.Of(registration, "CustomerGroupId").Should()
                .Be(InlineScriptPropertyGuid.Of(registration, "CustomerGroupId"));
        }

        [Fact]
        public void TwoPropertiesOfOneRegistrationHaveDifferentGuids()
        {
            var registration = Guid.NewGuid();

            InlineScriptPropertyGuid.Of(registration, "CustomerGroupId").Should()
                .NotBe(InlineScriptPropertyGuid.Of(registration, "DeviceId"));
        }

        [Fact]
        public void TheSamePropertyOfTwoRegistrationsHasDifferentGuids()
        {
            InlineScriptPropertyGuid.Of(Guid.NewGuid(), "CustomerGroupId").Should()
                .NotBe(InlineScriptPropertyGuid.Of(Guid.NewGuid(), "CustomerGroupId"));
        }
    }
}
