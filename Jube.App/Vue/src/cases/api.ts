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

import { useApi } from '../api/useApi'
import type {
  CaseAnalyticsSummary,
  CaseCount,
  CaseMatrix,
  CaseQaSample,
  CasePage,
  CaseSearchRequest,
  CaseSkim,
  CaseSummary,
  CaseWorkflowChoice,
  CreateCaseRequest,
} from './types'

export const casesApi = {
  workflows: () => useApi<CaseWorkflowChoice[]>('/api/CaseSearch/Workflows'),
  createStatuses: (caseWorkflowGuid: string) =>
    useApi<{ guid: string; name: string }[]>(
      `/api/CaseWorkflowStatus/ByCasesWorkflowGuidActiveOnly/${caseWorkflowGuid}`,
    ),
  caseKeys: (entityAnalysisModelGuid: string) =>
    useApi<string[]>(
      `/api/GetEntityAnalysisPotentialMultiPartStringNames/${entityAnalysisModelGuid}`,
    ),
  create: (request: CreateCaseRequest) =>
    useApi<{ id: number }>('/api/Case/CreateFromCaseKeyValue', { method: 'POST', body: request }),
  counts: (caseWorkflowGuid: string) =>
    useApi<CaseCount[]>(`/api/CaseSearch/Counts/${caseWorkflowGuid}`),
  page: (request: CaseSearchRequest) =>
    useApi<CasePage>('/api/CaseSearch/Run', { method: 'POST', body: request }),
  matrix: (request: CaseSearchRequest) =>
    useApi<CaseMatrix>('/api/CaseSearch/RiskMatrix', { method: 'POST', body: request }),
  skim: (request: CaseSearchRequest) =>
    useApi<CaseSkim>('/api/CaseSearch/Skim', { method: 'POST', body: request }),
  summary: (caseId: number, refresh = false) =>
    useApi<CaseSummary>(`/api/CaseSummary/${caseId}`, {
      query: { refresh: refresh || undefined },
    }),
  qaSample: (caseWorkflowGuid: string, from: string) =>
    useApi<{ qaSample: CaseQaSample }>('/api/CaseAnalytics/Summary', {
      method: 'POST',
      body: { caseWorkflowGuid, from },
    }),
  analyticsSince: (caseWorkflowGuid: string, from: string) =>
    useApi<CaseAnalyticsSummary>('/api/CaseAnalytics/Summary', {
      method: 'POST',
      body: { caseWorkflowGuid, from },
    }),
  analytics: (caseWorkflowGuid: string) =>
    useApi<CaseAnalyticsSummary>('/api/CaseAnalytics/Summary', {
      method: 'POST',
      body: { caseWorkflowGuid },
    }),
}
