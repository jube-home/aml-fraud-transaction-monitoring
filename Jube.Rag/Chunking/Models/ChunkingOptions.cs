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

using Jube.Rag.Links;

namespace Jube.Rag.Chunking.Models
{
// ReSharper disable MemberCanBeMadeStatic.Global, MemberCanBeMadeStatic.Local
    public sealed class ChunkingOptions
    {
        private static readonly string[] defaultExcludedDirectoryNames =
            ["bin", "obj", "node_modules", "TestResults", "test-results", "playwright-report", "packages"];

        private static readonly string[] generatedSuffixes =
            [".g.cs", ".g.i.cs", ".designer.cs", ".generated.cs", ".assemblyattributes.cs"];

        public HashSet<string> ExcludedDirectoryNames { get; init; } =
            new(defaultExcludedDirectoryNames, StringComparer.OrdinalIgnoreCase);

        public HashSet<string> ExcludedRelativeDirectories { get; init; } = new(StringComparer.Ordinal);

        public bool IncludeGenerated { get; init; }

        public int MaxParallelism { get; init; } = Math.Max(1, Environment.ProcessorCount);

        public bool IncludeDocumentation { get; init; } = true;

        public string CodeUrlBase { get; init; } =
            "https://github.com/jube-home/aml-fraud-transaction-monitoring/blob/master";

        public string DocumentationUrlBase { get; init; } =
            "https://jube-home.github.io/aml-fraud-transaction-monitoring";

        public string DocumentationRoot { get; init; } = "docs";

        public HashSet<string> InfrastructureDirectoryNames { get; init; } =
            new(["Jube.Cluster"], StringComparer.OrdinalIgnoreCase);

        public SourceLinks Links => new(
            string.IsNullOrWhiteSpace(CodeUrlBase) ? null : CodeUrlBase,
            string.IsNullOrWhiteSpace(DocumentationUrlBase) ? null : DocumentationUrlBase,
            DocumentationRoot);

        public bool IsExcludedDirectory(string directoryName)
        {
            return ExcludedDirectoryNames.Contains(directoryName);
        }

        public bool IsExcludedRelativeDirectory(string relativePath)
        {
            return ExcludedRelativeDirectories.Contains(relativePath);
        }

        public bool IsGeneratedFile(string fileName)
        {
            var lower = fileName.ToLowerInvariant();

            return generatedSuffixes.Any(lower.EndsWith) || lower is "assemblyinfo.cs" or "globalassemblyinfo.cs";
        }

        public bool IsInfrastructurePath(string relativePath)
        {
            return relativePath.Split('/', StringSplitOptions.RemoveEmptyEntries)
                .SkipLast(1)
                .Any(InfrastructureDirectoryNames.Contains);
        }
    }
}
// ReSharper restore MemberCanBeMadeStatic.Local, MemberCanBeMadeStatic.Global