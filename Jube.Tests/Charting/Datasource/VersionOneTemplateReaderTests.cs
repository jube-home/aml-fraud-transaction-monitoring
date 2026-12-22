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
using FluentValidation.Results;
using Jube.Service.CaseDispatch;
using Jube.Service.Charts.Datasource.Exceptions;
using Jube.Service.Charts.Datasource.Template;
using Jube.Service.Charts.Datasource.Template.Models;
using Xunit;

namespace Jube.Test.Charting.Datasource
{
    [Trait("Category", "Unit")]
    public sealed class VersionOneTemplateReaderTests
    {
        private const string MasterExampleForm =
            "<p>This form will support most unstyled elements available to HTML forms.</p>\n" +
            "<p>Injection of Javascript to support validation and additional styling is not supported at this time.</p>\n" +
            "<p>The submit button is added during rendering.  The submit button will query the name and value attributes and create the payload for processing.</p>\n" +
            "Example Textbox Element: \n<br/>\n<input id='ExampleTextboxElement'/>";

        private const string MasterExampleDisplay =
            "This is an example Cases Workflow Display:\nThe transaction amount is:\n<br/>\n<br/>\n" +
            "<div style='font-size:30px'>[@Payload.AccountId@]</div>\n<br/>\n" +
            "The tokens are taken from the Cases Workflows XPath and can be laid out in HTML.";

        private const string ClientForm =
            "<p style='color:#336699'>Record the outcome of the customer call.</p>\n" +
            "Spoke to customer: <input id='SpokeToCustomer'/>\n<br/>\n" +
            "Outcome: <select id='Outcome'><option value='Genuine'>Genuine</option><option value='Fraud'>Fraud</option></select>\n" +
            "<br/>\nNotes: <textarea id='CallNotes'></textarea>";

        private const string ClientDisplay =
            "<div style='font-size:20px;color:#990000'>Card BIN [@Payload.CardBin@]</div>\n" +
            "<img src='/images/card.png' alt='card'/>\n" +
            "<br/>Merchant [@Payload.MerchantId@] amount [@Payload.Amount@]";

        private static Dictionary<string, object?> Roots(params (string Name, object Value)[] payload)
        {
            return new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["Payload"] =
                    payload.ToDictionary(p => p.Name, object? (p) => p.Value, StringComparer.OrdinalIgnoreCase)
            };
        }

        private static string Display(string html, IReadOnlyDictionary<string, object?> roots)
        {
            return DatasourceTemplate.RenderForm(
                VersionOneTemplateReader.Effective(html, VersionOneTemplateReader.VersionOne),
                roots, new Dictionary<string, string?>(), true).Html;
        }

        [Theory]
        [InlineData(MasterExampleForm)]
        [InlineData(MasterExampleDisplay)]
        [InlineData(ClientForm)]
        [InlineData(ClientDisplay)]
        public void TheCurrentDialectRefusesVersionOneMarkupAsItIs(string html)
        {
            var act = () => DatasourceTemplate.CompileForm(html);

            act.Should().Throw<DatasourceChartException>();
        }

        [Fact]
        public void TheMasterExampleFormCompilesWithItsTextboxNamedByItsId()
        {
            var html = VersionOneTemplateReader.Effective(MasterExampleForm, VersionOneTemplateReader.VersionOne);

            DatasourceTemplate.CompileForm(html).Fields.Select(f => f.Name).Should().Equal("ExampleTextboxElement");

            var submitted = new Dictionary<string, string?> { ["ExampleTextboxElement"] = "Called the customer" };
            var result = DatasourceTemplate.ValidateSubmission(html, Roots(), submitted);

            result.Errors.Should().BeEmpty();
            result.Accepted.Should().ContainKey("ExampleTextboxElement");
        }

        [Fact]
        public void TheMasterExampleDisplayRendersItsTokenWithoutTheStyle()
        {
            var rendered = Display(MasterExampleDisplay, Roots(("AccountId", "Test1")));

            rendered.Should().Contain("Test1").And.Contain("This is an example Cases Workflow Display:");
            rendered.Should().NotContain("style").And.NotContain("[@");
        }

        [Fact]
        public void TheClientFormCompilesWithEveryFieldNamedByItsId()
        {
            var schema = DatasourceTemplate.CompileForm(
                VersionOneTemplateReader.Effective(ClientForm, VersionOneTemplateReader.VersionOne));

            schema.Fields.Select(f => f.Name).Should().Equal("SpokeToCustomer", "Outcome", "CallNotes");
            schema.Fields.Select(f => f.Kind).Should().Equal(FormFieldKind.Text, FormFieldKind.Select,
                FormFieldKind.TextArea);
            schema.Fields[1].Options.Should().Equal("Genuine", "Fraud");
        }

        [Fact]
        public void ASubmissionOfTheClientFormValidatesAgainstTheSameReading()
        {
            var html = VersionOneTemplateReader.Effective(ClientForm, VersionOneTemplateReader.VersionOne);
            var submitted = new Dictionary<string, string?>
            {
                ["SpokeToCustomer"] = "Yes",
                ["Outcome"] = "Fraud",
                ["CallNotes"] = "Customer did not recognise the payment."
            };

            var result = DatasourceTemplate.ValidateSubmission(html, Roots(), submitted);

            result.Errors.Should().BeEmpty();
            result.Accepted.Keys.Should().BeEquivalentTo("SpokeToCustomer", "Outcome", "CallNotes");

            submitted["Outcome"] = "Unknown";

            DatasourceTemplate.ValidateSubmission(html, Roots(), submitted).Errors
                .Should().ContainSingle(e => e.Name == "Outcome");
        }

        [Fact]
        public void TheClientDisplayRendersWithItsTokensSubstitutedAndNoImageOrStyle()
        {
            var rendered = Display(ClientDisplay,
                Roots(("CardBin", "445566"), ("MerchantId", "M-778"), ("Amount", 123.45m)));

            rendered.Should().Contain("Card BIN 445566").And.Contain("Merchant M-778").And.Contain("123.45");
            rendered.Should().NotContain("<img").And.NotContain("style").And.NotContain("[@");
        }

        [Fact]
        public void ScriptsAndLinksAreDroppedAndTheirTextKeptOnlyForLinks()
        {
            var read = VersionOneTemplateReader.Read(
                "<div onclick='x()'>Hi <a href='https://example.com'>there</a><script>alert(1)</script></div>");

            read.Should().Be("<div>Hi there</div>");
        }

        [Fact]
        public void UnknownTokensAreKeptAsTextRatherThanEvaluated()
        {
            var rendered = Display("<p>[@CurrencyAmount@] [@Payload.Amount@]</p>", Roots(("Amount", 5)));

            rendered.Should().Contain("[@CurrencyAmount@]").And.Contain("5");
        }

        [Fact]
        public void MarkupTheCurrentDialectAcceptsIsReadUnchangedEvenWhenMarkedVersionOne()
        {
            const string current = "<form><label for=\"Reason\">Why</label><input name=\"Reason\"></form>";

            VersionOneTemplateReader.Effective(current, VersionOneTemplateReader.VersionOne).Should().Be(current);
            VersionOneTemplateReader.Effective(ClientForm, null).Should().Be(ClientForm);
        }

        [Fact]
        public void AVersionOneRowSavedUnchangedIsAcceptedAndAChangedOneMustUseTheCurrentDialect()
        {
            var guard = new CaseTemplateGuard(null!);

            var unchanged = new ValidationResult();
            guard.Append(unchanged, ClientForm.Replace("\n", "\r\n"), null, ClientForm,
                VersionOneTemplateReader.VersionOne);
            unchanged.IsValid.Should().BeTrue();

            var changed = new ValidationResult();
            guard.Append(changed, ClientForm + "<img src='x.png'/>", null, ClientForm,
                VersionOneTemplateReader.VersionOne);
            changed.Errors.Should().ContainSingle(e => e.ErrorCode == "TemplateVersionOneChanged")
                .Which.ErrorMessage.Should().Contain("version 1").And.Contain("current template language");

            var rewritten = new ValidationResult();
            guard.Append(rewritten, "<input name=\"SpokeToCustomer\">", null, ClientForm,
                VersionOneTemplateReader.VersionOne);
            rewritten.IsValid.Should().BeTrue();

            var current = new ValidationResult();
            guard.Append(current, ClientForm, null, ClientForm);
            current.Errors.Should().ContainSingle(e => e.ErrorCode == "TemplateInvalid");
        }
    }
}