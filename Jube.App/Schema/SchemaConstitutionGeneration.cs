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
using Jube.Schema.Constitution;
using Jube.Schema.Constitution.Models;
using Jube.Schema.Rendering.Exceptions;
using Jube.Schema.Writing;
using Jube.Schema.Writing.Exceptions;

namespace Jube.App.Schema
{
    public static class SchemaConstitutionGeneration
    {
        public const string GenerateFlag = "--schema-constitute";
        public const string CheckFlag = "--schema-check";
        public const string StrictCurrentFlag = "--strict-current";
        private const string Origin = "Jube.Schema";

        public static bool Handles(string[] args)
        {
            return args.Contains(GenerateFlag) || args.Contains(CheckFlag);
        }

        public static int Run(string[] args, Action<string> output, Action<string> error)
        {
            return Run(args, output, error, Environment.GetEnvironmentVariable,
                () => Constitute(CancellationToken.None));
        }

        public static int Run(string[] args, Action<string> output, Action<string> error,
            Func<string, string> environment, Func<ConstitutionResult> constitute)
        {
            var requested = args.Contains(CheckFlag) ? CheckFlag : GenerateFlag;
            var root = ValueOf(args, requested);

            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
            {
                error($"{requested} needs the repository root as its argument: \"{root}\" is not a directory.");

                return 2;
            }

            root = Path.GetFullPath(root);

            var total = System.Diagnostics.Stopwatch.StartNew();
            void Say(string line) => output($"{DateTime.Now:HH:mm:ss} {line}");

            var continuousIntegration = string.Equals(environment("CI"), "true", StringComparison.OrdinalIgnoreCase);
            var check = requested == CheckFlag || continuousIntegration;
            var strictCurrent = args.Contains(StrictCurrentFlag);

            Say(check ? "Schema constitution check starting." : "Schema constitution starting.");
            Say($"  Repository root: {root}");
            Say("  Inputs:          the mapped classes in Jube.Data/Poco; no migration is run and no database is read");

            try
            {
                var result = constitute();

                Say("Timings (ms): " + string.Join(", ",
                    result.TimingsMilliseconds.Select(t => $"{t.Key} {t.Value:0}")) + ".");

                Say(
                    $"Constituted {result.Joined.Relations.Count(r => r.Relation.Kind != Jube.Schema.Fold.Models.RelationKind.Partition)} " +
                    $"relations into {result.Pages.Length} pages; {result.Joined.RelationsWithNoPoco.Length} " +
                    "have no mapped class.");

                if (check)
                {
                    var stale = SchemaPageWriter.Stale(root, result.Pages);

                    if (stale.Count == 0)
                    {
                        Say(
                            $"The schema pages in {Path.Combine(root, "docs", "Schema")} are current ({result.Pages.Length} pages).");

                        return 0;
                    }

                    var line = $"{Origin} : {(strictCurrent ? "error" : "warning")} JUBESCHEMA001: " +
                               $"{stale.Count} schema pages are not what the mapped classes constitute " +
                               $"({string.Join(", ", stale.Take(5))}{(stale.Count > 5 ? ", ..." : string.Empty)}). " +
                               "Build Jube.App, or run it with --schema-constitute, to regenerate them.";

                    if (strictCurrent)
                    {
                        error(line);

                        return 1;
                    }

                    output(line);

                    return 0;
                }

                var report = SchemaPageWriter.Write(root, result.Pages, CancellationToken.None);

                var bytes = result.Pages.Sum(p => (long)System.Text.Encoding.UTF8.GetByteCount(p.Content));

                Say(
                    $"Schema pages: {result.Pages.Length} pages, {bytes / 1048576.0:0.0} MB: wrote {report.Written.Count}, " +
                    $"left {report.Unchanged} unchanged, deleted {report.Deleted.Count} pages of tables that no longer exist" +
                    $"{(report.KeptHandWritten.Count > 0 ? $", kept {report.KeptHandWritten.Count} hand-written pages" : string.Empty)}; " +
                    $"total time {total.Elapsed:hh\\:mm\\:ss}.");

                Say(report.Written.Count == 0 && report.Deleted.Count == 0
                    ? "RESULT: the schema pages are current."
                    : "RESULT: the schema pages were regenerated; commit them with the change that caused it.");

                return 0;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
                                                  or InvalidDataException or SchemaPageOwnershipException
                                                  or UnrenderableSchemaException)
            {
                error($"{Origin} : error JUBESCHEMA000: The schema pages could not be written: {exception.Message}");

                return 1;
            }
        }

        public static ConstitutionResult Constitute(CancellationToken cancellationToken)
        {
            return SchemaConstitution.Constitute(typeof(Data.Poco.TenantRegistry).Assembly, cancellationToken);
        }

        private static string ValueOf(string[] args, string flag)
        {
            var position = Array.IndexOf(args, flag);

            return position >= 0 && position + 1 < args.Length &&
                   !args[position + 1].StartsWith("--", StringComparison.Ordinal)
                ? args[position + 1]
                : null;
        }
    }
}