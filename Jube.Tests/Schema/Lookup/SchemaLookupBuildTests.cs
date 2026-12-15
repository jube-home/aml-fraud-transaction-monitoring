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
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Schema.Lookup;
using Xunit;
using Xunit.Abstractions;

namespace Jube.Test.Schema.Lookup
{
    [Trait("Category", "Unit")]
    public sealed class SchemaLookupBuildTests(ITestOutputHelper output)
    {
        private static readonly System.Reflection.Assembly data = typeof(Jube.Data.Poco.TenantRegistry).Assembly;

        [Fact]
        public async Task TheSharedIndexIsBuiltOnceWhateverNumberOfCallersAskAtTheSameTimeAsync()
        {
            using var gate = new ManualResetEventSlim();

            var tasks = Enumerable.Range(0, 64).Select(_ => Task.Run(() =>
            {
                // ReSharper disable once AccessToDisposedClosure
                gate.Wait();

                return SchemaLookup.Shared;
            })).ToList();

            gate.Set();

            var built = await Task.WhenAll(tasks);

            built.Distinct().Should().ContainSingle();
            SchemaLookup.IsBuilt.Should().BeTrue();
        }

        [Fact]
        public void ConcurrentQueriesGiveTheSameAnswersAsASingleThread()
        {
            var expected = SchemaLookup.Shared.Relations("Import");

            var answers = new List<string>();

            Parallel.For(0, 64, _ =>
            {
                var text = SchemaLookup.Shared.Relations("Import");

                lock (answers)
                {
                    answers.Add(text);
                }
            });

            answers.Should().OnlyContain(a => a == expected);
        }

        [Fact]
        public void TwoSeparateBuildsAnswerEveryTableAndEveryJoinPathIdentically()
        {
            var one = SchemaLookupIndex.Build(data);
            var two = SchemaLookupIndex.Build(data);

            foreach (var name in one.TableNames)
            {
                one.Table(name).Should().Be(two.Table(name));
                one.Relations(name).Should().Be(two.Relations(name));
            }

            foreach (var pair in new[]
                     {
                         ("Case", "EntityAnalysisModel"), ("Archive", "AskJoobyConversation"), ("CaseNote", "Import")
                     })
            {
                one.JoinPathText(pair.Item1, pair.Item2).Should().Be(two.JoinPathText(pair.Item1, pair.Item2));
            }
        }

        [Fact]
        public void TheBuildRunsFromTheClassesAloneAndIsReportedForTheRecord()
        {
            var watch = Stopwatch.StartNew();
            var before = GC.GetTotalMemory(true);

            var index = SchemaLookupIndex.Build(data);

            var after = GC.GetTotalMemory(true);

            output.WriteLine(
                $"one-off build {watch.ElapsedMilliseconds} ms, retained about {(after - before) / 1024} KiB, " +
                $"{index.Tables.Count} tables, {index.Relationships.Length} relationships");

            index.Tables.Should().HaveCount(419);
            index.Relationships.Should().HaveCount(582);
            GC.KeepAlive(index);
        }
    }
}