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
using System.IO;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Jube.Service.Query.QueryBuilder;
using Xunit;

namespace Jube.Test.RuleParser
{
    [Trait("Category", "Unit")]
    public sealed class BuilderOperatorCatalogueSnapshotTests
    {
        public const string CaptureVariable = "JubeOperatorCatalogueCapture";

        public static string Serialise()
        {
            var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };

            return JsonSerializer.Serialize(QueryBuilderService.All, options).Replace("\r\n", "\n") + "\n";
        }

        public static string VueTestsDirectory()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Jube.sln")))
            {
                directory = directory.Parent;
            }

            var root = directory?.FullName ??
                       throw new InvalidOperationException("The repository root was not found.");

            return Path.Combine(root, "Jube.App", "Vue", "src", "ruleBuilder", "__tests__");
        }

        [Fact]
        public void TheOperatorCatalogueTheBrowserTestsUseEqualsTheOneTheServerSends()
        {
            var path = Path.Combine(VueTestsDirectory(), "operatorCatalogue.snapshot.json");
            var current = Serialise();

            if (Environment.GetEnvironmentVariable(CaptureVariable) == "1")
            {
                File.WriteAllText(path, current, new UTF8Encoding(false));
            }

            File.Exists(path).Should().BeTrue(path);

            File.ReadAllText(path).Should().Be(current,
                $"{path} must equal the served catalogue; a deliberate change is captured by setting {CaptureVariable}=1 while running this test");
        }
    }
}
