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
using System.Linq;
using FluentAssertions;
using FluentValidation;
using Jube.Data.Repository;
using Jube.Dto.EntityAnalysisModel;
using Jube.Resources;
using Jube.Validations.EntityAnalysisModel;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Validations
{
    [Trait("Category", "Unit")]
    public sealed class EntityAnalysisModelDtoValidatorPayloadFormatTests
    {
        private static readonly IStringLocalizer localiser =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                    NullLoggerFactory.Instance)
                .Create(typeof(EntityAnalysisModelResources));

        private static string[] Codes(byte format, string entryPath, string referenceDatePath,
            byte referenceDateLocation = 1)
        {
            var validator = new EntityAnalysisModelDtoValidator(new EntityAnalysisModelRepository(null), localiser);

            var dto = new EntityAnalysisModelDto
            {
                EntryPayloadLocationTypeId = format,
                EntryXPath = entryPath,
                ReferenceDateXPath = referenceDatePath,
                ReferenceDatePayloadLocationTypeId = referenceDateLocation
            };

            var result = validator.Validate(dto, options => options.IncludeProperties(
                x => x.EntryPayloadLocationTypeId, x => x.EntryXPath, x => x.ReferenceDateXPath));

            return
                [.. result.Errors.Select(e => e.ErrorCode).Distinct().OrderBy(c => c, StringComparer.CurrentCulture)];
        }

        [Theory]
        [InlineData((byte)0)]
        [InlineData((byte)1)]
        [InlineData((byte)2)]
        public void BothKnownFormatsAndAnOmittedValueAreAccepted(byte format)
        {
            Codes(format, "$.A", "$.B").Should().NotContain("EntryPayloadLocationTypeIdInvalid");
        }

        [Theory]
        [InlineData((byte)3)]
        [InlineData((byte)4)]
        [InlineData((byte)255)]
        public void AnyOtherFormatIsRefused(byte format)
        {
            Codes(format, "$.A", "$.B").Should().Contain("EntryPayloadLocationTypeIdInvalid");
        }

        [Theory]
        [InlineData("/Txn/TxnId")]
        [InlineData("//TxnId")]
        [InlineData("/Txn/Lines/Line[@n='2']")]
        [InlineData("string(/Txn/TxnId)")]
        [InlineData("concat(/a/b,'-',/a/c)")]
        [InlineData("/*[local-name()='Txn']/*[local-name()='TxnId']")]
        [InlineData("count(//Line)")]
        public void ValidXPathExpressionsAreAcceptedForAnXmlModel(string path)
        {
            Codes(2, path, path).Should().BeEmpty();
        }

        [Theory]
        [InlineData("/Txn/[")]
        [InlineData("///")]
        [InlineData("$.TxnId")]
        [InlineData("$.a.b[0]")]
        [InlineData("foo(")]
        [InlineData("/a/@")]
        public void AnExpressionThatIsNotXPathIsRefusedForAnXmlModelOnBothPaths(string path)
        {
            Codes(2, path, path).Should().Equal("EntryXPathInvalid", "ReferenceDateXPathInvalid");
        }

        [Fact]
        public void TheReferenceDatePathIsNotCheckedAsXPathWhenTheReferenceDateIsTheClock()
        {
            Codes(2, "/Txn/TxnId", "$.not.xpath", referenceDateLocation: 3).Should().BeEmpty();
        }

        [Theory]
        [InlineData("$.TxnId")]
        [InlineData("$.a.b[0]")]
        [InlineData("$..x")]
        [InlineData("$.items[?(@.k == 1)].v")]
        [InlineData("$['a b']")]
        [InlineData("$.a[*].b")]
        [InlineData("$.a[0:2]")]
        [InlineData("TxnId")]
        [InlineData("$.a.b.c.d.e")]
        public void ValidJsonPathExpressionsAreAcceptedForAJsonModel(string path)
        {
            Codes(1, path, path).Should().BeEmpty();
            Codes(0, path, path).Should().BeEmpty();
        }

        [Theory]
        [InlineData("$.a[")]
        [InlineData("$.a[?(")]
        [InlineData("$['a")]
        public void AnExpressionThatIsNotJsonPathIsRefusedForAJsonModelOnBothPaths(string path)
        {
            var codes = Codes(1, path, path);

            codes.Should().Contain("EntryJsonPathInvalid").And.Contain("ReferenceDateJsonPathInvalid");
        }

        [Theory]
        [InlineData("$.a[")]
        [InlineData("$.a[?(")]
        public void AJsonModelAppliesNoXPathCodeAndAnXmlModelAppliesNoJsonPathCode(string path)
        {
            Codes(1, path, path).Should().NotContain("EntryXPathInvalid").And.NotContain("ReferenceDateXPathInvalid");
            Codes(2, path, path).Should().NotContain("EntryJsonPathInvalid").And
                .NotContain("ReferenceDateJsonPathInvalid");
        }

        [Fact]
        public void TheJsonPathCheckIsNotAppliedToTheReferenceDatePathWhenTheReferenceDateIsTheClock()
        {
            Codes(1, "$.TxnId", "$.not[", referenceDateLocation: 3).Should().BeEmpty();
        }

        [Fact]
        public void ABlankPathIsReportedAsRequiredAndNotAsInvalidJsonPathToo()
        {
            var codes = Codes(1, "", "$.TxnDateTime");

            codes.Should().Contain("EntryXPathNotEmpty").And.NotContain("EntryJsonPathInvalid");
        }

        [Fact]
        public void TheRegexOperatorIsStillRefusedForBothFormats()
        {
            Codes(1, "$.a[?(@.b=~/x/)]", "$.a").Should().Contain("XPathRegexNotPermitted");
            Codes(2, "/a[.=~'x']", "/a").Should().Contain("XPathRegexNotPermitted");
        }

        [Fact]
        public void ABlankPathIsStillRequiredForAnXmlModelAndNotReportedAsInvalidXPathToo()
        {
            var codes = Codes(2, "", "/Txn/D");

            codes.Should().Contain("EntryXPathNotEmpty").And.NotContain("EntryXPathInvalid");
        }

        [Fact]
        public void AnOverlongPathIsStillRefusedForAnXmlModel()
        {
            var path = "/a" + string.Concat(Enumerable.Repeat("/b", 600));

            Codes(2, path, "/a").Should().Contain("EntryXPathMaximumLength");
        }
    }
}