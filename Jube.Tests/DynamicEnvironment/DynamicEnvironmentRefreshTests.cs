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

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.DynamicEnvironment
{
    [Trait("Category", "Unit")]
    public sealed class DynamicEnvironmentRefreshTests
    {
        private const string Key = "EnvironmentSettingRefreshSeconds";
        private const string KeyA = "WaitFirstResponder";
        private const string KeyB = "WaitSanctionEntryImportJobs";

        private static Dictionary<string, string> Overrides(params (string Key, string Value)[] pairs)
        {
            return pairs.ToDictionary(p => p.Key, p => p.Value);
        }

        [Fact]
        public void AnOverrideIsAppliedAndReportedAsAnOverride()
        {
            var environment = TestDynamicEnvironment.Create();
            var raised = new List<IReadOnlyCollection<string>>();
            environment.Changed += raised.Add;

            var changed = environment.Apply(Overrides((Key, "42")));

            changed.Should().Equal(Key);
            environment.AppSettings(Key).Should().Be("42");
            raised.Should().ContainSingle().Which.Should().Equal(Key);
            environment.Report().Single(s => s.Key == Key).SourceId.Should().Be(3);
        }

        [Fact]
        public void ClearingAnOverrideRevertsToTheEnvironmentValue()
        {
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string> { [Key] = "20" });

            environment.Apply(Overrides((Key, "42")));
            var changed = environment.Apply(new Dictionary<string, string>());

            changed.Should().Equal(Key);
            environment.AppSettings(Key).Should().Be("20");
            environment.Report().Single(s => s.Key == Key).SourceId.Should().Be(2);
        }

        [Fact]
        public void AnInvalidOverrideRejectsTheWholeCandidate()
        {
            var environment = TestDynamicEnvironment.Create();
            var raised = 0;
            environment.Changed += _ => raised++;

            var changed = environment.Apply(Overrides((Key, "99"), ("WireSerialisationMode", "Bogus")));

            changed.Should().BeEmpty();
            environment.AppSettings(Key).Should().Be("15");
            environment.AppSettings("WireSerialisationMode").Should().NotBe("Bogus");
            raised.Should().Be(0);
        }

        [Fact]
        public void AnUnknownKeyIsIgnoredAndNeverReported()
        {
            var environment = TestDynamicEnvironment.Create();

            var changed = environment.Apply(Overrides(("NotASettingAnywhere", "x")));

            changed.Should().BeEmpty();
            environment.Report().Should().NotContain(s => s.Key == "NotASettingAnywhere");
            Jube.DynamicEnvironment.DynamicEnvironment.IsRegistered("NotASettingAnywhere").Should().BeFalse();
            Jube.DynamicEnvironment.DynamicEnvironment.IsRegistered(Key).Should().BeTrue();
        }

        [Fact]
        public void ATokenIsReResolvedEachTimeAndTheReportKeepsTheToken()
        {
            var directory = Directory.CreateTempSubdirectory().FullName;

            try
            {
                File.WriteAllText(Path.Combine(directory, "refresh"), "21");

                var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
                {
                    ["SecretsPath"] = directory
                });

                environment.Apply(Overrides((Key, "[@refresh@]")));
                environment.AppSettings(Key).Should().Be("21");

                File.WriteAllText(Path.Combine(directory, "refresh"), "22");
                var changed = environment.Apply(Overrides((Key, "[@refresh@]")));

                changed.Should().Equal(Key);
                environment.AppSettings(Key).Should().Be("22");
                environment.Report().Single(s => s.Key == Key).Value.Should().Be("[@refresh@]");
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Fact]
        public void EveryKeyIsReportedWithItsValueBeforeTokenSubstitutionAndNothingIsMasked()
        {
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = "Host=a;Password=[@pg@]"
            });

            var report = environment.Report();

            report.Single(s => s.Key == "ConnectionString").Value.Should().Be("Host=a;Password=[@pg@]");
            report.Should().OnlyContain(s => s.Key != null);
            report.Select(s => s.Key).Should().BeEquivalentTo(
                Jube.DynamicEnvironment.DynamicEnvironment.RegisteredKeys);
        }

        [Fact]
        public void AChangedConnectionStringAndOtherKeysAreAppliedInOneSwap()
        {
            var environment = TestDynamicEnvironment.Create();
            var raised = new List<IReadOnlyCollection<string>>();
            environment.Changed += raised.Add;

            var changed = environment.Apply(Overrides(("ConnectionString", "Host=other;Database=moved"), (KeyA, "7"),
                (KeyB, "8")));

            changed.Should().BeEquivalentTo("ConnectionString", KeyA, KeyB);
            raised.Should().ContainSingle().Which.Should().BeEquivalentTo("ConnectionString", KeyA, KeyB);
            environment.AppSettings("ConnectionString").Should().Be("Host=other;Database=moved");
            environment.AppSettings(KeyA).Should().Be("7");
            environment.AppSettings(KeyB).Should().Be("8");
        }

        [Fact]
        public void ApplyingTheSameOverridesAgainChangesNothing()
        {
            var environment = TestDynamicEnvironment.Create();

            environment.Apply(Overrides((KeyA, "7")));

            environment.Apply(Overrides((KeyA, "7"))).Should().BeEmpty();
        }

        [Fact]
        public async Task ReadersDuringManySwapsOnlyEverSeeWholeSnapshotsAsync()
        {
            var environment = TestDynamicEnvironment.Create();
            var done = false;
            var torn = 0;

            var reader = Task.Run(() =>
            {
                // ReSharper disable once AccessToModifiedClosure
                while (!Volatile.Read(ref done))
                {
                    var report = environment.Report();
                    var a = report.Single(s => s.Key == KeyA).Value;
                    var b = report.Single(s => s.Key == KeyB).Value;

                    if (a != b)
                    {
                        Interlocked.Increment(ref torn);
                    }

                    if (environment.AppSettings(KeyA) is null)
                    {
                        Interlocked.Increment(ref torn);
                    }
                }
            });

            for (var i = 1; i <= 1000; i++)
            {
                var value = i.ToString();
                environment.Apply(Overrides((KeyA, value), (KeyB, value)));
            }

            Volatile.Write(ref done, true);
            await reader;

            torn.Should().Be(0);
            environment.AppSettings(KeyA).Should().Be("1000");
        }
    }
}