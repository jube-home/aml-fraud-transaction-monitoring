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

using System.Text.RegularExpressions;
using System.Text;
using Jube.Rag.Chunking;
using Jube.Rag.Code.Models;
using Jube.Rag.Links;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Microsoft.CodeAnalysis;

namespace Jube.Rag.Code
{
    internal sealed partial class CodeChunkWalker(string relativePath, SourceLinks? links = null) : CSharpSyntaxWalker
    {
        private readonly string? sourceUrl = (links ?? SourceLinks.None).ForCode(relativePath);

        private readonly List<string> namespaceParts = [];

        private readonly List<TypeContext> typeStack = [];

        private readonly List<string> typeHashStack = [];

        private readonly List<CodeChunk> chunks = [];

        private string fileHash = "";

        public IReadOnlyList<CodeChunk> Chunks => chunks;

        public override void VisitCompilationUnit(CompilationUnitSyntax node)
        {
            var usings = node.Usings.Select(u => Normalize(u.ToString())).Where(u => u.Length > 0).ToList();
            var topLevelTypes = TopLevelTypes(node).ToList();

            var body = new StringBuilder();
            if (usings.Count > 0)
            {
                body.AppendLine("Using directives:");
                foreach (var u in usings)
                {
                    body.AppendLine($"- {u}");
                }

                body.AppendLine();
            }

            if (topLevelTypes.Count > 0)
            {
                body.AppendLine("Types declared in this file:");
                foreach (var t in topLevelTypes)
                {
                    body.AppendLine($"- {DescribeTopLevelType(t)}");
                }
            }

            var lineSpan = node.GetLocation().GetLineSpan();
            fileHash = CreateChunk(
                namespaceValue: "", typeChain: [], kind: "File", name: Path.GetFileName(relativePath),
                signature: "", attributeLists: [], modifiers: "", xmlDoc: null,
                sourceText: body.ToString(), startLine: 1, endLine: lineSpan.EndLinePosition.Line + 1,
                parentHash: null);

            base.VisitCompilationUnit(node);
        }

        public override void VisitNamespaceDeclaration(NamespaceDeclarationSyntax node)
        {
            namespaceParts.Add(node.Name.ToString());
            base.VisitNamespaceDeclaration(node);
            namespaceParts.RemoveAt(namespaceParts.Count - 1);
        }

        public override void VisitFileScopedNamespaceDeclaration(FileScopedNamespaceDeclarationSyntax node)
        {
            namespaceParts.Add(node.Name.ToString());
            base.VisitFileScopedNamespaceDeclaration(node);
            namespaceParts.RemoveAt(namespaceParts.Count - 1);
        }

        public override void VisitClassDeclaration(ClassDeclarationSyntax node)
        {
            PushType(node, "class");
            base.VisitClassDeclaration(node);
            PopType();
        }

        public override void VisitStructDeclaration(StructDeclarationSyntax node)
        {
            PushType(node, "struct");
            base.VisitStructDeclaration(node);
            PopType();
        }

        public override void VisitInterfaceDeclaration(InterfaceDeclarationSyntax node)
        {
            PushType(node, "interface");
            base.VisitInterfaceDeclaration(node);
            PopType();
        }

        public override void VisitRecordDeclaration(RecordDeclarationSyntax node)
        {
            var kind = node.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) ? "record struct" : "record";
            PushType(node, kind);
            base.VisitRecordDeclaration(node);
            PopType();
        }

        public override void VisitEnumDeclaration(EnumDeclarationSyntax node)
        {
            var parentHash = typeHashStack.Count > 0 ? typeHashStack[^1] : fileHash;
            var baseList = node.BaseList is { Types.Count: > 0 } bl
                ? string.Join(", ", bl.Types.Select(t => t.ToString()))
                : null;
            var signature = Normalize($"{node.Modifiers} enum {node.Identifier}" +
                                      (baseList is null ? "" : $" : {baseList}"));

            var body = new StringBuilder();
            if (node.Members.Count > 0)
            {
                body.AppendLine("Values:");
                foreach (var m in node.Members)
                {
                    body.AppendLine($"- {m.Identifier}" + (m.EqualsValue is { } ev ? $" = {ev.Value}" : ""));
                }

                body.AppendLine();
            }

            body.AppendLine(ExtractSource(node));

            var lineSpan = node.GetLocation().GetLineSpan();
            CreateChunk(
                string.Join(".", namespaceParts), [.. typeStack], "Type", node.Identifier.ValueText, signature,
                node.AttributeLists, node.Modifiers.ToString(), DocCommentFormatter.Extract(node.GetLeadingTrivia()),
                body.ToString(), lineSpan.StartLinePosition.Line + 1, lineSpan.EndLinePosition.Line + 1, parentHash);
        }

        public override void VisitMethodDeclaration(MethodDeclarationSyntax node)
        {
            var name = ExplicitPrefix(node.ExplicitInterfaceSpecifier) + node.Identifier.ValueText +
                       (node.TypeParameterList?.ToString() ?? "");
            var signature = Normalize(
                $"{node.Modifiers} {node.ReturnType} {name}{node.ParameterList} " +
                string.Join(" ", node.ConstraintClauses.Select(c => c.ToString())));

            AddMemberChunk(node, "Method", name, signature, node.AttributeLists, node.Modifiers.ToString());
        }

        public override void VisitConstructorDeclaration(ConstructorDeclarationSyntax node)
        {
            var name = node.Identifier.ValueText;
            var initializer = node.Initializer is { } init ? $" {init}" : "";
            var signature = Normalize($"{node.Modifiers} {name}{node.ParameterList}{initializer}");

            AddMemberChunk(node, "Constructor", name, signature, node.AttributeLists, node.Modifiers.ToString());
        }

        public override void VisitDestructorDeclaration(DestructorDeclarationSyntax node)
        {
            var name = "~" + node.Identifier.ValueText;
            var signature = Normalize($"{node.Modifiers}{name}{node.ParameterList}");

            AddMemberChunk(node, "Destructor", name, signature, node.AttributeLists, node.Modifiers.ToString());
        }

        public override void VisitOperatorDeclaration(OperatorDeclarationSyntax node)
        {
            var name = $"operator {node.OperatorToken.Text}";
            var signature = Normalize($"{node.Modifiers} {node.ReturnType} {name}{node.ParameterList}");

            AddMemberChunk(node, "Operator", name, signature, node.AttributeLists, node.Modifiers.ToString());
        }

        public override void VisitConversionOperatorDeclaration(ConversionOperatorDeclarationSyntax node)
        {
            var name = $"{node.ImplicitOrExplicitKeyword.Text} operator {node.Type}";
            var signature = Normalize($"{node.Modifiers} {name}{node.ParameterList}");

            AddMemberChunk(node, "ConversionOperator", name, signature, node.AttributeLists, node.Modifiers.ToString());
        }

        public override void VisitPropertyDeclaration(PropertyDeclarationSyntax node)
        {
            var name = ExplicitPrefix(node.ExplicitInterfaceSpecifier) + node.Identifier.ValueText;
            VisitPropertyLike(node, name, node.ExpressionBody, "Property", "PropertyAccessor");
        }

        public override void VisitIndexerDeclaration(IndexerDeclarationSyntax node)
        {
            var name = ExplicitPrefix(node.ExplicitInterfaceSpecifier) + $"this{node.ParameterList}";
            VisitPropertyLike(node, name, node.ExpressionBody, "Indexer", "IndexerAccessor");
        }

        public override void VisitEventDeclaration(EventDeclarationSyntax node)
        {
            var name = ExplicitPrefix(node.ExplicitInterfaceSpecifier) + node.Identifier.ValueText;
            VisitPropertyLike(node, name, expressionBody: null, "Event", "EventAccessor");
        }

        public override void VisitEventFieldDeclaration(EventFieldDeclarationSyntax node)
        {
            var typeText = node.Declaration.Type.ToString();
            foreach (var variable in node.Declaration.Variables)
            {
                var name = variable.Identifier.ValueText;
                var signature = Normalize($"{node.Modifiers} event {typeText} {name};");
                AddMemberChunk(node, "Event", name, signature, node.AttributeLists, node.Modifiers.ToString());
            }
        }

        private void VisitPropertyLike(
            BasePropertyDeclarationSyntax node,
            string ownerName,
            ArrowExpressionClauseSyntax? expressionBody,
            string wholeKind,
            string accessorKind)
        {
            var typeText = node.Type.ToString();

            if (expressionBody is not null)
            {
                var signature = Normalize($"{node.Modifiers} {typeText} {ownerName} {expressionBody}");
                AddMemberChunk(node, wholeKind, ownerName, signature, node.AttributeLists, node.Modifiers.ToString());
                return;
            }

            if (node.AccessorList is null)
            {
                return;
            }

            var accessors = node.AccessorList.Accessors;
            var anyImplemented = accessors.Any(a => a.Body is not null || a.ExpressionBody is not null);

            if (!anyImplemented)
            {
                var signature = Normalize($"{node.Modifiers} {typeText} {ownerName} {node.AccessorList}");
                AddMemberChunk(node, wholeKind, ownerName, signature, node.AttributeLists, node.Modifiers.ToString());
                return;
            }

            foreach (var accessor in accessors)
            {
                AddAccessorIfImplemented(accessor, accessorKind, ownerName, node.Modifiers, typeText,
                    node.AttributeLists);
            }
        }

        private void AddAccessorIfImplemented(
            AccessorDeclarationSyntax accessor, string kind, string ownerName, SyntaxTokenList ownerModifiers,
            string ownerType, SyntaxList<AttributeListSyntax> ownerAttributeLists)
        {
            if (accessor.Body is null && accessor.ExpressionBody is null)
            {
                return;
            }

            var name = $"{ownerName}.{accessor.Keyword.Text}";
            var signature = Normalize($"{ownerModifiers} {accessor.Modifiers} {ownerType} {name}()");

            var mergedAttributes = ownerAttributeLists.Concat(accessor.AttributeLists);

            AddMemberChunk(accessor, kind, name, signature, mergedAttributes, ownerModifiers.ToString());
        }

        private void AddMemberChunk(
            SyntaxNode node,
            string kind,
            string name,
            string signature,
            IEnumerable<AttributeListSyntax> attributeLists,
            string modifiers)
        {
            var lineSpan = node.GetLocation().GetLineSpan();
            var parentHash = typeHashStack.Count > 0 ? typeHashStack[^1] : fileHash;

            var memberHash = CreateChunk(
                string.Join(".", namespaceParts), [.. typeStack], kind, name, signature,
                attributeLists, modifiers, DocCommentFormatter.Extract(node.GetLeadingTrivia()),
                ExtractSource(node), lineSpan.StartLinePosition.Line + 1, lineSpan.EndLinePosition.Line + 1,
                parentHash);

            AddBlockChunks(MemberBlockChunker.Split(node), name, signature, modifiers, memberHash, ordinalPrefix: "");
        }

        private void AddBlockChunks(
            IReadOnlyList<MemberBlock> blocks,
            string memberName,
            string memberSignature,
            string memberModifiers,
            string parentHash,
            string ordinalPrefix)
        {
            for (var i = 0; i < blocks.Count; i++)
            {
                var block = blocks[i];

                var ordinal = ordinalPrefix.Length == 0 ? $"{i + 1}" : $"{ordinalPrefix}.{i + 1}";
                var name = $"{memberName} (block {ordinal} of {blocks.Count}: {block.Label})";

                var hash = CreateChunk(
                    string.Join(".", namespaceParts), [.. typeStack], "MemberBlock", name, memberSignature,
                    attributeLists: [], memberModifiers, xmlDoc: null, ExtractSpan(block.First, block.Last),
                    block.First.GetLocation().GetLineSpan().StartLinePosition.Line + 1,
                    block.Last.GetLocation().GetLineSpan().EndLinePosition.Line + 1,
                    parentHash);

                AddBlockChunks(block.Children, memberName, memberSignature, memberModifiers, hash, ordinal);
            }
        }

        private void PushType(TypeDeclarationSyntax node, string kind)
        {
            var baseList = node.BaseList is { Types.Count: > 0 } bl
                ? string.Join(", ", bl.Types.Select(t => t.ToString()))
                : null;

            var parentTypeChain = typeStack.ToList();
            var parentHash = typeHashStack.Count > 0 ? typeHashStack[^1] : fileHash;
            var signature = Normalize(
                $"{node.Modifiers} {kind} {node.Identifier}{node.TypeParameterList}" +
                (baseList is null ? "" : $" : {baseList}"));
            var lineSpan = node.GetLocation().GetLineSpan();

            var hash = CreateChunk(
                string.Join(".", namespaceParts), parentTypeChain, "Type", node.Identifier.ValueText, signature,
                node.AttributeLists, node.Modifiers.ToString(), DocCommentFormatter.Extract(node.GetLeadingTrivia()),
                BuildTypeBody(node), lineSpan.StartLinePosition.Line + 1, lineSpan.EndLinePosition.Line + 1,
                parentHash);

            typeStack.Add(new TypeContext(kind, node.Identifier.ValueText, baseList));
            typeHashStack.Add(hash);
        }

        private void PopType()
        {
            typeStack.RemoveAt(typeStack.Count - 1);
            typeHashStack.RemoveAt(typeHashStack.Count - 1);
        }

        private string CreateChunk(
            string namespaceValue,
            IReadOnlyList<TypeContext> typeChain,
            string kind,
            string name,
            string signature,
            IEnumerable<AttributeListSyntax> attributeLists,
            string modifiers,
            string? xmlDoc,
            string sourceText,
            int startLine,
            int endLine,
            string? parentHash)
        {
            var attributes = attributeLists
                .Select(a => Normalize(a.ToString()))
                .Where(a => a.Length > 0)
                .ToList();

            var draft = new CodeChunk(
                RelativeSourcePath: relativePath,
                Namespace: namespaceValue,
                TypeChain: typeChain,
                MemberKind: kind,
                MemberName: name,
                Signature: signature,
                Modifiers: Normalize(modifiers),
                Attributes: attributes,
                XmlDoc: xmlDoc,
                SourceText: sourceText,
                StartLine: startLine,
                EndLine: endLine,
                ParentHash: parentHash,
                IsMatchTarget: kind is not ("File" or "Type"),
                Hash: "",
                Markdown: "",
                SourceUrl: sourceUrl);

            var markdown = ChunkRenderer.Render(draft);
            var hash = Hashing.Md5Hex(markdown);
            var final = draft with { Hash = hash, Markdown = markdown };
            chunks.Add(final);
            return hash;
        }

        private static string BuildTypeBody(TypeDeclarationSyntax node)
        {
            var toc = node.Members.Select(DescribeMember).Where(d => d is not null).ToList();

            var sb = new StringBuilder();
            if (toc.Count > 0)
            {
                sb.AppendLine("Members:");
                foreach (var d in toc)
                {
                    sb.AppendLine($"- {d}");
                }

                sb.AppendLine();
            }

            sb.AppendLine(ExtractSource(node));
            return sb.ToString();
        }

        private static string? DescribeMember(MemberDeclarationSyntax m) => m switch
        {
            MethodDeclarationSyntax md => $"Method: {md.Identifier}{md.TypeParameterList}{md.ParameterList}",
            ConstructorDeclarationSyntax cd => $"Constructor: {cd.Identifier}{cd.ParameterList}",
            DestructorDeclarationSyntax dd => $"Destructor: ~{dd.Identifier}",
            PropertyDeclarationSyntax pd => $"Property: {pd.Type} {pd.Identifier}",
            IndexerDeclarationSyntax id => $"Indexer: {id.Type} this{id.ParameterList}",
            EventDeclarationSyntax ed => $"Event: {ed.Type} {ed.Identifier}",
            EventFieldDeclarationSyntax efd =>
                $"Event: {efd.Declaration.Type} {string.Join(", ", efd.Declaration.Variables.Select(v => v.Identifier.ValueText))}",
            FieldDeclarationSyntax fd =>
                $"Field: {fd.Declaration.Type} {string.Join(", ", fd.Declaration.Variables.Select(v => v.Identifier.ValueText))}",
            OperatorDeclarationSyntax od => $"Operator: {od.ReturnType} operator {od.OperatorToken}{od.ParameterList}",
            ConversionOperatorDeclarationSyntax cod =>
                $"Conversion Operator: {cod.ImplicitOrExplicitKeyword} operator {cod.Type}{cod.ParameterList}",
            EnumDeclarationSyntax en => $"Nested Enum: {en.Identifier}",
            BaseTypeDeclarationSyntax nested => $"Nested Type: {nested.Identifier}",
            _ => null
        };

        private static IEnumerable<BaseTypeDeclarationSyntax> TopLevelTypes(SyntaxNode node)
        {
            IEnumerable<MemberDeclarationSyntax> members = node switch
            {
                CompilationUnitSyntax cu => cu.Members,
                NamespaceDeclarationSyntax ns => ns.Members,
                FileScopedNamespaceDeclarationSyntax fns => fns.Members,
                _ => []
            };

            foreach (var member in members)
            {
                switch (member)
                {
                    case BaseTypeDeclarationSyntax type:
                        yield return type;

                        break;
                    case NamespaceDeclarationSyntax or FileScopedNamespaceDeclarationSyntax:
                    {
                        foreach (var nested in TopLevelTypes(member))
                        {
                            yield return nested;
                        }

                        break;
                    }
                }
            }
        }

        private static string DescribeTopLevelType(BaseTypeDeclarationSyntax t) => t switch
        {
            RecordDeclarationSyntax r =>
                $"{(r.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) ? "Record Struct" : "Record")}: {r.Identifier}",
            ClassDeclarationSyntax c => $"Class: {c.Identifier}",
            StructDeclarationSyntax s => $"Struct: {s.Identifier}",
            InterfaceDeclarationSyntax i => $"Interface: {i.Identifier}",
            EnumDeclarationSyntax e => $"Enum: {e.Identifier}",
            _ => t.Identifier.ToString()
        };

        private static string ExplicitPrefix(ExplicitInterfaceSpecifierSyntax? specifier) =>
            specifier is null ? "" : specifier.Name + ".";

        private static string Normalize(string text) => Whitespace().Replace(text, " ").Trim();

        private static string ExtractSource(SyntaxNode node) => TrimBlankLines(node.ToFullString());

        private static string ExtractSpan(SyntaxNode first, SyntaxNode last) =>
            TrimBlankLines(first.SyntaxTree.GetText()
                .ToString(TextSpan.FromBounds(first.FullSpan.Start, last.FullSpan.End)));

        private static string TrimBlankLines(string text)
        {
            var lines = text.Replace("\r\n", "\n").Split('\n').ToList();
            while (lines.Count > 0 && lines[0].Trim().Length == 0)
            {
                lines.RemoveAt(0);
            }

            while (lines.Count > 0 && lines[^1].Trim().Length == 0)
            {
                lines.RemoveAt(lines.Count - 1);
            }

            return string.Join("\n", lines);
        }

        [GeneratedRegex(@"\s+")]
        private static partial Regex Whitespace();
    }
}