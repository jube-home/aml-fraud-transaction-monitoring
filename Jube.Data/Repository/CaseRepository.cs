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

namespace Jube.Data.Repository
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using Jube.Dto.Options;
    using LinqToDB;
    using LinqToDB.Async;
    using Poco;

    public class CaseRepository
    {
        private readonly DbContext dbContext;
        private readonly int? tenantRegistryId;
        private readonly string userName;

        public CaseRepository(DbContext dbContext, string userName)
        {
            this.dbContext = dbContext;
            this.userName = userName;

            tenantRegistryId = dbContext.UserInTenant.Where(w => w.User == this.userName)
                .Select(s => s.TenantRegistryId).FirstOrDefault();
        }

        public CaseRepository(DbContext dbContext, int tenantRegistryId)
        {
            this.dbContext = dbContext;
            this.tenantRegistryId = tenantRegistryId;
        }

        public CaseRepository(DbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public Task<int> UpdateExpiredCaseDiaryAsync(int id, byte closedStatus, byte lastClosedStatus,
            CancellationToken token = default)
        {
            return dbContext.Case
                .Where(d => d.Id == id && d.ClosedStatusId == lastClosedStatus)
                .Set(s => s.ClosedStatusId, closedStatus)
                .Set(s => s.LastClosedStatus, lastClosedStatus)
                .UpdateAsync(token);
        }

        public Task UpdateArchiveJsonAsync(Guid entityAnalysisModelInstanceEntryGuid, string json,
            CancellationToken token = default)
        {
            return dbContext.Case
                .Where(d => d.EntityAnalysisModelInstanceEntryGuid == entityAnalysisModelInstanceEntryGuid)
                .Set(s => s.Json, json)
                .UpdateAsync(token);
        }

        public Task LockToUserAsync(int id, CancellationToken token = default)
        {
            return dbContext.Case
                .Where(d => d.Id == id)
                .Set(s => s.Locked, (byte)1)
                .Set(s => s.LockedUser, userName)
                .Set(s => s.LockedDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public async Task<IEnumerable<Case>> GetAsyncActiveOnlyAsync(CancellationToken token = default)
        {
            var query = dbContext.Case.Where(w =>
                (tenantRegistryId.HasValue
                 && w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId) ||
                (userName == null && !tenantRegistryId.HasValue));

            if (userName == null)
            {
                return await query.ToListAsync(token: token);
            }

            return await query.Where(w =>
                (w.CaseWorkflow.EntityAnalysisModel.Deleted == 0 || w.CaseWorkflow.EntityAnalysisModel.Deleted == null)
                && (w.CaseWorkflow.Deleted == 0 || w.CaseWorkflow.Deleted == null)
                && (w.CaseWorkflowStatus.Deleted == 0 || w.CaseWorkflowStatus.Deleted == null)
                && dbContext.CaseWorkflowStatusRole
                    .Where(r => r.CaseWorkflowStatusGuid == w.CaseWorkflowStatus.Guid
                                && (r.Deleted == 0 || r.Deleted == null))
                    .Any(r => dbContext.RoleRegistry
                        .Where(rr => rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                        .Any(rr => dbContext.UserRegistry
                            .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName)))
                && dbContext.CaseWorkflowRole
                    .Where(r => r.CaseWorkflowGuid == w.CaseWorkflow.Guid
                                && (r.Deleted == 0 || r.Deleted == null))
                    .Any(r => dbContext.RoleRegistry
                        .Where(rr => rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                        .Any(rr => dbContext.UserRegistry
                            .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName)))
            ).ToListAsync(token: token);
        }

        public Task<Case> GetByIdActiveOnlyAsync(int id, CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w =>
                    tenantRegistryId.HasValue
                    && w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && (w.CaseWorkflow.EntityAnalysisModel.Deleted == 0 ||
                        w.CaseWorkflow.EntityAnalysisModel.Deleted == null)
                    && (w.CaseWorkflow.Deleted == 0 || w.CaseWorkflow.Deleted == null)
                    && (w.CaseWorkflowStatus.Deleted == 0 || w.CaseWorkflowStatus.Deleted == null)
                    && w.Id == id
                    && dbContext.CaseWorkflowStatusRole
                        .Where(r => r.CaseWorkflowStatusGuid == w.CaseWorkflowStatus.Guid
                                    && (r.Deleted == 0 || r.Deleted == null))
                        .Any(r => dbContext.RoleRegistry
                            .Where(rr => rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                            .Any(rr => dbContext.UserRegistry
                                .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName)))
                    && dbContext.CaseWorkflowRole
                        .Where(r => r.CaseWorkflowGuid == w.CaseWorkflow.Guid
                                    && (r.Deleted == 0 || r.Deleted == null))
                        .Any(r => dbContext.RoleRegistry
                            .Where(rr => rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                            .Any(rr => dbContext.UserRegistry
                                .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName)))
                )
                .FirstOrDefaultAsync(token);
        }

        public Task<List<int>> GetVisibleIdsActiveOnlyAsync(IReadOnlyCollection<int> ids,
            CancellationToken token = default)
        {
            if (ids.Count == 0)
            {
                return Task.FromResult(new List<int>());
            }

            return dbContext.Case
                .Where(w =>
                    tenantRegistryId.HasValue
                    && w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && (w.CaseWorkflow.EntityAnalysisModel.Deleted == 0 ||
                        w.CaseWorkflow.EntityAnalysisModel.Deleted == null)
                    && (w.CaseWorkflow.Deleted == 0 || w.CaseWorkflow.Deleted == null)
                    && (w.CaseWorkflowStatus.Deleted == 0 || w.CaseWorkflowStatus.Deleted == null)
                    && ids.Contains(w.Id)
                    && dbContext.CaseWorkflowStatusRole
                        .Where(r => r.CaseWorkflowStatusGuid == w.CaseWorkflowStatus.Guid
                                    && (r.Deleted == 0 || r.Deleted == null))
                        .Any(r => dbContext.RoleRegistry
                            .Where(rr => rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                            .Any(rr => dbContext.UserRegistry
                                .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName)))
                    && dbContext.CaseWorkflowRole
                        .Where(r => r.CaseWorkflowGuid == w.CaseWorkflow.Guid
                                    && (r.Deleted == 0 || r.Deleted == null))
                        .Any(r => dbContext.RoleRegistry
                            .Where(rr => rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                            .Any(rr => dbContext.UserRegistry
                                .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName)))
                )
                .Select(s => s.Id)
                .ToListAsync(token);
        }

        public async Task<IEnumerable<Case>> GetByExpiredAsync(CancellationToken token = default)
        {
            return await dbContext.Case.Where(w
                    => ((tenantRegistryId.HasValue
                         && w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId) ||
                        (userName == null && !tenantRegistryId.HasValue))
                       && (w.ClosedStatusId == 1 ||
                           w.ClosedStatusId == 2 ||
                           w.ClosedStatusId == 4)
                       && DateTime.UtcNow >= w.DiaryDate
                       && w.Diary == 1)
                .OrderBy(w => w.DiaryDate).Take(5000).ToListAsync(token).ConfigureAwait(false);
        }

        public async Task<Case> InsertAsync(Case model, CancellationToken token = default)
        {
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public async Task<Case> UpdateCaseAsync(Case model, CancellationToken token = default)
        {
            await dbContext.UpdateAsync(model, token: token);

            return model;
        }

        public Task<Case> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => w.Id == id
                            && (!tenantRegistryId.HasValue
                                || dbContext.CaseWorkflow.Any(a =>
                                    a.Guid == w.CaseWorkflowGuid
                                    && (a.Deleted == 0 || a.Deleted == null)
                                    && a.EntityAnalysisModel.TenantRegistryId == tenantRegistryId)))
                .FirstOrDefaultAsync(token);
        }

        public Task<List<Case>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken token = default)
        {
            if (ids.Count == 0)
            {
                return Task.FromResult(new List<Case>());
            }

            return dbContext.Case
                .Where(w => ids.Contains(w.Id)
                            && (!tenantRegistryId.HasValue
                                || dbContext.CaseWorkflow.Any(a =>
                                    a.Guid == w.CaseWorkflowGuid
                                    && (a.Deleted == 0 || a.Deleted == null)
                                    && a.EntityAnalysisModel.TenantRegistryId == tenantRegistryId)))
                .ToListAsync(token);
        }

        public Task<int> UpdateLockAsync(int id, byte? expectedLocked, string expectedLockedUser, byte? locked,
            string lockedUser, DateTime? lockedDate, CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => w.Id == id && w.Locked == expectedLocked && w.LockedUser == expectedLockedUser)
                .Set(s => s.Locked, locked)
                .Set(s => s.LockedUser, lockedUser)
                .Set(s => s.LockedDate, lockedDate)
                .UpdateAsync(token);
        }

        public Task<int> UpdateLegalHoldAsync(int id, string legalHoldReason, CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => w.Id == id && (w.LegalHold == null || w.LegalHold == 0))
                .Set(s => s.LegalHold, (byte?)1)
                .Set(s => s.LegalHoldReason, legalHoldReason)
                .Set(s => s.LegalHoldUser, userName)
                .Set(s => s.LegalHoldDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public Task<bool> ExistsByIdCaseWorkflowStatusGuidClosedStatusIdAsync(int id, Guid caseWorkflowStatusGuid,
            byte closedStatusId, CancellationToken token = default)
        {
            return dbContext.Case.AnyAsync(w => w.Id == id
                                                && w.CaseWorkflowStatusGuid == caseWorkflowStatusGuid
                                                && w.ClosedStatusId == closedStatusId, token);
        }

        public Task<int> UpdateCaseWorkflowStatusGuidAsync(int id, Guid expectedCaseWorkflowStatusGuid,
            byte expectedClosedStatusId, Guid caseWorkflowStatusGuid, CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => w.Id == id && w.CaseWorkflowStatusGuid == expectedCaseWorkflowStatusGuid
                                       && w.ClosedStatusId == expectedClosedStatusId)
                .Set(s => s.CaseWorkflowStatusGuid, caseWorkflowStatusGuid)
                .UpdateAsync(token);
        }

        public Task<int> UpdateLockClearedAsync(int id, CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => w.Id == id)
                .Set(s => s.Locked, (byte?)0)
                .Set(s => s.LockedUser, (string)null)
                .Set(s => s.LockedDate, (DateTime?)null)
                .UpdateAsync(token);
        }

        public Task<int> UpdateRiskRecheckByCaseWorkflowGuidOpenOnlyAsync(Guid caseWorkflowGuid,
            CaseRiskTrigger trigger,
            CancellationToken token = default)
        {
            return dbContext.Case
                .Where(c => c.CaseWorkflowGuid == caseWorkflowGuid && (c.ClosedStatusId == 0 || c.ClosedStatusId == 1))
                .Set(s => s.RiskCheckedDate, (DateTime?)null)
                .Set(s => s.RiskRecheckTriggerId, (byte?)trigger)
                .UpdateAsync(token);
        }

        public Task<int> UpdateRiskAsync(int id, CaseRiskAssessment assessment, double? riskValue,
            CancellationToken token = default)
        {
            return dbContext.Case.Where(c => c.Id == id)
                .Set(c => c.RiskLaneId, assessment.LaneId)
                .Set(c => c.RiskPriority, assessment.Priority)
                .Set(c => c.RiskLikelihoodProbability, assessment.LikelihoodProbability)
                .Set(c => c.RiskNextDeadlineDate, assessment.NextDeadlineDate)
                .Set(c => c.RiskValue, riskValue)
                .Set(c => c.RiskSequence, assessment.Sequence)
                .UpdateAsync(token);
        }

        public Task<int> UpdateRiskCheckedAsync(int id, DateTime riskCheckedDate, CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => w.Id == id)
                .Set(s => s.RiskCheckedDate, riskCheckedDate)
                .Set(s => s.RiskRecheckTriggerId, (byte?)null)
                .UpdateAsync(token);
        }

        public Task<int> UpdateRiskCheckedAsync(int id, DateTime? expectedRiskCheckedDate,
            byte? expectedRiskRecheckTriggerId, DateTime riskCheckedDate, CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => w.Id == id
                            && w.RiskCheckedDate == expectedRiskCheckedDate
                            && w.RiskRecheckTriggerId == expectedRiskRecheckTriggerId)
                .Set(s => s.RiskCheckedDate, riskCheckedDate)
                .Set(s => s.RiskRecheckTriggerId, (byte?)null)
                .UpdateAsync(token);
        }

        public Task<int> UpdateQaSampleStatusIdAsync(int id, byte expectedQaSampleStatusId, byte qaSampleStatusId,
            DateTime? qaSampleDate, CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => w.Id == id && w.QaSampleStatusId == expectedQaSampleStatusId)
                .Set(s => s.QaSampleStatusId, qaSampleStatusId)
                .Set(s => s.QaSampleDate, qaSampleDate)
                .UpdateAsync(token);
        }

        public Task<List<string>> ListCaseKeyByCaseWorkflowGuidAsync(Guid caseWorkflowGuid, int take,
            CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => w.CaseWorkflowGuid == caseWorkflowGuid && w.CaseKey != null)
                .Select(s => s.CaseKey).Distinct().Take(take)
                .ToListAsync(token);
        }

        public Task<int> UpdateDiaryAsync(int id, DateTime diaryDate, byte diaryTypeId, string diaryUser,
            byte riskRecheckTriggerId, CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => w.Id == id && w.ClosedStatusId == 0)
                .Set(s => s.Diary, (byte?)1)
                .Set(s => s.DiaryDate, diaryDate)
                .Set(s => s.DiaryTypeId, diaryTypeId)
                .Set(s => s.DiaryUser, diaryUser)
                .Set(s => s.RiskCheckedDate, (DateTime?)null)
                .Set(s => s.RiskRecheckTriggerId, riskRecheckTriggerId)
                .UpdateAsync(token);
        }

        public Task<int> UpdateDiaryClearedAsync(int id, byte diaryTypeId, byte riskRecheckTriggerId,
            CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => w.Id == id && w.ClosedStatusId == 0 && w.Diary == 1)
                .Set(s => s.Diary, (byte?)0)
                .Set(s => s.DiaryTypeId, diaryTypeId)
                .Set(s => s.RiskCheckedDate, (DateTime?)null)
                .Set(s => s.RiskRecheckTriggerId, riskRecheckTriggerId)
                .UpdateAsync(token);
        }

        public Task<List<Case>> GetByCaseWorkflowGuidLockedOpenOnlyAsync(Guid caseWorkflowGuid,
            CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => w.CaseWorkflowGuid == caseWorkflowGuid
                            && (w.ClosedStatusId == 0 || w.ClosedStatusId == 1)
                            && w.Locked == 1 && w.LockedUser != null)
                .Select(s => new Case { Id = s.Id, LockedUser = s.LockedUser, LockedDate = s.LockedDate })
                .ToListAsync(token);
        }

        public Task<int> CountByCaseWorkflowGuidUnlockedOpenOnlyAsync(Guid caseWorkflowGuid,
            CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => w.CaseWorkflowGuid == caseWorkflowGuid
                            && (w.ClosedStatusId == 0 || w.ClosedStatusId == 1))
                .CountAsync(w => w.Locked != 1 || w.LockedUser == null, token);
        }

        public Task<List<Case>> GetByCaseWorkflowGuidClosedDateBetweenAsync(Guid caseWorkflowGuid, DateTime start,
            DateTime end, CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => w.CaseWorkflowGuid == caseWorkflowGuid
                            && w.ClosedStatusId == 3 && w.ClosedUser != null
                            && w.ClosedDate >= start && w.ClosedDate <= end)
                .Select(s => new Case
                {
                    Id = s.Id, ClosedUser = s.ClosedUser, CreatedDate = s.CreatedDate, ClosedDate = s.ClosedDate
                })
                .ToListAsync(token);
        }

        public Task<int> UpdateLockedUserAsync(int id, string expectedLockedUser, string lockedUser,
            DateTime lockedDate,
            CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => w.Id == id && w.Locked == 1 && w.LockedUser == expectedLockedUser
                            && (w.ClosedStatusId == 0 || w.ClosedStatusId == 1))
                .Set(s => s.Locked, (byte?)1)
                .Set(s => s.LockedUser, lockedUser)
                .Set(s => s.LockedDate, lockedDate)
                .UpdateAsync(token);
        }

        public Task<int> UpdateLockIfFreeOrHeldAsync(int id, string lockedUser, DateTime lockedDate,
            CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => w.Id == id
                            && (w.Locked == 0 || w.Locked == null || w.LockedUser == lockedUser)
                            && (w.ClosedStatusId == 0 || w.ClosedStatusId == 1))
                .Set(s => s.Locked, (byte)1)
                .Set(s => s.LockedUser, lockedUser)
                .Set(s => s.LockedDate, lockedDate)
                .UpdateAsync(token);
        }

        public Task<int> UpdateLegalHoldAsync(int id, byte? legalHold, string legalHoldReason, string legalHoldUser,
            DateTime legalHoldDate, byte? expectedLegalHold, string expectedLegalHoldReason,
            CancellationToken token = default)
        {
            var expected = expectedLegalHold ?? 0;

            return dbContext.Case
                .Where(w => w.Id == id && (w.LegalHold ?? 0) == expected
                                       && w.LegalHoldReason == expectedLegalHoldReason)
                .Set(s => s.LegalHold, legalHold)
                .Set(s => s.LegalHoldReason, legalHoldReason)
                .Set(s => s.LegalHoldUser, legalHoldUser)
                .Set(s => s.LegalHoldDate, legalHoldDate)
                .UpdateAsync(token);
        }

        public Task<int> UpdateChecklistReconciledDateAsync(int id, DateTime checklistReconciledDate,
            CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => w.Id == id)
                .Set(s => s.ChecklistReconciledDate, checklistReconciledDate)
                .UpdateAsync(token);
        }

        public Task<int> UpdateQaSampleStatusIdIfDifferentAsync(int id, byte qaSampleStatusId, DateTime qaSampleDate,
            CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => w.Id == id && w.QaSampleStatusId != qaSampleStatusId)
                .Set(s => s.QaSampleStatusId, qaSampleStatusId)
                .Set(s => s.QaSampleDate, qaSampleDate)
                .UpdateAsync(token);
        }

        public Task<int> UpdateSimilarityCheckedDateAsync(int id, DateTime similarityCheckedDate,
            CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => w.Id == id)
                .Set(s => s.SimilarityCheckedDate, similarityCheckedDate)
                .UpdateAsync(token);
        }

        public Task<List<Guid>> ListEntityAnalysisModelInstanceEntryGuidLockedByOtherUserAsync(
            IReadOnlyCollection<Guid> entityAnalysisModelInstanceEntryGuids, string lockedUser,
            CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => entityAnalysisModelInstanceEntryGuids.Contains(w.EntityAnalysisModelInstanceEntryGuid)
                            && w.Locked == 1 && w.LockedUser != null && w.LockedUser != lockedUser)
                .Select(s => s.EntityAnalysisModelInstanceEntryGuid)
                .ToListAsync(token);
        }

        public Task<Case> GetByCaseWorkflowGuidCaseKeyValueOrderByIdAsync(Guid caseWorkflowGuid,
            string caseKeyValue, CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => w.CaseWorkflowGuid == caseWorkflowGuid && w.CaseKeyValue == caseKeyValue)
                .OrderBy(o => o.Id)
                .FirstOrDefaultAsync(token);
        }

        public Task<Case> GetLatestByCaseWorkflowIdCaseKeyCaseKeyValueAsync(int caseWorkflowId,
            string caseKey, string caseKeyValue, CancellationToken token = default)
        {
            return dbContext.Case
                .Where(w => tenantRegistryId.HasValue
                            && w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && w.CaseWorkflow.Id == caseWorkflowId
                            && w.CaseKey == caseKey
                            && w.CaseKeyValue == caseKeyValue)
                .OrderByDescending(o => o.Id)
                .FirstOrDefaultAsync(token);
        }

        public Task<int> CountByCaseWorkflowGuidCaseKeyCaseKeyValueExceptIdOpenOnlyAsync(Guid caseWorkflowGuid,
            string caseKey, string caseKeyValue, int exceptId, CancellationToken token = default)
        {
            return dbContext.Case.CountAsync(w => w.CaseWorkflowGuid == caseWorkflowGuid
                                                  && w.CaseKey == caseKey
                                                  && w.CaseKeyValue == caseKeyValue
                                                  && w.Id != exceptId
                                                  && (w.ClosedStatusId == 0 || w.ClosedStatusId == 1), token);
        }
    }
}