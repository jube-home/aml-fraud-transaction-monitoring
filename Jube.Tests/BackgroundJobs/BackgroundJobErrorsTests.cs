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
using System.Net.Sockets;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Models;
using Npgsql;
using Xunit;
using Jube.Test.TaskCancellation.Exceptions;
using Jube.Test.TaskCancellation.Models;

// ReSharper disable once CheckNamespace
namespace Jube.Test.TaskCancellation
{
    [Trait("Category", "Unit")]
    public sealed partial class BackgroundJobErrorsTests
    {
        private const string Shape =
            @"^(DatabaseTimeout|DatabaseUnavailable|DatabaseError|Network|Timeout|Cancelled|Configuration|EndedUnexpectedly|Unexpected) \(ref [0-9a-f]{8}\)$";

        private readonly BackgroundJobRegistry registry = new();

        [GeneratedRegex("ref ([0-9a-f]{8})")]
        private static partial Regex ReferencePattern();

        private static string Name() => "ZzTestErrors" + Guid.NewGuid().ToString("N");

        private static Exception[] Hostile()
        {
            return
            [
                new InvalidOperationException(
                    "Host=db.internal;Port=5432;Database=jube;Username=postgres;Password=SuperSecret99;"),
                new Exception("at Jube.Engine.Foo.Bar() in /home/x/y.cs:line 3"),
                new Exception("SELECT * FROM \"User\" WHERE \"Password\" = 'x'"),
                new NullReferenceException("Object reference not set; NullReferenceException"),
                new Exception("ERROR: relation \"User\" does not exist SQLSTATE 42P01 npgsql linq2db"),
                new Exception("outer C:\\Users\\bob\\secret\\file.cs", new Exception("middle /etc/passwd",
                    new ArgumentNullException(null, "Password=hunter22 inner"))),
                new AggregateException("agg /var/lib/x", new TimeoutException("Server=a;Password=b"),
                    new IOException("/tmp/q")),
                new PostgresException("relation \"User\" does not exist", "ERROR", "ERROR", "42P01"),
                new NpgsqlException("Exception while reading from stream", new IOException("socket /tmp/.s.PGSQL.5432"))
            ];
        }

        [Fact]
        public void HostileExceptionsAreReducedToTheVocabularyAndAReferenceWhateverTheirMessageHolds()
        {
            foreach (var exception in Hostile())
            {
                var job = registry.Register(Name());

                using (var run = job.Start())
                {
                    run.Failed(exception);
                }

                job.Sample().LastError.Should().MatchRegex(Shape, exception.GetType().Name);

                var ended = registry.Register(Name());
                ended.Started();
                ended.Ended(exception);

                ended.Sample().LastError.Should().MatchRegex(Shape, exception.GetType().Name);
            }
        }

        [Fact]
        public void TheErrorNeverContainsAnythingFromTheMessageOrTheTypeName()
        {
            foreach (var exception in Hostile())
            {
                var job = registry.Register(Name());

                using (var run = job.Start())
                {
                    run.Failed(exception);
                }

                var error = job.Sample().LastError!;

                foreach (var forbidden in new[]
                         {
                             "Host=", "Password", "hunter22", "SuperSecret", "/home", "/etc", "/tmp", "/var", ".cs",
                             "line 3",
                             "SELECT", "FROM", "NullReference", "SQLSTATE", "42P01", "npgsql", "Npgsql", "linq2db",
                             "Exception",
                             "relation", "Users"
                         })
                {
                    error.Should().NotContain(forbidden, exception.GetType().Name);
                }
            }
        }

        [Fact]
        public void TheClassifierMapsTheKnownShapesIncludingNestedInnerExceptions()
        {
            BackgroundJobErrors.Classify(new TimeoutException()).Should().Be(BackgroundJobErrorCategory.Timeout);
            BackgroundJobErrors.Classify(new OperationCanceledException()).Should()
                .Be(BackgroundJobErrorCategory.Cancelled);
            BackgroundJobErrors.Classify(new System.Net.Http.HttpRequestException("x")).Should()
                .Be(BackgroundJobErrorCategory.Network);
            BackgroundJobErrors.Classify(new Exception("w", new SocketException())).Should()
                .Be(BackgroundJobErrorCategory.Network);
            BackgroundJobErrors.Classify(new Exception("a", new Exception("b", new IOException()))).Should()
                .Be(BackgroundJobErrorCategory.Network);
            BackgroundJobErrors.Classify(new FakeConfigurationException("x")).Should()
                .Be(BackgroundJobErrorCategory.Configuration);
            BackgroundJobErrors.Classify(new NpgsqlException("x", new TimeoutException())).Should()
                .Be(BackgroundJobErrorCategory.DatabaseTimeout);
            BackgroundJobErrors.Classify(new NpgsqlException("x", new SocketException())).Should()
                .Be(BackgroundJobErrorCategory.DatabaseUnavailable);
            BackgroundJobErrors.Classify(new NpgsqlException("x")).Should()
                .Be(BackgroundJobErrorCategory.DatabaseError);
            BackgroundJobErrors.Classify(new InvalidOperationException("x")).Should()
                .Be(BackgroundJobErrorCategory.Unexpected);
            BackgroundJobErrors.Classify(null).Should().Be(BackgroundJobErrorCategory.Unexpected);
        }

        [Fact]
        public void AStatementTimeoutCaughtAsAnInnerExceptionOfAWrapperIsStillADatabaseTimeout()
        {
            BackgroundJobErrors.Classify(new Exception("wrapper", new NpgsqlException("x", new TimeoutException())))
                .Should().Be(BackgroundJobErrorCategory.DatabaseTimeout);
        }

        [Fact]
        public void TheSqlStateRefinesTheDatabaseCategories()
        {
            BackgroundJobErrors.Classify(new PostgresException("m", "ERROR", "ERROR", "57014")).Should()
                .Be(BackgroundJobErrorCategory.DatabaseTimeout);
            BackgroundJobErrors.Classify(new PostgresException("m", "ERROR", "ERROR", "08006")).Should()
                .Be(BackgroundJobErrorCategory.DatabaseUnavailable);
            BackgroundJobErrors.Classify(new PostgresException("m", "ERROR", "ERROR", "53300")).Should()
                .Be(BackgroundJobErrorCategory.DatabaseUnavailable);
            BackgroundJobErrors.Classify(new PostgresException("m", "ERROR", "ERROR", "57P01")).Should()
                .Be(BackgroundJobErrorCategory.DatabaseUnavailable);
            BackgroundJobErrors.Classify(new PostgresException("m", "ERROR", "ERROR", "42P01")).Should()
                .Be(BackgroundJobErrorCategory.DatabaseError);
        }

        [Fact]
        public void ASqlStateReaderThatThrowsNeverBreaksClassification()
        {
            BackgroundJobErrors.Classify(new PostgresException("m", "ERROR", "ERROR", "57014"),
                    _ => throw new InvalidOperationException("reader failed")).Should()
                .Be(BackgroundJobErrorCategory.DatabaseError);
        }

        [Fact]
        public void AReaderSuppliedThroughTheOptionsReplacesTheDefaultSqlStateReader()
        {
            BackgroundJobErrors.Classify(new NpgsqlException("x"), _ => "57014").Should()
                .Be(BackgroundJobErrorCategory.DatabaseTimeout);
        }

        [Fact]
        public void TwoRegistriesKeepTheirOwnJobsAndOptions()
        {
            var one = new RecordingErrorSink();
            var two = new RecordingErrorSink();
            var name = Name();

            using (var run = one.Registry.Register(name).Start())
            {
                run.Failed(new InvalidOperationException("only the first registry sees this"));
            }

            two.Registry.Find(name).Should().BeNull();
            one.Lines.Should().ContainSingle();
            two.Lines.Should().BeEmpty();
        }

        [Fact]
        public void TheSinkReceivesTheReferenceTheCategoryAndTheFullException()
        {
            var scope = new RecordingErrorSink();
            var name = Name();
            var job = scope.Registry.Register(name);
            var exception = new InvalidOperationException("Host=a;Password=b;");

            using (var run = job.Start())
            {
                run.Failed(exception);
            }

            var reference = ReferencePattern().Match(job.Sample().LastError!).Groups[1].Value;
            var line = scope.Lines.Single(l => l.Message.Contains(name));

            line.Message.Should().Be($"Background job {name} failed (ref {reference}), category Unexpected.");
            line.Exception.Should().BeSameAs(exception,
                "the full exception, message included, goes to the log under the reference");
        }

        [Fact]
        public void AWorkerThatEndsWithAnExceptionAlsoReachesTheSinkWithTheSameReference()
        {
            var scope = new RecordingErrorSink();
            var name = Name();
            var job = scope.Registry.Register(name);
            job.Started();
            job.Ended(new TimeoutException("stuck dependency"));

            var reference = ReferencePattern().Match(job.Sample().LastError!).Groups[1].Value;

            scope.Lines.Single(l => l.Message.Contains(name)).Message.Should()
                .Contain($"(ref {reference}), category Timeout");
        }

        [Fact]
        public void AHotLoopWritesOneLogLinePerJobAndCategoryAndKeepsTheSameResolvableReference()
        {
            var scope = new RecordingErrorSink();
            var name = Name();
            var job = scope.Registry.Register(name);

            for (var i = 0; i < 500; i++)
            {
                using var run = job.Start();
                run.Failed(new InvalidOperationException("boom " + i));
            }

            var references = scope.Lines.Where(l => l.Message.Contains(name)).ToList();
            references.Should().ContainSingle("a hot loop must not flood the log");

            var sample = job.Sample();
            sample.Failures.Should().Be(500);
            sample.LastError.Should().Contain(
                ReferencePattern().Match(references[0].Message).Groups[1].Value,
                "inside the throttle the earlier reference is reused, so it still resolves to a logged line");

            using (var run = job.Start())
            {
                run.Failed(new TimeoutException("a different category is its own line"));
            }

            scope.Lines.Count(l => l.Message.Contains(name)).Should().Be(2);
        }

        [Fact]
        public void TwoJobsFailingWithTheSameMessageGetDifferentReferences()
        {
            var one = registry.Register(Name());
            var two = registry.Register(Name());

            using (var run = one.Start())
            {
                run.Failed(new InvalidOperationException("same"));
            }

            using (var run = two.Start())
            {
                run.Failed(new InvalidOperationException("same"));
            }

            one.Sample().LastError.Should()
                .NotBe(two.Sample().LastError, "the reference is random, not a hash of the message");
        }

        [Fact]
        public void ASinkThatThrowsNeverReachesTheJob()
        {
            var throwing = new BackgroundJobRegistry(new BackgroundJobOptions
            {
                ErrorSink = (_, _) => throw new InvalidOperationException("sink down")
            });

            var job = throwing.Register(Name());

            var act = () =>
            {
                using var run = job.Start();
                run.Failed(new Exception("x"));
            };

            act.Should().NotThrow();
            job.Sample().LastError.Should().MatchRegex(Shape);
        }

        [Fact]
        public void WithNoSinkTheJobStillGetsACategoryAndReference()
        {
            var job = new BackgroundJobRegistry().Register(Name());

            using (var run = job.Start())
            {
                run.Failed(new Exception("x"));
            }

            job.Sample().LastError.Should().MatchRegex(Shape);
        }
    }
}