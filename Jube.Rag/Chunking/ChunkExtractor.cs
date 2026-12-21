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

using Jube.Rag.Chunking.Models;
using Jube.Rag.Code;
using Jube.Rag.Documents;
using Jube.Rag.Infrastructure;
using Jube.Rag.Links;
using Jube.Rag.Scanning;
using Microsoft.CodeAnalysis.CSharp;

namespace Jube.Rag.Chunking
{
    public static class ChunkExtractor
    {
        private const string SchemaDirectoryName = "Schema";

        public static ChunkExtraction Extract(string rootDirectory, ChunkingOptions options,
            CancellationToken cancellationToken)
        {
            var files = SourceFileScanner.FindSourceFiles(rootDirectory, options, cancellationToken);
            var links = options.Links;

            var perFile =
                new (List<RenderedChunk> Chunks, string? Warning, string? NulWarning, bool Skipped)[files.Count];

            Parallel.For(0, files.Count,
                new ParallelOptions
                    { CancellationToken = cancellationToken, MaxDegreeOfParallelism = options.MaxParallelism },
                index => perFile[index] = ExtractFile(rootDirectory, files[index], links, options));

            var chunks = new List<RenderedChunk>();
            var warnings = new List<string>();
            var skipped = 0;

            foreach (var (fileChunks, warning, nulWarning, wasSkipped) in perFile)
            {
                if (warning is not null)
                {
                    warnings.Add(warning);
                }

                if (nulWarning is not null)
                {
                    warnings.Add(nulWarning);
                }

                if (wasSkipped)
                {
                    skipped++;
                    continue;
                }

                chunks.AddRange(fileChunks);
            }

            return new ChunkExtraction(chunks, files.Count, skipped, warnings);
        }

        private static (List<RenderedChunk> Chunks, string? Warning, string? NulWarning, bool Skipped) ExtractFile(
            string rootDirectory, string file, SourceLinks links, ChunkingOptions options)
        {
            var relativePath = Path.GetRelativePath(rootDirectory, file).Replace('\\', '/');
            var extension = Path.GetExtension(file);

            string text;
            try
            {
                text = File.ReadAllText(file);
            }
            catch (IOException ex)
            {
                return ([], $"Skipping unreadable file {relativePath}: {ex.Message}", null, true);
            }

            string? nulWarning = null;
            var (sanitised, nulsReplaced) = PostgresText.ReplaceNul(text);
            if (nulsReplaced > 0)
            {
                nulWarning =
                    $"{relativePath} contains {nulsReplaced} NUL byte(s), which Postgres text cannot store; " +
                    "replaced with U+FFFD before chunking.";
                text = sanitised;
            }

            var isReferenceCluster = options.IsInfrastructurePath(relativePath);

            IEnumerable<RenderedChunk> extracted;

            if (SourceFileScanner.CodeExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            {
                extracted = ExtractCodeChunks(file, relativePath, text, links);
            }
            else if (SourceFileScanner.DocExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            {
                extracted = ExtractDocumentChunks(relativePath, text, links, isReferenceCluster, options);
            }
            else
            {
                extracted = InfrastructureChunker.Chunk(relativePath, text, links, isReferenceCluster);
            }

            return ([.. extracted], null, nulWarning, false);
        }

        private static IEnumerable<RenderedChunk> ExtractCodeChunks(string filePath, string relativePath, string text,
            SourceLinks links)
        {
            var tree = CSharpSyntaxTree.ParseText(text, path: filePath);
            var walker = new CodeChunkWalker(relativePath, links);
            walker.Visit(tree.GetRoot());

            return walker.Chunks.Select(c => new RenderedChunk(
                relativePath, "Code", ChunkCategory.Infer("Code"), c.Namespace, c.MemberKind, c.MemberName,
                c.QualifiedName, c.Hash, c.ParentHash, c.Markdown, c.StartLine, c.EndLine, c.IsMatchTarget));
        }

        private static bool IsSchemaPage(string relativePath, ChunkingOptions options)
        {
            return relativePath.StartsWith(options.DocumentationRoot + "/" + SchemaDirectoryName + "/",
                StringComparison.Ordinal);
        }

        private static IEnumerable<RenderedChunk> ExtractDocumentChunks(string relativePath, string text,
            SourceLinks links, bool isReferenceCluster, ChunkingOptions options)
        {
            var caveat = isReferenceCluster ? InfrastructureChunker.ReferenceClusterCaveat : null;
            var docChunks = MarkdownChunker.Chunk(relativePath, text, links, caveat);
            var category = isReferenceCluster
                ? ChunkCategory.Infrastructure
                : IsSchemaPage(relativePath, options)
                    ? ChunkCategory.Schema
                    : ChunkCategory.Infer("Doc");

            return docChunks.Select(c => new RenderedChunk(
                relativePath, isReferenceCluster ? "Infrastructure" : "Doc", category, c.Breadcrumb, c.Kind, c.Name,
                c.QualifiedName, c.Hash, c.ParentHash, c.Markdown, c.StartLine, c.EndLine, c.IsMatchTarget));
        }
    }
}