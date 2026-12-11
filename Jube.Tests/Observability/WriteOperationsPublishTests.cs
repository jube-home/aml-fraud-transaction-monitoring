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

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;

namespace Jube.Test.Observability
{
    [Trait("Category", "Unit")]
    public sealed class WriteOperationsPublishTests
    {
        [Fact]
        public void EveryWriteOperationThatMarksAChangeNamesTheEntityItChangedSoItIsPublishedAsync()
        {
            var service = Path.Combine(Security.PenTest.PenTestPaths.RepositoryRoot, "Jube.Service");
            var silent = new List<string>();

            foreach (var file in Directory.EnumerateFiles(service, "*.cs", SearchOption.AllDirectories)
                         .Where(w => !w.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")))
            {
                var text = File.ReadAllText(file);
                var starts = Regex.Matches(text, """\[ServiceOperation\("([^"]+)",\s*OperationKind\.Write""").ToList();

                for (var i = 0; i < starts.Count; i++)
                {
                    var end = i + 1 < starts.Count ? starts[i + 1].Index : text.Length;
                    var body = text[starts[i].Index..end];

                    if (Regex.IsMatch(body, @"\.(Created|Updated|Deleted)\(\)") && !body.Contains(".Entity("))
                    {
                        silent.Add($"{Path.GetFileName(file)}: {starts[i].Groups[1].Value}");
                    }
                }
            }

            silent.Should().BeEmpty(
                "a write that marks Created, Updated or Deleted but never calls Entity publishes no change, so no open page refreshes");
        }
    }
}
