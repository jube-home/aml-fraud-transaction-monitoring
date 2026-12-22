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
using System.Linq;
using System.Threading;
using FluentAssertions;
using Jube.Schema.Rendering.Models;
using Jube.Schema.Writing;
using Jube.Schema.Writing.Exceptions;
using Xunit;

namespace Jube.Test.Schema.Rendering
{
    [Trait("Category", "Unit")]
    public sealed class SchemaPageWriterTests : IDisposable
    {
        private readonly string root =
            Path.Combine(Path.GetTempPath(), "jube-schema-writer-" + Guid.NewGuid().ToString("N"));

        public SchemaPageWriterTests()
        {
            Directory.CreateDirectory(root);
        }

        public void Dispose()
        {
            Directory.Delete(root, true);
        }

        private static GeneratedPage[] Pages(params string[] tables)
        {
            return
            [
                .. SyntheticPages.Pages([.. tables.Select(t => $"CREATE TABLE \"{t}\" (\"Id\" integer PRIMARY KEY)")])
            ];
        }

        [Fact]
        public void TheFirstRunWritesEveryPageAndTheSecondRunWritesNothing()
        {
            var pages = Pages("A", "B");

            var first = SchemaPageWriter.Write(root, pages, CancellationToken.None);
            var second = SchemaPageWriter.Write(root, pages, CancellationToken.None);

            first.Written.Should().HaveCount(pages.Length);
            second.Written.Should().BeEmpty();
            second.Deleted.Should().BeEmpty();
            second.Unchanged.Should().Be(pages.Length);
            SchemaPageWriter.Stale(root, pages).Should().BeEmpty();
        }

        [Fact]
        public void APageIsRewrittenOnlyWhenItsContentDiffersAndTheOthersKeepTheirTimestamps()
        {
            var pages = Pages("A", "B");

            SchemaPageWriter.Write(root, pages, CancellationToken.None);

            var untouched = Path.Combine(root,
                pages.Single(p => p.Path.EndsWith("/B.md", StringComparison.Ordinal)).Path);
            var stamp = new DateTime(2001, 2, 3, 4, 5, 6, DateTimeKind.Utc);

            File.SetLastWriteTimeUtc(untouched, stamp);

            var changed = pages.Select(p =>
                    p.Path.EndsWith("/A.md", StringComparison.Ordinal) ? p with { Content = p.Content + "more\n" } : p)
                .ToArray();

            var report = SchemaPageWriter.Write(root, changed, CancellationToken.None);

            report.Written.Should().ContainSingle().Which.Should().EndWith("/A.md");
            File.GetLastWriteTimeUtc(untouched).Should().Be(stamp);
        }

        [Fact]
        public void ThePageOfADroppedTableIsDeletedAndSoIsItsEmptyDirectory()
        {
            SchemaPageWriter.Write(root, Pages("A", "Alpha"), CancellationToken.None);

            var remaining = Pages("Alpha");

            var report = SchemaPageWriter.Write(root, remaining, CancellationToken.None);

            report.Deleted.Should().Contain(d => d.EndsWith("/A.md", StringComparison.Ordinal));
            SchemaPageWriter.ExistingPages(root).Should().BeEquivalentTo(remaining.Select(p => p.Path));
        }

        [Fact]
        public void AHandWrittenPageUnderTheSchemaDirectoryIsNeverDeleted()
        {
            var pages = Pages("A");

            SchemaPageWriter.Write(root, pages, CancellationToken.None);

            var hand = Path.Combine(root, "docs", "Schema", "Notes.md");

            File.WriteAllText(hand, "---\ntitle: Notes\n---\nWritten by a person.\n");

            var report = SchemaPageWriter.Write(root, Pages("A"), CancellationToken.None);

            File.Exists(hand).Should().BeTrue();
            report.KeptHandWritten.Should().Equal("docs/Schema/Notes.md");
            report.Deleted.Should().BeEmpty();
            SchemaPageWriter.Stale(root, pages).Should().BeEmpty("a hand-written page is not stale");
        }

        [Fact]
        public void AHandWrittenPageAtAPathTheGeneratorWantsIsNotOverwritten()
        {
            var pages = Pages("A");
            var path = Path.Combine(root, pages[0].Path);

            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "---\ntitle: Mine\n---\nHand written.\n");

            var act = () => SchemaPageWriter.Write(root, pages, CancellationToken.None);

            act.Should().Throw<SchemaPageOwnershipException>().WithMessage("*hand-written*");
            File.ReadAllText(path).Should().Contain("Hand written.");
        }

        [Fact]
        public void TheCheckNamesMissingChangedAndSurplusOwnedPagesAndWritesNothing()
        {
            var pages = Pages("A", "B");

            SchemaPageWriter.Write(root, pages, CancellationToken.None);

            var changed = pages.Select(p =>
                    p.Path.EndsWith("/A.md", StringComparison.Ordinal) ? p with { Content = p.Content + "x" } : p)
                .Where(p => !p.Path.EndsWith("/B.md", StringComparison.Ordinal)).ToArray();

            var before = SchemaPageWriter.ExistingPages(root).Select(p => File.ReadAllText(Path.Combine(root, p)))
                .ToList();

            var stale = SchemaPageWriter.Stale(root, changed);

            stale.Should().Contain(s => s.EndsWith("/A.md", StringComparison.Ordinal));
            stale.Should().Contain(s => s.EndsWith("/B.md", StringComparison.Ordinal));
            SchemaPageWriter.ExistingPages(root).Select(p => File.ReadAllText(Path.Combine(root, p))).Should()
                .Equal(before);
        }

        [Fact]
        public void APageIsWrittenAsUtf8WithNoByteOrderMarkAndLineFeedsOnly()
        {
            var pages = SyntheticPages.Pages("""CREATE TABLE "Ünï" ("Id" integer PRIMARY KEY)""",
                """COMMENT ON TABLE "Ünï" IS 'naïve café'""");

            SchemaPageWriter.Write(root, pages, CancellationToken.None);

            foreach (var page in pages)
            {
                var bytes = File.ReadAllBytes(Path.Combine(root, page.Path));

                bytes.Take(3).Should().NotEqual([0xEF, 0xBB, 0xBF]);
                System.Text.Encoding.UTF8.GetString(bytes).Should().Be(page.Content);
                bytes.Should().NotContain((byte)'\r');
            }
        }
    }
}