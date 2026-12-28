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
using System.Linq;
using System.Threading;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using FluentAssertions;
using FluentMigrator;
using FluentMigrator.Runner;
using Jube.Schema.Recording;
using Jube.Schema.Recording.Exceptions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Jube.Test.Schema.Recording
{
    [Trait("Category", "Unit")]
    [Collection("SchemaRecording")]
    public sealed class NoConnectionTests
    {
        private static RecordingProcessor Processor()
        {
            using var provider = new ServiceCollection().AddFluentMigratorCore()
                .ConfigureRunner(rb => rb.AddPostgres11_0()).BuildServiceProvider(false);

            using var scope = provider.CreateScope();

            return new RecordingProcessor(scope.ServiceProvider.GetRequiredService<IMigrationGenerator>());
        }

        [Fact]
        public void EveryQuestionTheRunnerCanAskTheDatabaseIsRefusedWithATypedException()
        {
            var processor = Processor();

            var queries = new Action[]
            {
                () => processor.SchemaExists("public"),
                () => processor.TableExists("public", "T"),
                () => processor.ColumnExists("public", "T", "C"),
                () => processor.ConstraintExists("public", "T", "K"),
                () => processor.IndexExists("public", "T", "I"),
                () => processor.SequenceExists("public", "S"),
                () => processor.DefaultValueExists("public", "T", "C", 1),
                () => processor.ReadTableData("public", "T"),
                () => processor.Read("SELECT 1"),
                () => processor.Exists("SELECT 1")
            };

            foreach (var query in queries)
            {
                query.Should().Throw<RecordingConnectionRequiredException>();
            }
        }

        [Fact]
        public void TheProcessorRefusesEveryMemberOfTheRunnersSchemaQueryInterface()
        {
            var members = typeof(IQuerySchema).GetMethods().Where(m => !m.IsSpecialName).Select(m => m.Name).ToList();

            var refused = new[]
            {
                nameof(RecordingProcessor.SchemaExists), nameof(RecordingProcessor.TableExists),
                nameof(RecordingProcessor.ColumnExists), nameof(RecordingProcessor.ConstraintExists),
                nameof(RecordingProcessor.IndexExists), nameof(RecordingProcessor.SequenceExists),
                nameof(RecordingProcessor.DefaultValueExists)
            };

            members.Should().BeEquivalentTo(refused);
        }

        [Fact]
        public void TheProcessorHasNoConnectionString()
        {
#pragma warning disable CS0612
            Processor().ConnectionString.Should().BeEmpty();
#pragma warning restore CS0612
        }

        [Fact]
        public void RecordingTheWholeAssemblyAttemptsNoSocketConnectionAndNoNameResolution()
        {
            using var listener = new ConnectionAttemptListener();

            new MigrationRecorder().Record(typeof(Jube.Migrations.Baseline.AddActivationWatcherFk).Assembly,
                CancellationToken.None);

            listener.Attempts.Should().BeEmpty("recording must never open a connection to anything");
        }

        [Fact]
        public void TheDetectorSeesARealConnectionAttemptOnTheSameThread()
        {
            using var closed = new TcpListener(IPAddress.Loopback, 0);

            closed.Start();

            var port = ((IPEndPoint)closed.LocalEndpoint).Port;

            closed.Stop();

            using var listener = new ConnectionAttemptListener();

            try
            {
                using var client = new TcpClient();

                client.Connect(IPAddress.Loopback, port);
            }
            // codeql[cs/empty-catch-block]
            catch (SocketException)
            {
            }

            listener.Attempts.Should().Contain("System.Net.Sockets.ConnectStart");
        }

        [Fact]
        public void NoMigrationReceivesARealCacheServiceOrEnvironment()
        {
            var cache = new StubServiceProvider().GetService(typeof(Jube.Cache.CacheService));

            cache.Should().NotBeNull();

            var connection = typeof(Jube.Cache.CacheService)
                .GetProperty(nameof(Jube.Cache.CacheService.ConnectionMultiplexer),
                    BindingFlags.Public | BindingFlags.Instance)!
                .GetValue(cache);

            connection.Should().BeNull();
        }
    }
}