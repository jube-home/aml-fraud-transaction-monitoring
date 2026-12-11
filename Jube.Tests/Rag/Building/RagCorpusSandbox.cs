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
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Rag.Building;
using Jube.Rag.Building.Models;
using Jube.Rag.Chunking.Models;
using Jube.Rag.Chunking;
using Jube.Test.Rag.Embedding;

namespace Jube.Test.Rag.Building
{
    public sealed class RagCorpusSandbox : IDisposable
    {
        public const string GuideDocument = "docs/Guide/index.md";

        public const string OtherDocument = "docs/Other.md";

        public const string WidgetCode = "Jube.Sample/Widget.cs";

        public const string GadgetCode = "Jube.Sample/Gadget.cs";

        private readonly TemporaryTree tree = new();

        public RagCorpusSandbox(bool seedTree = true)
        {
            CorpusDirectory = tree.Root + "-corpus";

            if (!seedTree)
            {
                return;
            }

            tree.Write(GuideDocument, Guide);
            tree.Write(OtherDocument, Other);
            tree.Write(WidgetCode, Widget);
            tree.Write(GadgetCode, Gadget);
        }

        public string Root => tree.Root;

        public string CorpusDirectory { get; }

        public static string Guide =>
            "---\ntitle: Guide\n---\n\n# Guide\n\nIntro paragraph about the guide, long enough to be a chunk of its own with several words in it.\n\n" +
            "## First section\n\nThe first section explains how the widget works and why anybody would use it in practice today.\n\n" +
            "## Second section\n\nThe second section explains something else entirely, about reporting and the archive of cases.\n";

        public static string Other =>
            "---\ntitle: Other\n---\n\n# Other\n\nAnother page that says something quite different about sanctions screening and lists.\n";

        public static string Widget =>
            "namespace Jube.Sample\n{\n    public class Widget\n    {\n        public int Count { get; set; }\n\n" +
            "        public int Add(int a, int b)\n        {\n            return a + b;\n        }\n\n" +
            "        public int Subtract(int a, int b)\n        {\n            return a - b;\n        }\n    }\n}\n";

        public static string Gadget =>
            "namespace Jube.Sample\n{\n    public class Gadget\n    {\n        public string Name(string input)\n        {\n            return input.Trim();\n        }\n    }\n}\n";

        public void Write(string relativePath, string content)
        {
            tree.Write(relativePath, content);
        }

        public void Delete(string relativePath)
        {
            File.Delete(Path.Combine(Root, relativePath));
        }

        public RagCorpusOptions Options(
            bool check = false,
            Action<string>? log = null)
        {
            return new RagCorpusOptions
            {
                CorpusDirectory = CorpusDirectory,
                Chunking = new ChunkingOptions { IncludeGenerated = true },
                Check = check,
                Dimensions = 8,
                Log = log
            };
        }

        public Task<RagCorpusReport> BuildAsync(RagCorpusOptions? options = null)
        {
            return RagCorpusBuilder.BuildAsync(Root, options ?? Options(), CancellationToken.None);
        }

        public RenderedChunk[] Chunked()
        {
            return [.. ChunkPipeline.Run(Root, new ChunkingOptions { IncludeGenerated = true }, CancellationToken.None).Chunks];
        }

        public int WriteBackAll()
        {
            var written = 0;

            foreach (var group in Chunked().Where(c => c.IsMatchTarget).GroupBy(c => c.RelativePath))
            {
                written += RagCorpusWriteBack.Apply(CorpusDirectory, group.Key,
                    group.ToDictionary(c => c.Hash,
                        c => (IReadOnlyList<float>)FakeEmbeddingEngine.VectorFor(c.Markdown)));
            }

            return written;
        }

        public Dictionary<string, (byte[] Bytes, DateTime Written)> Files()
        {
            var files = new Dictionary<string, (byte[] Bytes, DateTime Written)>(StringComparer.Ordinal);

            if (!Directory.Exists(CorpusDirectory))
            {
                return files;
            }

            foreach (var file in Directory.EnumerateFiles(CorpusDirectory, "*", SearchOption.AllDirectories))
            {
                files[Path.GetRelativePath(CorpusDirectory, file).Replace('\\', '/')] =
                    (File.ReadAllBytes(file), File.GetLastWriteTimeUtc(file));
            }

            return files;
        }

        public IEnumerable<string> CorpusFiles()
        {
            return Files().Keys.Where(RagCorpusPaths.IsCorpusFileName);
        }

        public string PathOf(string sourcePath)
        {
            return Path.Combine(CorpusDirectory, RagCorpusPaths.FileFor(sourcePath));
        }

        public RagCorpusSourceFile Read(string sourcePath)
        {
            return RagCorpusCodec.ReadFile(File.ReadAllBytes(PathOf(sourcePath)));
        }

        public Dictionary<string, RagPayloadRow> Rows()
        {
            var rows = new Dictionary<string, RagPayloadRow>(StringComparer.Ordinal);

            foreach (var file in CorpusFiles())
            {
                foreach (var row in RagCorpusCodec.ReadFile(File.ReadAllBytes(Path.Combine(CorpusDirectory, file))).Rows)
                {
                    rows.Add(row.Hash, row);
                }
            }

            return rows;
        }

        public void Dispose()
        {
            tree.Dispose();

            if (Directory.Exists(CorpusDirectory))
            {
                Directory.Delete(CorpusDirectory, true);
            }
        }
    }
}
