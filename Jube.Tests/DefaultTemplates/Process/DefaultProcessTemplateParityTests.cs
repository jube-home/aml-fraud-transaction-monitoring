/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.IO;
using System.Linq;
using FluentAssertions;
using Jube.Service.Process.Library;
using Jube.Test.DefaultTemplates.Process.Support;
using Jube.Test.DefaultTemplates.Provision.Support;
using Xunit;

namespace Jube.Test.DefaultTemplates.Process
{
    [Trait("Category", "Unit")]
    public sealed class DefaultProcessTemplateParityTests
    {
        [Fact]
        public void TheCommittedTemplateSeedIsExactlyWhatTheCaptureWouldWriteFromTheLibraryNow()
        {
            var path = Path.Combine(DefaultTemplateCatalogue.SolutionRoot(), "Jube.Migrations", "Branches", "VueVapor",
                "Seeds", "DefaultProcessTemplates.sql");

            File.ReadAllText(path).Should().Be(DefaultProcessTemplateSql.Render(DefaultProcessTemplateSource.Rows()),
                "the seed is generated from the C# library: capture it again with JubeProcessTemplateCapture after a change");
        }

        [Fact]
        public void EveryLibraryDefinitionHasATemplateRowOfTheSameIdentityAndNothingIsMissingOrExtra()
        {
            var rows = DefaultProcessTemplateSource.Rows();

            rows.Select(s => (s.KindId, s.Key)).Should().BeEquivalentTo(
                ProcessLibrary.Definitions.Select(s => ((byte)s.Kind, s.Key)));

            foreach (var library in ProcessLibrary.Definitions)
            {
                var row = rows.Single(s => s.Key == library.Key && s.KindId == (byte)library.Kind);

                row.ProcessTypeId.Should().Be((short?)library.ProcessTypeId);
                row.Name.Should().Be(library.Name);
                row.Description.Should().Be(library.Description);
                row.RunAsUser.Should().Be(library.RunAsUser);
                row.Content.Should().Be(library.Xml);
            }
        }

        [Fact]
        public void TheTemplateGuidIsTheMd5OfTheTableKindAndKeyAsAGuid()
        {
            DefaultProcessTemplateSource.TemplateGuid(1, "decision-review").ToString()
                .Should().MatchRegex("^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$");
            DefaultProcessTemplateSource.TemplateGuid(1, "decision-review")
                .Should().NotBe(DefaultProcessTemplateSource.TemplateGuid(2, "decision-review"));
        }

        [Fact]
        public void NoTemplateContentContainsTheQuoteTheSeedWrapsItsDocumentsIn()
        {
            DefaultProcessTemplateSource.Rows().Should()
                .OnlyContain(o => !o.Content.Contains(DefaultProcessTemplateSql.Quote));
        }
    }
}