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
using System.Reflection;
using FluentAssertions;
using FluentMigrator;
using FluentMigrator.Runner;
using Jube.Cache;
using Jube.Schema.Recording;
using Jube.Test.Schema.Recording.Synthetic;
using log4net;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Jube.Test.Schema.Recording
{
    [Trait("Category", "Unit")]
    [Collection("SchemaRecording")]
    public sealed class MigrationDiscoveryTests(SchemaRecordingFixture fx)
    {
        private static int ReflectionCount(Assembly assembly)
        {
            return assembly.GetTypes().Count(t => t is { IsClass: true, IsAbstract: false } &&
                                                  t.GetCustomAttributes(typeof(MigrationAttribute), false).Length > 0);
        }

        [Fact]
        public void EveryMigrationInTheAssemblyIsRecordedExactlyOnce()
        {
            fx.First.Should().HaveCount(ReflectionCount(fx.Assembly));
            fx.First.Select(m => m.FullName).Should().OnlyHaveUniqueItems();
        }

        [Fact]
        public void MigrationsAreRecordedInStrictlyAscendingVersionOrder()
        {
            fx.First.Select(m => m.Version).Should().BeInAscendingOrder().And.OnlyHaveUniqueItems();
        }

        [Fact]
        public void TheRecordedVersionsEqualTheVersionsTheRunnerOwnDiscoveryFinds()
        {
            using var provider = new ServiceCollection()
                .AddFluentMigratorCore()
                .AddSingleton(StubDynamicEnvironment.Create() as Jube.DynamicEnvironment.DynamicEnvironment
                              ?? throw new InvalidOperationException())
                .AddSingleton((CacheService)new StubServiceProvider().GetService(typeof(CacheService))!)
                .AddSingleton(LogManager.GetLogger(typeof(MigrationDiscoveryTests)))
                .ConfigureRunner(rb => rb.AddPostgres11_0().ScanIn(fx.Assembly).For.Migrations())
                .BuildServiceProvider(false);

            using var scope = provider.CreateScope();

            var runnerVersions = scope.ServiceProvider.GetRequiredService<IMigrationInformationLoader>()
                .LoadMigrations().Keys.ToList();

            fx.First.Select(m => m.Version).Should().Equal(runnerVersions);
        }

        [Fact]
        public void AMigrationAddedLaterIsPickedUpWithoutAnyRegistration()
        {
            var real = MigrationDiscovery.Discover(fx.Assembly);

            var withExtra = MigrationDiscovery.Discover(fx.Assembly.GetTypes().Append(typeof(SyntheticCreateTable)));

            withExtra.Should().HaveCount(real.Count + 1);
            withExtra.Select(d => d.Version).Should().BeInAscendingOrder();
            withExtra.Select(d => d.Name).Should().Contain(nameof(SyntheticCreateTable));
            real.Select(d => d.Name).Should().NotContain(nameof(SyntheticCreateTable));
        }

        [Fact]
        public void ATypeWithoutTheMigrationAttributeOrAnAbstractTypeIsNotDiscovered()
        {
            var discovered = MigrationDiscovery.Discover([typeof(string), typeof(MigrationBase), typeof(Migration)]);

            discovered.Should().BeEmpty();
        }

        [Fact]
        public void TheDataOnlyRegistryNamesOnlyMigrationsThatExist()
        {
            var versions = fx.First.Select(m => m.Version).ToHashSet();

            DataOnlyMigrations.Versions.Should().OnlyContain(v => versions.Contains(v));
        }
    }
}
