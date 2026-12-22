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
    public sealed class CodeChunkWalkerTests
    {
        private static IReadOnlyList<CodeChunk> Walk(string source, string relativePath = "Test.cs")
        {
            var tree = CSharpSyntaxTree.ParseText(source);
            var walker = new CodeChunkWalker(relativePath);
            walker.Visit(tree.GetRoot());
            return walker.Chunks;
        }

        [Fact]
        public void EmptyFileProducesJustTheFileChunk()
        {
            var chunks = Walk("");

            chunks.Should().ContainSingle();
            chunks[0].MemberKind.Should().Be("File");
            chunks[0].ParentHash.Should().BeNull();
        }

        [Fact]
        public void FileWithOnlyUsingsProducesJustTheFileChunk()
        {
            var chunks = Walk("using System;\nusing System.Linq;\n");

            chunks.Should().ContainSingle();
            chunks[0].SourceText.Should().Contain("using System;");
        }

        [Fact]
        public void SimpleClassWithOneMethodProducesFileTypeAndMethodWithCorrectParentLinkage()
        {
            const string source = """
                                  namespace Jube.Case
                                  {
                                      public class Foo
                                      {
                                          public void Bar() { }
                                      }
                                  }
                                  """;

            var chunks = Walk(source);

            var file = chunks.Single(c => c.MemberKind == "File");
            var type = chunks.Single(c => c.MemberKind == "Type");
            var method = chunks.Single(c => c.MemberKind == "Method");

            file.ParentHash.Should().BeNull();
            type.ParentHash.Should().Be(file.Hash);
            method.ParentHash.Should().Be(type.Hash);
            method.Namespace.Should().Be("Jube.Case");
            method.QualifiedName.Should().Be("Jube.Case.Foo.Bar");
        }

        [Fact]
        public void NestedTypesChainParentHashesThroughEachLevel()
        {
            const string source = """
                                  public class Outer
                                  {
                                      public class Inner
                                      {
                                          public void Deep() { }
                                      }
                                  }
                                  """;

            var chunks = Walk(source);

            var outer = chunks.Single(c => c.MemberName == "Outer");
            var inner = chunks.Single(c => c.MemberName == "Inner");
            var method = chunks.Single(c => c.MemberKind == "Method");

            inner.ParentHash.Should().Be(outer.Hash, "a nested type's parent is its enclosing type, not the file");
            method.ParentHash.Should().Be(inner.Hash);
        }

        [Fact]
        public void FileScopedNamespaceIsHandledTheSameAsBlockScoped()
        {
            const string source = """
                                  namespace Jube.Case;

                                  public class Foo
                                  {
                                      public void Bar() { }
                                  }
                                  """;

            var chunks = Walk(source);

            chunks.Single(c => c.MemberKind == "Method").QualifiedName.Should().Be("Jube.Case.Foo.Bar");
        }

        [Fact]
        public void LocalFunctionsAndLambdasStayEmbeddedInTheirParentMethodRatherThanBecomingTheirOwnChunks()
        {
            const string source = """
                                  public class Foo
                                  {
                                      public void Bar()
                                      {
                                          void LocalFunction() { }
                                          var lambda = () => 42;
                                          LocalFunction();
                                      }
                                  }
                                  """;

            var chunks = Walk(source);

            chunks.Should().NotContain(c => c.MemberName == "LocalFunction");
            chunks.Single(c => c.MemberKind == "Method").SourceText.Should().Contain("LocalFunction");
        }

        [Fact]
        public void FieldsDoNotBecomeTheirOwnChunksButAppearInTheTypesMemberList()
        {
            const string source = """
                                  public class Foo
                                  {
                                      private readonly int count;
                                      public void Bar() { }
                                  }
                                  """;

            var chunks = Walk(source);

            chunks.Should().NotContain(c => c.MemberKind == "Field");
            chunks.Single(c => c.MemberKind == "Type").SourceText.Should().Contain("Field:").And.Contain("count");
        }

        [Fact]
        public void AutoPropertyBecomesOneChunkForTheWholeDeclaration()
        {
            const string source = """
                                  public class Foo
                                  {
                                      public int Count { get; set; }
                                  }
                                  """;

            var chunks = Walk(source);

            chunks.Should().ContainSingle(c => c.MemberKind == "Property");
            chunks.Should().NotContain(c => c.MemberKind == "PropertyAccessor");
        }

        [Fact]
        public void PropertyWithRealAccessorLogicSplitsOnePerImplementedAccessor()
        {
            const string source = """
                                  public class Foo
                                  {
                                      private int backing;
                                      public int Count
                                      {
                                          get => backing;
                                          set => backing = value;
                                      }
                                  }
                                  """;

            var chunks = Walk(source);

            chunks.Should().NotContain(c => c.MemberKind == "Property");
            chunks.Count(c => c.MemberKind == "PropertyAccessor").Should().Be(2);
            chunks.Should().Contain(c => c.MemberKind == "PropertyAccessor" && c.MemberName == "Count.get");
            chunks.Should().Contain(c => c.MemberKind == "PropertyAccessor" && c.MemberName == "Count.set");
        }

        [Fact]
        public void PropertyWithOnlyAGetterAndARealSetterSplitsBothAccessorsNotJustTheImplementedOne()
        {
            const string source = """
                                  public class Foo
                                  {
                                      private int backing;
                                      public int Count
                                      {
                                          get { return backing; }
                                          set { backing = value; }
                                      }
                                  }
                                  """;

            var chunks = Walk(source);

            chunks.Count(c => c.MemberKind == "PropertyAccessor").Should().Be(2);
        }

        [Fact]
        public void InterfaceOnlyPropertyContractBecomesOneChunkNotSplitIntoAccessors()
        {
            const string source = """
                                  public interface IFoo
                                  {
                                      int Count { get; set; }
                                  }
                                  """;

            var chunks = Walk(source);

            chunks.Should().ContainSingle(c => c.MemberKind == "Property");
        }

        [Fact]
        public void IndexerFollowsTheSameSplitRuleAsProperties()
        {
            const string source = """
                                  public class Foo
                                  {
                                      public int this[int i]
                                      {
                                          get => i;
                                          set { }
                                      }
                                  }
                                  """;

            var chunks = Walk(source);

            chunks.Count(c => c.MemberKind == "IndexerAccessor").Should().Be(2);
        }

        [Fact]
        public void FieldStyleEventProducesOneChunkPerDeclaredName()
        {
            const string source = """
                                  public class Foo
                                  {
                                      public event System.EventHandler First, Second;
                                  }
                                  """;

            var chunks = Walk(source);

            chunks.Count(c => c.MemberKind == "Event").Should().Be(2);
            chunks.Should().Contain(c => c.MemberName == "First");
            chunks.Should().Contain(c => c.MemberName == "Second");
        }

        [Fact]
        public void AccessorStyleEventWithRealLogicSplitsIntoAddAndRemove()
        {
            const string source = """
                                  public class Foo
                                  {
                                      public event System.EventHandler Changed
                                      {
                                          add { }
                                          remove { }
                                      }
                                  }
                                  """;

            var chunks = Walk(source);

            chunks.Count(c => c.MemberKind == "EventAccessor").Should().Be(2);
        }

        [Fact]
        public void ConstructorAndDestructorAreCapturedAsDistinctKinds()
        {
            const string source = """
                                  public class Foo
                                  {
                                      public Foo() { }
                                      ~Foo() { }
                                  }
                                  """;

            var chunks = Walk(source);

            chunks.Should().ContainSingle(c => c.MemberKind == "Constructor");
            chunks.Should().ContainSingle(c => c.MemberKind == "Destructor" && c.MemberName == "~Foo");
        }

        [Fact]
        public void OperatorOverloadsAndConversionOperatorsAreCaptured()
        {
            const string source = """
                                  public class Foo
                                  {
                                      public static Foo operator +(Foo a, Foo b) => a;
                                      public static implicit operator int(Foo f) => 0;
                                  }
                                  """;

            var chunks = Walk(source);

            chunks.Should().ContainSingle(c => c.MemberKind == "Operator");
            chunks.Should().ContainSingle(c => c.MemberKind == "ConversionOperator");
        }

        [Fact]
        public void ExplicitInterfaceImplementationIncludesTheInterfaceNameInTheMember()
        {
            const string source = """
                                  public interface IFoo
                                  {
                                      void Bar();
                                  }

                                  public class Foo : IFoo
                                  {
                                      void IFoo.Bar() { }
                                  }
                                  """;

            var chunks = Walk(source);

            chunks.Should().Contain(c => c.MemberKind == "Method" && c.MemberName == "IFoo.Bar");
        }

        [Fact]
        public void RecordAndRecordStructAreDistinguished()
        {
            const string source = """
                                  public record Foo(int X);
                                  public record struct Bar(int X);
                                  """;

            var chunks = Walk(source);

            var types = chunks.Where(c => c.MemberKind == "Type").ToList();
            types.Should().Contain(c => c.MemberName == "Foo");
            types.Should().Contain(c => c.MemberName == "Bar");
        }

        [Fact]
        public void EnumDoesNotDescendIntoItsValuesAsSeparateChunks()
        {
            const string source = """
                                  public enum Color
                                  {
                                      Red,
                                      Green,
                                      Blue
                                  }
                                  """;

            var chunks = Walk(source);

            chunks.Should().HaveCount(2, "the File chunk plus the enum's own Type chunk — no per-value chunks");
            var enumChunk = chunks.Single(c => c.MemberKind == "Type");
            enumChunk.SourceText.Should().Contain("Red").And.Contain("Green").And.Contain("Blue");
        }

        [Fact]
        public void GenericMethodIncludesTypeParametersInItsName()
        {
            const string source = """
                                  public class Foo
                                  {
                                      public T Identity<T>(T value) => value;
                                  }
                                  """;

            var chunks = Walk(source);

            chunks.Should().ContainSingle(c => c.MemberKind == "Method" && c.MemberName == "Identity<T>");
        }

        [Fact]
        public void TopLevelTypesAreListedInTheFileChunksSummary()
        {
            const string source = """
                                  public class Foo { }
                                  public interface IBar { }
                                  public enum Baz { A }
                                  """;

            var chunks = Walk(source);

            var file = chunks.Single(c => c.MemberKind == "File");
            file.SourceText.Should().Contain("Class: Foo").And.Contain("Interface: IBar").And.Contain("Enum: Baz");
        }

        [Fact]
        public void MalformedSourceDoesNotThrowAndStillProducesAFileChunk()
        {
            const string source = "public class Foo { public void Bar( { ";

            var act = () => Walk(source);

            act.Should().NotThrow();
            act().Should().Contain(c => c.MemberKind == "File");
        }
    }
}