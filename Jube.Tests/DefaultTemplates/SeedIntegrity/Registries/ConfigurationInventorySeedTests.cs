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

namespace Jube.Test.DefaultTemplates.SeedIntegrity.Registries;

[Trait("Category", "Unit")]
public sealed class ConfigurationInventorySeedTests
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    [Fact]
    public void EveryApprovalKindLiteralIsADefinedKind()
    {
        var defined = Enum.GetValues<Jube.Data.Repository.Models.EntityApprovalKind>().Select(v => (int)v).ToHashSet();
        var offenders = new List<string>();

        foreach (var d in library.Registry("Configuration: Inventory and Change Audit").Datasources)
        {
            foreach (Match m in Regex.Matches(d.Command, """
                                                         "EntityApprovalKindId"\s*=\s*(\d+)
                                                         """))
            {
                if (!defined.Contains(int.Parse(m.Groups[1].Value)))
                {
                    offenders.Add(d.Display + " kind " + m.Groups[1].Value);
                }
            }

            foreach (Match m in Regex.Matches(d.Command, @"WHEN (\d+) THEN '([^']*)'"))
            {
                if (d.Command.Contains("KindId", StringComparison.Ordinal) && int.Parse(m.Groups[1].Value) > 25)
                {
                    offenders.Add(d.Display + " decode " + m.Groups[1].Value);
                }
            }
        }

        offenders.Should().BeEmpty();
    }
}