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
using Jube.Dto.Options;
using Jube.Resources;
using Jube.Service.Exceptions.Repository.Preservation;
using Jube.Service.Repository.PreservationOperation;
using Xunit;

namespace Jube.Test.Preservation
{
    [Trait("Category", "Unit")]
    public sealed class PreservationOperationOutcomesTests
    {
        private static readonly Exception inner = new InvalidOperationException("secret database text");

        [Fact]
        public void ARefusedPermissionIsRejected()
        {
            Assert(new ForbiddenException("no", [38]), "Forbidden");
            Assert(new NotAuthenticatedException("no"), "Forbidden");
        }

        [Fact]
        public void ABadPackageOrOneTooLargeIsRejected()
        {
            Assert(new InvalidPreservationFileException("no", inner), "InvalidFile");
            Assert(new PackageTooLargeException("no"), "TooLarge");
        }

        [Fact]
        public void ARefusedProcessDefinitionKeepsItsKeyAndFindings()
        {
            var outcome = PreservationOperationOutcomes.Of(
                new ProcessDefinitionRefusedPreservationException("no", "review", ["Malformed"], inner), false, false);

            outcome.Status.Should().Be(PreservationOperationStatus.Rejected);
            outcome.Refusal!.DefinitionKey.Should().Be("review");
            outcome.Refusal.Codes.Should().Equal("Malformed");
        }

        [Fact]
        public void ARefusedSafetySnapshotAndARefusedExportCarryTheirCodes()
        {
            Assert(new BeforeImportSnapshotFailedPreservationException("no", inner), "BeforeImportSnapshotFailed");
            Assert(new ExportRefusedPreservationException("no", PreservationExportRefusal.PackageTooLarge, "lists",
                inner), "ExportRefused", "PackageTooLarge", "lists");
        }

        [Fact]
        public void ANodeStoppingReturnsTheOperationAndACancelEndsIt()
        {
            PreservationOperationOutcomes.Of(new OperationCanceledException(), true, true).Status.Should()
                .Be(PreservationOperationStatus.Pending);
            PreservationOperationOutcomes.Of(new OperationCanceledException(), false, true).Status.Should()
                .Be(PreservationOperationStatus.Cancelled);
            PreservationOperationOutcomes.Of(new OperationCanceledException(), false, false).Status.Should()
                .Be(PreservationOperationStatus.Failed);
        }

        [Fact]
        public void AnythingElseFailsWithAFixedSentenceAndNoDetail()
        {
            var outcome = PreservationOperationOutcomes.Of(inner, false, false);

            outcome.Status.Should().Be(PreservationOperationStatus.Failed);
            outcome.Refusal.Should().BeNull();
            outcome.ErrorResource.Should().Be(PreservationResources.OperationFailed);
        }

        private static void Assert(Exception exception, params string[] codes)
        {
            var outcome = PreservationOperationOutcomes.Of(exception, false, false);

            outcome.Status.Should().Be(PreservationOperationStatus.Rejected);
            outcome.Refusal!.Codes.Should().Equal(codes);
            outcome.Refusal.Message.Should().Be("no");
        }
    }
}
