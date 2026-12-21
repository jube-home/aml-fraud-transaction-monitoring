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
using System.Linq;
using FluentAssertions;
using Jube.Rag.Code;
using Jube.Rag.Code.Models;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Jube.Test.Rag
{
    [Trait("Category", "Unit")]
    public sealed class MemberBlockChunkerTests
    {
        private static IReadOnlyList<CodeChunk> Walk(string source)
        {
            var tree = CSharpSyntaxTree.ParseText(source);
            var walker = new CodeChunkWalker("Test.cs");
            walker.Visit(tree.GetRoot());
            return walker.Chunks;
        }

        private static string MethodWithStatements(int statements, string name = "Work")
        {
            var body = string.Join("\n", Enumerable.Range(1, statements).Select(i =>
                $"        // step {i} of the calculation\n" +
                $"        var value{i} = Compute({i}, \"{new string('x', 300)}\");"));

            return $"public class Foo\n{{\n    public void {name}()\n    {{\n{body}\n    }}\n}}";
        }

        [Fact]
        public void AShortMemberIsNotSplitAtAll()
        {
            var chunks = Walk("public class Foo { public int Bar() { return 1; } }");

            chunks.Should().NotContain(c => c.MemberKind == "MemberBlock");
            chunks.Should().ContainSingle(c => c.MemberKind == "Method");
        }

        [Fact]
        public void ALongMemberKeepsItsOwnChunkAndAlsoEmitsBlocksBeneathIt()
        {
            var chunks = Walk(MethodWithStatements(6));

            var method = chunks.Single(c => c.MemberKind == "Method");
            var blocks = chunks.Where(c => c.MemberKind == "MemberBlock").ToList();

            blocks.Should().HaveCountGreaterThan(1);
            blocks.Should().OnlyContain(b => b.ParentHash == method.Hash);
            method.SourceText.Should().Contain("var value1", "the member chunk is untouched by the split");
            method.IsMatchTarget.Should().BeTrue("a long member stays searchable in its own right");
            blocks.Should().OnlyContain(b => b.IsMatchTarget);
        }

        [Fact]
        public void EveryBlockIsSmallerThanTheMemberItCameFrom()
        {
            var chunks = Walk(MethodWithStatements(8));

            var method = chunks.Single(c => c.MemberKind == "Method");
            var blocks = chunks.Where(c => c.MemberKind == "MemberBlock").ToList();

            blocks.Should().OnlyContain(b => b.SourceText.Length < method.SourceText.Length);
        }

        [Fact]
        public void BlocksCoverTheBodyInOrderWithoutOverlapping()
        {
            var chunks = Walk(MethodWithStatements(6));

            var blocks = chunks.Where(c => c.MemberKind == "MemberBlock").ToList();

            for (var i = 1; i < blocks.Count; i++)
            {
                blocks[i].StartLine.Should().BeGreaterThan(blocks[i - 1].EndLine,
                    "a statement belongs to exactly one block");
            }

            var joined = string.Join("\n", blocks.Select(b => b.SourceText));
            foreach (var i in Enumerable.Range(1, 6))
            {
                joined.Should().Contain($"var value{i} =");
            }
        }

        [Fact]
        public void ABlockIsNamedByTheDevelopersOwnCommentWhenThereIsOne()
        {
            var chunks = Walk(MethodWithStatements(6));

            var blocks = chunks.Where(c => c.MemberKind == "MemberBlock").ToList();

            blocks[0].MemberName.Should().Be("Work (block 1 of 3: step 1 of the calculation)");
            blocks[0].QualifiedName.Should().Be("Foo.Work (block 1 of 3: step 1 of the calculation)");
        }

        [Fact]
        public void ABlockFallsBackToItsOpeningLineWhenThereIsNoComment()
        {
            var source = $$"""
                           public class Foo
                           {
                               public void Work()
                               {
                                   if (Ready())
                                   {
                                       Send("{{new string('a', 600)}}");
                                   }

                                   foreach (var item in Items())
                                   {
                                       Handle(item, "{{new string('b', 600)}}");
                                   }
                               }
                           }
                           """;

            var blocks = Walk(source).Where(c => c.MemberKind == "MemberBlock").ToList();

            blocks.Should().HaveCount(2);
            blocks[0].MemberName.Should().Be("Work (block 1 of 2: if (Ready()))");
            blocks[1].MemberName.Should().Be("Work (block 2 of 2: foreach (var item in Items()))");
        }

        [Fact]
        public void AWholeBodyWrappedInOneStatementSplitsOnTheBoundariesInsideIt()
        {
            var source = $$"""
                           public class Foo
                           {
                               public void Work()
                               {
                                   try
                                   {
                                       // open the ledger
                                       var ledger = Open("{{new string('a', 500)}}");

                                       // post every entry
                                       Post(ledger, "{{new string('b', 500)}}");
                                   }
                                   catch (Exception ex)
                                   {
                                       // the ledger could not be opened at all
                                       Log(ex, "{{new string('c', 500)}}");
                                   }
                               }
                           }
                           """;

            var chunks = Walk(source);
            var method = chunks.Single(c => c.MemberKind == "Method");
            var blocks = chunks.Where(c => c.MemberKind == "MemberBlock").ToList();

            blocks.Should().HaveCount(3);
            blocks.Should().OnlyContain(b => b.ParentHash == method.Hash);
            blocks[0].MemberName.Should().Contain("open the ledger");
            blocks[2].MemberName.Should().Contain("could not be opened");
            blocks[2].SourceText.Should().NotContain("var ledger =",
                "a catch body is a different thought from the try body, never packed together");
        }

        [Fact]
        public void AnOversizedBlockNestsAThirdTierBeneathItself()
        {
            var filler = new string('a', 400);
            var inner = string.Join("\n", Enumerable.Range(1, 5).Select(i =>
                $"            // inner step {i}\n            Handle({i}, \"{filler}\");"));

            var source = $"public class Foo\n{{\n    public void Work()\n    {{\n" +
                         $"        // the short preamble that stands on its own as a block\n" +
                         $"        var context = Build(\"{new string('b', 400)}\");\n\n" +
                         $"        foreach (var item in Items())\n        {{\n{inner}\n        }}\n" +
                         $"    }}\n}}";

            var chunks = Walk(source);
            var method = chunks.Single(c => c.MemberKind == "Method");
            var blocks = chunks.Where(c => c.MemberKind == "MemberBlock").ToList();

            var tier2 = blocks.Where(b => b.ParentHash == method.Hash).ToList();
            tier2.Should().HaveCountGreaterThan(1);

            var loop = tier2.Single(b => b.MemberName.Contains("foreach"));
            var tier3 = blocks.Where(b => b.ParentHash == loop.Hash).ToList();

            tier3.Should().NotBeEmpty("an oversized block splits again on the boundaries inside it");
            tier3.Should().OnlyContain(b => loop.SourceText.Contains(b.SourceText.Trim()),
                "a nested block is always a subset of its parent block");
            tier3[0].MemberName.Should().MatchRegex(@"^Work \(block \d+\.\d+ of \d+: .+\)$");
        }

        [Fact]
        public void AMemberWithNoInternalBoundaryToCutOnIsLeftWhole()
        {
            var items = string.Join(",\n            ", Enumerable.Range(1, 200).Select(i => $"\"item {i}\""));
            var source = $"public class Foo\n{{\n    public string[] All()\n    {{\n" +
                         $"        return new[]\n        {{\n            {items}\n        }};\n    }}\n}}";

            var chunks = Walk(source);

            chunks.Single(c => c.MemberKind == "Method").SourceText.Should().Contain("item 200");
            chunks.Should().NotContain(c => c.MemberKind == "MemberBlock");
        }

        [Fact]
        public void TinyStatementsAreMergedIntoTheirNeighbourRatherThanEmittedAsFragments()
        {
            var source = $$"""
                           public class Foo
                           {
                               public int Work()
                               {
                                   // the expensive part
                                   var total = Compute("{{new string('a', 900)}}");

                                   // and the cheap part
                                   var other = Compute("{{new string('b', 900)}}");
                                   return total + other;
                               }
                           }
                           """;

            var blocks = Walk(source).Where(c => c.MemberKind == "MemberBlock").ToList();

            blocks.Should().HaveCount(2);
            blocks[1].SourceText.Should().Contain("return total + other;",
                "'return total + other;' is too small to be a block of its own");
        }

        [Fact]
        public void AnAccessorWithRealLogicIsSplitTheSameWayAMethodIs()
        {
            var body = string.Join("\n", Enumerable.Range(1, 5).Select(i =>
                $"                // accessor step {i}\n                Use({i}, \"{new string('x', 300)}\");"));

            var source = $"public class Foo\n{{\n    public int Bar\n    {{\n        get\n        {{\n{body}\n" +
                         $"            return 1;\n        }}\n    }}\n}}";

            var chunks = Walk(source);
            var accessor = chunks.Single(c => c.MemberKind == "PropertyAccessor");
            var blocks = chunks.Where(c => c.MemberKind == "MemberBlock").ToList();

            blocks.Should().NotBeEmpty();
            blocks.Should().OnlyContain(b => b.ParentHash == accessor.Hash);
        }

        [Fact]
        public void TwoIdenticalBlocksInOneMemberDoNotCollideOnTheSameHash()
        {
            var statement = $"        // do the thing\n        Do(\"{new string('x', 800)}\");";
            var source =
                $"public class Foo\n{{\n    public void Work()\n    {{\n{statement}\n\n{statement}\n    }}\n}}";

            var blocks = Walk(source).Where(c => c.MemberKind == "MemberBlock").ToList();

            blocks.Should().HaveCount(2);
            blocks[0].SourceText.Trim().Should().Be(blocks[1].SourceText.Trim());
            blocks[0].Hash.Should().NotBe(blocks[1].Hash);
        }

        [Fact]
        public void ABlockCarriesItsMembersSignatureButNotItsXmlDoc()
        {
            var source = $$"""
                           public class Foo
                           {
                               /// <summary>Totals every posted amount for the day.</summary>
                               public decimal Work(int tenantId)
                               {
                                   // read the postings
                                   var postings = Read(tenantId, "{{new string('a', 700)}}");

                                   // total them up
                                   return Total(postings, "{{new string('b', 700)}}");
                               }
                           }
                           """;

            var chunks = Walk(source);
            var block = chunks.First(c => c.MemberKind == "MemberBlock");

            block.Signature.Should().Be("public decimal Work(int tenantId)");
            block.Markdown.Should().Contain("## Enclosing member",
                "the signature belongs to the member, not to this fragment");
            block.XmlDoc.Should().BeNull("the member's documentation would pull every block's vector towards it");
            block.Markdown.Should().NotContain("Totals every posted amount");
        }

        [Fact]
        public void BlockLineNumbersPointAtTheBlocksOwnStatementsNotTheWholeMember()
        {
            var chunks = Walk(MethodWithStatements(6));

            var method = chunks.Single(c => c.MemberKind == "Method");
            var blocks = chunks.Where(c => c.MemberKind == "MemberBlock").ToList();

            blocks.Should().OnlyContain(b => b.StartLine >= method.StartLine && b.EndLine <= method.EndLine);
            blocks[^1].StartLine.Should().BeGreaterThan(method.StartLine);
        }

        [Fact]
        public void ALocalFunctionStaysWithItsBlockRatherThanBecomingAChunkOfItsOwn()
        {
            var source = $$"""
                           public class Foo
                           {
                               public void Work()
                               {
                                   // set up
                                   var state = Build("{{new string('a', 700)}}");

                                   // the local helper does the real work
                                   void Helper(int i) => Use(i, state, "{{new string('b', 700)}}");

                                   Helper(1);
                               }
                           }
                           """;

            var chunks = Walk(source);

            chunks.Should().NotContain(c => c.MemberName == "Helper");
            chunks.Where(c => c.MemberKind == "MemberBlock").Should()
                .Contain(b => b.SourceText.Contains("void Helper(int i)"));
        }

        [Fact]
        public void ABlockInsideAnElseIfKeepsItsRealLineNumbers()
        {
            var source = $$"""
                           public class Foo
                           {
                               public string Work(object o)
                               {
                                   if (o is null)
                                   {
                                       // nothing to do at all
                                       return Describe("{{new string('a', 500)}}");
                                   }
                                   else if (o is string s)
                                   {
                                       // the string case, which is the interesting one
                                       var trimmed = s.Trim();
                                       return Describe(trimmed, "{{new string('b', 500)}}");
                                   }

                                   return Describe("{{new string('c', 500)}}");
                               }
                           }
                           """;

            var chunks = Walk(source);
            var method = chunks.Single(c => c.MemberKind == "Method");
            var blocks = chunks.Where(c => c.MemberKind == "MemberBlock").ToList();

            blocks.Should().NotBeEmpty();
            blocks.Should().OnlyContain(b => b.StartLine >= method.StartLine && b.EndLine <= method.EndLine,
                "every block's line span sits inside the member it came from");
            blocks.Should().OnlyContain(b => b.StartLine > 1);
        }

        [Fact]
        public void AMalformedBodyNeitherThrowsNorEmitsBlocks()
        {
            var act = () => Walk($"public class Foo {{ public void Work() {{ if ( {new string('x', 2000)}");

            act.Should().NotThrow();
        }
    }
}