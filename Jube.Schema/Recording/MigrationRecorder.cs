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

using System.Reflection;
using FluentMigrator;
using FluentMigrator.Infrastructure;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Conventions;
using FluentMigrator.Validation;
using Jube.Migrations.Announcements;
using Jube.Migrations.Interfaces;
using Jube.Schema.Recording.Exceptions;
using Jube.Schema.Recording.Interfaces;
using Jube.Schema.Recording.Models;
using log4net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Jube.Schema.Recording
{
    public sealed class MigrationRecorder : IMigrationRecorder
    {
        private const int VolatilityGapMilliseconds = 1100;

        public IReadOnlyList<RecordedMigration> Record(Assembly assembly, CancellationToken cancellationToken)
        {
            return Record(MigrationDiscovery.Discover(assembly), cancellationToken);
        }

        public IReadOnlyList<RecordedMigration> Record(IReadOnlyList<MigrationDescriptor> descriptors,
            CancellationToken cancellationToken)
        {
            return Record(descriptors, null, cancellationToken);
        }

        public IReadOnlyList<RecordedMigration> Record(Assembly assembly,
            Func<ISchemaExistenceOracle>? oracleFactory, CancellationToken cancellationToken)
        {
            return Record(MigrationDiscovery.Discover(assembly), oracleFactory, cancellationToken);
        }

        public IReadOnlyList<RecordedMigration> Record(IReadOnlyList<MigrationDescriptor> descriptors,
            Func<ISchemaExistenceOracle>? oracleFactory, CancellationToken cancellationToken)
        {
            var assemblies = descriptors.Select(d => d.Type.Assembly).Distinct().ToArray();

            using var runtime = new ServiceCollection()
                .AddFluentMigratorCore()
                .ConfigureRunner(rb => rb.AddPostgres11_0().ScanIn(assemblies).For.All())
                .BuildServiceProvider(false);

            using var scope = runtime.CreateScope();

            var generator = scope.ServiceProvider.GetRequiredService<IMigrationGenerator>();
            var validator = new MigrationValidator(NullLogger<MigrationValidator>.Instance,
                scope.ServiceProvider.GetRequiredService<IConventionSet>(),
                scope.ServiceProvider.GetRequiredService<IMigrationExpressionValidator>());

            var first = RecordPass(descriptors, generator, validator, scope.ServiceProvider, oracleFactory?.Invoke(),
                cancellationToken);

            cancellationToken.WaitHandle.WaitOne(VolatilityGapMilliseconds);
            cancellationToken.ThrowIfCancellationRequested();

            var second = RecordPass(descriptors, generator, validator, scope.ServiceProvider, oracleFactory?.Invoke(),
                cancellationToken);

            var recorded = new List<RecordedMigration>(descriptors.Count);

            recorded.AddRange(descriptors.Select((descriptor, i) => Combine(descriptor, first[i], second[i])));

            return recorded;
        }

        private static List<RecordingPass> RecordPass(IReadOnlyList<MigrationDescriptor> descriptors,
            IMigrationGenerator generator, MigrationValidator validator, IServiceProvider runnerServices,
            ISchemaExistenceOracle? oracle, CancellationToken cancellationToken)
        {
            var pass = new List<RecordingPass>(descriptors.Count);

            foreach (var descriptor in descriptors)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var recorded = RecordOne(descriptor, generator, validator, runnerServices, oracle);

                oracle?.Observe(descriptor.Version, descriptor.Name, recorded.Statements);

                pass.Add(recorded);
            }

            return pass;
        }

        private static RecordingPass RecordOne(MigrationDescriptor descriptor, IMigrationGenerator generator,
            MigrationValidator validator, IServiceProvider runnerServices, ISchemaExistenceOracle? oracle)
        {
            if (DataOnlyMigrations.TryGetReason(descriptor.Version, out var reason))
            {
                return new RecordingPass([],
                    [new RecordingLimitation(RecordingLimitationKind.DataOnly, reason)]);
            }

            IMigration migration;

            try
            {
                migration = (IMigration)ActivatorUtilities.CreateInstance(new StubServiceProvider(),
                    descriptor.Type);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return new RecordingPass([],
                [
                    new RecordingLimitation(RecordingLimitationKind.CouldNotBeConstructed, Describe(ex))
                ]);
            }

            var processor = new RecordingProcessor(generator, oracle);
            var context = new MigrationContext(processor, runnerServices, null, null);
            var limitations = new List<RecordingLimitation>();

            try
            {
                migration.GetUpExpressions(context);
            }
            catch (RecordingConnectionRequiredException ex)
            {
                limitations.Add(new RecordingLimitation(RecordingLimitationKind.SchemaQuery, ex.Operation));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                limitations.Add(new RecordingLimitation(RecordingLimitationKind.ThrewDuringRecording,
                    Describe(ex)));
            }

            try
            {
                validator.ApplyConventionsToAndValidateExpressions(migration, context.Expressions);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                limitations.Add(new RecordingLimitation(RecordingLimitationKind.ValidationFailed, Describe(ex)));
            }

            foreach (var expression in context.Expressions.Where(e => e is not MigrationAnnouncementExpression))
            {
                try
                {
                    processor.Record(expression);
                }
                catch (RecordingConnectionRequiredException ex)
                {
                    limitations.Add(new RecordingLimitation(RecordingLimitationKind.SchemaQuery, ex.Operation));
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    limitations.Add(new RecordingLimitation(RecordingLimitationKind.ThrewDuringRecording,
                        $"{expression.GetType().Name}: {Describe(ex)}"));
                }
            }

            if (typeof(IMigrationWorkerStatements).IsAssignableFrom(descriptor.Type))
            {
                processor.RecordWorkerStatements(WorkerStatements(descriptor.Type));
            }

            limitations.AddRange(processor.Limitations);

            return new RecordingPass(processor.Statements, limitations);
        }

        private static IReadOnlyList<string> WorkerStatements(Type type)
        {
            var property = type.GetProperty(nameof(IMigrationWorkerStatements.WorkerStatements),
                BindingFlags.Public | BindingFlags.Static);

            return (IReadOnlyList<string>?)property?.GetValue(null) ?? [];
        }

        private static RecordedMigration Combine(MigrationDescriptor descriptor, RecordingPass first,
            RecordingPass second)
        {
            var limitations = new List<RecordingLimitation>(first.Limitations);
            var statements = new List<RecordedStatement>(first.Statements.Count);
            var observations = first.Limitations.Any(l => l.Kind == RecordingLimitationKind.DataOnly)
                ? []
                : Observe(descriptor);

            if (first.Statements.Count == second.Statements.Count)
            {
                statements.AddRange(first.Statements.Select((statement, i) => statement with
                {
                    IsVolatile = !string.Equals(statement.Text, second.Statements[i].Text, StringComparison.Ordinal)
                }));
            }
            else
            {
                statements.AddRange(first.Statements);

                limitations.Add(new RecordingLimitation(RecordingLimitationKind.NonDeterministicStructure,
                    $"{first.Statements.Count} statements in one recording and {second.Statements.Count} in the next."));
            }

            var volatileCount = statements.Count(s => s.IsVolatile);

            if (volatileCount > 0)
            {
                observations.Add(new RecordingObservation(RecordingObservationKind.VolatileStatements,
                    $"{volatileCount} statement(s) embed a generated value (a GUID, a hash or a time)."));
            }

            var status = limitations.Count == 0
                ? RecordingStatus.Full
                : statements.Count > 0
                    ? RecordingStatus.Partial
                    : RecordingStatus.None;

            return new RecordedMigration(descriptor.Version, descriptor.Name,
                descriptor.Type.FullName ?? descriptor.Name, descriptor.TransactionBehavior, status, statements,
                limitations, observations);
        }

        private static List<RecordingObservation> Observe(MigrationDescriptor descriptor)
        {
            var observations = new List<RecordingObservation>();

            var constructor = descriptor.Type.GetConstructors().FirstOrDefault();

            foreach (var parameter in constructor?.GetParameters() ?? [])
            {
                if (parameter.ParameterType == typeof(DynamicEnvironment.DynamicEnvironment))
                {
                    observations.Add(new RecordingObservation(RecordingObservationKind.UsesEnvironmentSettings,
                        "Receives DynamicEnvironment; recording supplies a stub holding only a fixed password hashing key."));
                }
                else if (parameter.ParameterType.Name == "CacheService")
                {
                    observations.Add(new RecordingObservation(RecordingObservationKind.UsesCacheService,
                        "Receives the Redis CacheService; recording supplies an uninitialised stub, so any Redis work is not recorded."));
                }
                else if (parameter.ParameterType != typeof(ILog))
                {
                    observations.Add(new RecordingObservation(RecordingObservationKind.UsesEnvironmentSettings,
                        $"Receives {parameter.ParameterType.Name}; recording supplies an uninitialised stub."));
                }
            }

            if (descriptor.TransactionBehavior == TransactionBehavior.None)
            {
                observations.Add(new RecordingObservation(RecordingObservationKind.RunsOutsideTransaction,
                    "Declared with TransactionBehavior.None."));
            }

            return observations;
        }

        private static string Describe(Exception exception)
        {
            var inner = exception is TargetInvocationException { InnerException: { } target }
                ? target
                : exception;

            return $"{inner.GetType().Name}: {inner.Message}";
        }
    }
}
