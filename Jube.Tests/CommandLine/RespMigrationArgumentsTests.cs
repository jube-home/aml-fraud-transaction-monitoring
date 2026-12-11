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
using FluentAssertions;
using Jube.CLI.RespMigration;
using Jube.CLI.RespMigration.Exceptions;
using Jube.CLI.RespMigration.Models;
using Xunit;

namespace Jube.Test.CommandLine
{
    [Trait("Category", "Unit")]
    public sealed class RespMigrationArgumentsTests
    {
        [Fact]
        public void TheFunctionsSetTheirOptionAndReportHowManyParametersTheyConsume()
        {
            var options = new RespMigrationOptions();

            string?[] args =
            [
                "-rsc", "source", "-rtc", "target", "-rbs", "10", "-rps", "20", "-rtt", "30", "-rpi", "40", "-rrf",
                "report.tsv", "-rov", "-rnv", "-rmc", "-rmv"
            ];

            var consumed = new[] { 1, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0 };
            var index = 0;

            foreach (var expected in consumed)
            {
                RespArguments.IsRespFunction(args[index]).Should().BeTrue();
                var used = RespArguments.Apply(args, index, options);

                used.Should().Be(expected);
                index += 1 + used;
            }

            index.Should().Be(args.Length);

            options.SourceConnectionString.Should().Be("source");
            options.TargetConnectionString.Should().Be("target");
            options.BatchSize.Should().Be(10);
            options.PageSize.Should().Be(20);
            options.TimeToLiveToleranceMilliseconds.Should().Be(30);
            options.ProgressSeconds.Should().Be(40);
            options.ReportPath.Should().Be("report.tsv");
            options.Overwrite.Should().BeTrue();
            options.VerifyAfterCopy.Should().BeFalse();
        }

        [Fact]
        public void TheExistingFunctionsAreNotRespFunctions()
        {
            RespArguments.IsRespFunction("-cs").Should().BeFalse();
            RespArguments.IsRespFunction("-urpr").Should().BeFalse();
            RespArguments.IsRespFunction(null).Should().BeFalse();
        }

        [Fact]
        public void AMissingOrNonNumericParameterIsRefusedByName()
        {
            var options = new RespMigrationOptions();

            var missing = () => RespArguments.Apply(["-rsc"], 0, options);
            var text = () => RespArguments.Apply(["-rbs", "many"], 0, options);
            var negative = () => RespArguments.Apply(["-rbs", "-5"], 0, options);

            missing.Should().Throw<RespMigrationException>().WithMessage("*source connection string*");
            text.Should().Throw<RespMigrationException>().WithMessage("*batch size*whole number*");
            negative.Should().Throw<RespMigrationException>().WithMessage("*batch size*whole number*");
        }

        [Fact]
        public void OptionsAreValidatedBeforeAnythingIsConnected()
        {
            new RespMigrationOptions { TargetConnectionString = "t" }.Invoking(o => o.Validate())
                .Should().Throw<RespMigrationException>().WithMessage("*source*");
            new RespMigrationOptions { SourceConnectionString = "s" }.Invoking(o => o.Validate())
                .Should().Throw<RespMigrationException>().WithMessage("*target*");
            new RespMigrationOptions { SourceConnectionString = "s", TargetConnectionString = "t", BatchSize = 0 }
                .Invoking(o => o.Validate()).Should().Throw<RespMigrationException>().WithMessage("*batch*");
            new RespMigrationOptions { SourceConnectionString = "s", TargetConnectionString = "t" }
                .Invoking(o => o.Validate()).Should().NotThrow();
        }

        [Fact]
        public void TheKeyspaceDigestDoesNotDependOnTheOrderItemsAreAddedInAndDoesNotCancelDuplicates()
        {
            var a = new byte[32];
            var b = new byte[32];
            a.AsSpan().Fill(0xFF);
            b[0] = 7;

            var forward = new RespMultisetDigest();
            forward.Add(a);
            forward.Add(b);

            var backward = new RespMultisetDigest();
            backward.Add(b);
            backward.Add(a);

            var doubled = new RespMultisetDigest();
            doubled.Add(a);
            doubled.Add(a);

            var single = new RespMultisetDigest();
            single.Add(a);

            forward.FinishHex((byte)'K').Should().Be(backward.FinishHex((byte)'K'));
            doubled.FinishHex((byte)'K').Should().NotBe(single.FinishHex((byte)'K'));
            doubled.FinishHex((byte)'K').Should().NotBe(new RespMultisetDigest().FinishHex((byte)'K'));
        }

        [Fact]
        public void KeyNamesAreRenderedWithControlCharactersAndBinaryEscaped()
        {
            RespKeyNames.Render("Payload:tenant:1").Should().Be("Payload:tenant:1");
            RespKeyNames.Render("with\nnewline").Should().Be("with\\x0anewline");
            RespKeyNames.Render(new byte[] { 0x41, 0xFF, 0x00 }).Should().Be("A\\xff\\x00");
        }
    }
}
