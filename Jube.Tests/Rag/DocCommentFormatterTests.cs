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

using System.Linq;
using FluentAssertions;
using Jube.Rag.Code;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace Jube.Test.Rag
{
    [Trait("Category", "Unit")]
    public sealed class DocCommentFormatterTests
    {
        private static string? ExtractFromMethod(string sourceWithDocComment)
        {
            var tree = CSharpSyntaxTree.ParseText(sourceWithDocComment,
                new CSharpParseOptions(documentationMode: Microsoft.CodeAnalysis.DocumentationMode.Parse));
            var method = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().First();
            return DocCommentFormatter.Extract(method.GetLeadingTrivia());
        }

        [Fact]
        public void MethodWithNoDocCommentReturnsNull()
        {
            const string source = """
                                  public class Foo
                                  {
                                      public void Bar() { }
                                  }
                                  """;

            ExtractFromMethod(source).Should().BeNull();
        }

        [Fact]
        public void SimpleSummaryIsExtracted()
        {
            const string source = """
                                  public class Foo
                                  {
                                      /// <summary>Does the thing.</summary>
                                      public void Bar() { }
                                  }
                                  """;

            ExtractFromMethod(source).Should().Be("Summary: Does the thing.");
        }

        [Fact]
        public void MultiLineSummaryIsJoinedIntoOneLine()
        {
            const string source = """
                                  public class Foo
                                  {
                                      /// <summary>
                                      /// Does the thing,
                                      /// across several lines.
                                      /// </summary>
                                      public void Bar() { }
                                  }
                                  """;

            ExtractFromMethod(source).Should().Be("Summary: Does the thing, across several lines.");
        }

        [Fact]
        public void ParamTagsAreExtractedWithTheirName()
        {
            const string source = """
                                  public class Foo
                                  {
                                      /// <summary>Does the thing.</summary>
                                      /// <param name="value">The value to use.</param>
                                      public void Bar(int value) { }
                                  }
                                  """;

            ExtractFromMethod(source).Should().Contain("Param value: The value to use.");
        }

        [Fact]
        public void TypeParamTagsAreExtractedWithTheirName()
        {
            const string source = """
                                  public class Foo
                                  {
                                      /// <summary>Identity.</summary>
                                      /// <typeparam name="T">The type.</typeparam>
                                      public T Bar<T>(T value) => value;
                                  }
                                  """;

            ExtractFromMethod(source).Should().Contain("Type Param T: The type.");
        }

        [Fact]
        public void ReturnsTagIsExtracted()
        {
            const string source = """
                                  public class Foo
                                  {
                                      /// <summary>Gets something.</summary>
                                      /// <returns>The something.</returns>
                                      public int Bar() => 1;
                                  }
                                  """;

            ExtractFromMethod(source).Should().Contain("Returns: The something.");
        }

        [Fact]
        public void ExceptionTagIsExtractedWithItsCref()
        {
            const string source = """
                                  public class Foo
                                  {
                                      /// <summary>Might fail.</summary>
                                      /// <exception cref="System.InvalidOperationException">When it fails.</exception>
                                      public void Bar() { }
                                  }
                                  """;

            ExtractFromMethod(source).Should().Contain("Throws System.InvalidOperationException: When it fails.");
        }

        [Fact]
        public void SeeCrefInsideTextIsInlinedRatherThanLeftAsARawTag()
        {
            const string source = """
                                  public class Foo
                                  {
                                      /// <summary>See <see cref="Other"/> for details.</summary>
                                      public void Bar() { }
                                  }
                                  """;

            ExtractFromMethod(source).Should().Be("Summary: See Other for details.");
        }

        [Fact]
        public void HtmlEntitiesAreDecoded()
        {
            const string source = """
                                  public class Foo
                                  {
                                      /// <summary>A &lt;generic&gt; type comparison.</summary>
                                      public void Bar() { }
                                  }
                                  """;

            ExtractFromMethod(source).Should().Be("Summary: A <generic> type comparison.");
        }

        [Fact]
        public void JavadocStyleBlockCommentsAreHandled()
        {
            const string source = """
                                  public class Foo
                                  {
                                      /**
                                       * <summary>Javadoc style.</summary>
                                       */
                                      public void Bar() { }
                                  }
                                  """;

            ExtractFromMethod(source).Should().Be("Summary: Javadoc style.");
        }

        [Fact]
        public void EmptyDocCommentReturnsNull()
        {
            const string source = """
                                  public class Foo
                                  {
                                      ///
                                      public void Bar() { }
                                  }
                                  """;

            ExtractFromMethod(source).Should().BeNull();
        }

        [Fact]
        public void UnrecognizedContentFallsBackToCleanedRawTextInsteadOfDroppingIt()
        {
            const string source = """
                                  public class Foo
                                  {
                                      /// Just plain prose, no recognized XML doc tags at all.
                                      public void Bar() { }
                                  }
                                  """;

            ExtractFromMethod(source).Should().Be("Just plain prose, no recognized XML doc tags at all.");
        }
    }
}