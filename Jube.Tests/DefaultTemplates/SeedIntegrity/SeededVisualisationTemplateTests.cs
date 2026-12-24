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
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;
using Jube.Test.DefaultTemplates.SeedIntegrity.Support;
using Xunit;
using Jube.Dto.Options;
using Jube.Service.Charts.Datasource.Template;

namespace Jube.Test.DefaultTemplates.SeedIntegrity;

[Trait("Category", "Unit")]
public sealed class SeededVisualisationTemplateTests
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    private static IEnumerable<SeededDatasource> Templates =>
        library.Datasources.Where(d => d.DisplayKindId == (int)DatasourceDisplayKind.Template);

    [Fact]
    public void EveryTemplateParsesInTheTemplateDialect()
    {
        var offenders = new List<string>();

        foreach (var d in Templates)
        {
            try
            {
                DatasourceTemplate.Validate(d.TemplateText);
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                offenders.Add(d.Display + ": " + e.Message);
            }
        }

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void EveryTemplateReferencesOnlyColumnsItsCommandReturns()
    {
        var offenders = new List<string>();

        foreach (var d in Templates)
        {
            var columns = d.Series.Select(s => s.Name).ToHashSet(StringComparer.Ordinal);
            var text = d.TemplateText!;
            var referenced = Regex.Matches(text, @"\brow\.([A-Za-z_]\w*)").Select(m => m.Groups[1].Value)
                .Concat(Regex.Matches(text, """\brow\[['"]([^'"]+)['"]\]""").Select(m => m.Groups[1].Value));

            offenders.AddRange(
                referenced.Where(c => !columns.Contains(c)).Distinct().Select(c => d.Display + " / " + c));
        }

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void NoTemplateCarriesAScriptAnInlineStyleOrAnEventHandler()
    {
        Templates.Where(d => Regex.IsMatch(d.TemplateText!, @"<script|\sstyle\s*=|\son[a-z]+\s*=|javascript:",
                RegexOptions.IgnoreCase))
            .Select(d => d.Display).Should().BeEmpty();
    }
}