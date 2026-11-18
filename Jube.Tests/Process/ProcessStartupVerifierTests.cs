/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Collections.Generic;
using FluentAssertions;
using Jube.Process;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Process.Exceptions;
using Jube.Process.Guard;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessStartupVerifierTests
    {
        [Fact]
        public void TheRealGuardPassesItsOwnSelfTest()
        {
            var act = () => ProcessStartupVerifier.Verify(new ProcessDefinitionGuard());

            act.Should().NotThrow();
        }

        [Fact]
        public void AMissingGuardStopsTheFeatureFromStarting()
        {
            var act = () => ProcessStartupVerifier.Verify(null);

            act.Should().Throw<ProcessFeatureStartupException>().WithMessage("*no process definition guard*");
        }

        [Fact]
        public void AGuardThatAcceptsAnythingIsCaughtByTheHostileDocuments()
        {
            var act = () => ProcessStartupVerifier.Verify(new AcceptsEverythingGuard());

            act.Should().Throw<ProcessFeatureStartupException>().WithMessage("*accepted the built-in hostile*");
        }

        [Fact]
        public void AGuardThatRejectsEverythingIsCaughtByThePlainDocument()
        {
            var act = () => ProcessStartupVerifier.Verify(new RejectsEverythingGuard());

            act.Should().Throw<ProcessFeatureStartupException>().WithMessage("*rejected the built-in plain process*");
        }

        private sealed class RejectsEverythingGuard : IProcessDefinitionGuard
        {
            public int Version => 1;

            public GuardResult Inspect(ProcessDefinitionSubmission submission)
            {
                return new GuardResult(null, [new GuardFinding("No", "Never.")]);
            }
        }

        private sealed class AcceptsEverythingGuard : IProcessDefinitionGuard
        {
            private readonly ProcessDefinitionGuard real = new();

            public int Version => 1;

            public GuardResult Inspect(ProcessDefinitionSubmission submission)
            {
                var benign = real.Inspect(ProcessDocuments.Bpmn(ProcessDocuments.Plain()));

                return benign.IsAccepted
                    ? new GuardResult(benign.Definition, new List<GuardFinding>())
                    : throw new InvalidOperationException();
            }
        }
    }
}
