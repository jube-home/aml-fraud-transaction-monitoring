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
using System.Linq;
using FluentAssertions;
using Jube.AskJooby.Security;
using Jube.AskJooby.Security.Models;
using Jube.AskJooby.Tools.Memory;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    public sealed class ToolApprovalRebuilderTests
    {
        private static readonly DateTime now = new(2026, 11, 25, 9, 0, 0, DateTimeKind.Utc);

        private static RecordedToolCall Call(int id, string tool, string? arguments, string? result)
        {
            return new RecordedToolCall(id, tool, arguments, result, now.AddSeconds(id));
        }

        [Fact]
        public void ACallThatAnsweredAwaitingApprovalIsRebuiltWithTheArgumentsTheGateWouldHaveSeen()
        {
            var rebuilt = ToolApprovalRebuilder.Rebuild([
                Call(1, "CaseNoteInsert", "{\"note\":\"checked\",\"caseId\":2274}", ToolApprovalMessages.Awaiting)
            ]);

            var approval = rebuilt.Should().ContainSingle().Subject;
            approval.ToolName.Should().Be("CaseNoteInsert");
            approval.ArgumentsJson.Should().Be(ToolApprovalLedger.Canonicalise(
                new Dictionary<string, object?> { ["caseId"] = 2274, ["note"] = "checked" }));
            approval.CreatedUtc.Should().Be(now.AddSeconds(1));
        }

        [Fact]
        public void ALaterCallWithTheSameArgumentsSupersedesTheWaitingOneWhateverItsResult()
        {
            ToolApprovalRebuilder.Rebuild([
                Call(1, "CaseNoteInsert", "{\"caseId\":1}", ToolApprovalMessages.Awaiting),
                Call(2, "CaseNoteInsert", "{\"caseId\":1}", null)
            ]).Should().BeEmpty();

            ToolApprovalRebuilder.Rebuild([
                Call(1, "CaseNoteInsert", "{\"caseId\":1}", ToolApprovalMessages.Awaiting),
                Call(2, "CaseNoteInsert", "{\"caseId\":1}", "Inserted."),
                Call(3, "CaseNoteInsert", "{\"caseId\":1}", ToolApprovalMessages.Awaiting)
            ]).Should().ContainSingle().Which.CreatedUtc.Should().Be(now.AddSeconds(3));
        }

        [Fact]
        public void ACallWithOtherArgumentsOrAnotherToolDoesNotSupersedeTheWaitingOne()
        {
            ToolApprovalRebuilder.Rebuild([
                Call(1, "CaseNoteInsert", "{\"caseId\":1}", ToolApprovalMessages.Awaiting),
                Call(2, "CaseNoteInsert", "{\"caseId\":2}", "Inserted."),
                Call(3, "CaseHoldInsert", "{\"caseId\":1}", "Held.")
            ]).Should().ContainSingle().Which.ArgumentsJson.Should().Be("{\"caseId\":1}");
        }

        [Fact]
        public void ACallThatWasNeverHeldBackIsNotAnApproval()
        {
            ToolApprovalRebuilder.Rebuild([
                Call(1, "RunSqlQuery", "{\"sql\":\"select 1\"}", "1 row"),
                Call(2, "CaseNoteInsert", "{\"caseId\":1}", null)
            ]).Should().BeEmpty();
        }

        [Fact]
        public void ARecordedCallWhoseArgumentsCannotBeReadIsSkippedRatherThanFailingTheReopen()
        {
            ToolApprovalRebuilder.Rebuild([
                Call(1, "CaseNoteInsert", "{not json", ToolApprovalMessages.Awaiting),
                Call(2, "CaseNoteInsert", "[1,2]", ToolApprovalMessages.Awaiting),
                Call(3, "CaseHoldInsert", null, ToolApprovalMessages.Awaiting)
            ]).Should().ContainSingle().Which.ToolName.Should().Be("CaseHoldInsert");
        }

        [Fact]
        public void ARememberedNoteIsRebuiltWithTheDefaultScopeAndKindTheToolReviewsItWith()
        {
            var rebuilt = ToolApprovalRebuilder.Rebuild([
                Call(1, MemoryTool.RememberToolName, "{\"content\":\"Prefers short answers\",\"expiresInMinutes\":60}",
                    ToolApprovalMessages.RememberAwaitingPrefix + " a note that follows this user")
            ]);

            rebuilt.Should().ContainSingle().Which.ArgumentsJson.Should().Be(ToolApprovalLedger.Canonicalise(
                MemoryTool.ReviewArguments("Prefers short answers", MemoryTool.DefaultScope, MemoryTool.DefaultKind)));
        }

        [Fact]
        public void TheIdOfAnApprovalIsTheSameAfterARestartAndDiffersByConversationUserAndTenant()
        {
            var hash = ToolApprovalLedger.Hash("CaseNoteInsert", "{\"caseId\":1}");

            ToolApprovalLedger.IdFor("5", "Alex", 1, hash).Should().Be(ToolApprovalLedger.IdFor("5", "alex", 1, hash));
            ToolApprovalLedger.IdFor("5", "alex", 1, hash).Should().HaveLength(32);

            new[]
            {
                ToolApprovalLedger.IdFor("5", "alex", 1, hash), ToolApprovalLedger.IdFor("6", "alex", 1, hash),
                ToolApprovalLedger.IdFor("5", "sam", 1, hash), ToolApprovalLedger.IdFor("5", "alex", 2, hash)
            }.Distinct().Should().HaveCount(4);
        }

        [Fact]
        public void ARestoredApprovalIsOfferedOnceAndNeverAgainOnceItHasAStateOrHasExpired()
        {
            var ledger = new ToolApprovalLedger(TimeSpan.FromMinutes(30));
            var recent = DateTime.UtcNow.AddMinutes(-1);

            ledger.Restore("5", "alex", 1, "CaseNoteInsert", "{\"caseId\":1}", recent).Should().BeTrue();
            ledger.Restore("5", "alex", 1, "CaseNoteInsert", "{\"caseId\":1}", recent).Should().BeFalse();

            var offered = ledger.Pending("5", "alex", 1).Should().ContainSingle().Subject;

            ledger.Decide(offered.Id, "5", "alex", 1, true).Should().Be(ToolApprovalDecisionResult.Recorded);
            ledger.Restore("5", "alex", 1, "CaseNoteInsert", "{\"caseId\":1}", recent).Should().BeFalse();

            ledger.Restore("5", "alex", 1, "CaseNoteInsert", "{\"caseId\":2}", DateTime.UtcNow.AddMinutes(-31))
                .Should().BeFalse();
        }
    }
}
