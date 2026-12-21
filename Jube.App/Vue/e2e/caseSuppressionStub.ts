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

import { type Page } from '@playwright/test'
import { me } from './hierarchyStub'

export const noMarks = (text: string) => text.replace(/[\u2068\u2069]/g, '')

export const workflow = '11111111-1111-1111-1111-111111111111'
export const model = '66666666-6666-6666-6666-666666666666'

export const counts = {
  countInCase: 14,
  firstSeenDate: '2026-10-02T00:00:00Z',
  lastSeenDate: '2026-10-29T00:00:00Z',
  widerCountStateId: 1,
  widerTransactions: 230,
  widerKeys: 213,
  widerCapped: false,
}

export const caseDetail = {
  id: 9041,
  entityAnalysisModelInstanceEntryGuid: '33333333-3333-3333-3333-333333333333',
  diaryDate: '2026-10-25T09:00:00Z',
  caseWorkflowGuid: workflow,
  caseWorkflowStatusGuid: '22222222-2222-2222-2222-222222222222',
  createdDate: '2026-10-20T09:00:00Z',
  locked: true,
  lockedUser: 'alex',
  lockedDate: '2026-10-24T09:00:00Z',
  closedStatusId: 0,
  closedDate: '2026-10-24T09:00:00Z',
  closedUser: null,
  caseKey: 'AccountId',
  diary: false,
  diaryUser: null,
  rating: 3,
  caseKeyValue: 'ACC-441',
  foreColor: null,
  backColor: null,
  formattedPayload: [],
  activation: [],
  enableVisualisation: false,
  entityAnalysisModelId: 1,
}

export function suppression(patch: Record<string, unknown> = {}) {
  return {
    id: 5,
    caseId: 9041,
    caseKey: 'AccountId',
    caseKeyValue: 'ACC-441',
    overrideKey: 'IpAddress',
    overrideKeyValue: '10.0.0.1',
    pathId: 2,
    reason: 'A shared office address',
    expiryDate: '2099-12-02T00:00:00Z',
    stateId: 1,
    standingId: 1,
    sourceId: 1,
    version: 1,
    approvalsRequired: 1,
    approvalsRecorded: 0,
    canDecide: true,
    canApprove: true,
    decideBlockId: 0,
    applyBlockId: 0,
    applyBlockPermissionId: null,
    canRetract: false,
    canResubmit: false,
    then: counts,
    now: { ...counts, countInCase: 15 },
    targets: [
      {
        id: 1,
        entityAnalysisModelGuid: model,
        entityAnalysisModelName: 'Retail',
        ruleName: 'Velocity 9d',
        overrideKindId: 0,
        appliedOverrideId: null,
        appliedDate: null,
        standingId: 1,
      },
    ],
    transactions: [{ id: 1, archiveId: 71, referenceDate: '2026-10-21T09:00:00Z', laneKey: null }],
    approvals: [],
    createdUser: 'sam',
    createdDate: '2026-10-21T09:00:00Z',
    decidedUser: null,
    decidedDate: null,
    ...patch,
  }
}

export async function stub(
  page: Page,
  options: { permissions?: number[]; items?: unknown[] } = {},
) {
  const decisions: { path: string; body: Record<string, unknown> }[] = []
  const requests: Record<string, unknown>[] = []
  const items = options.items ?? [suppression()]

  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await page.route('**/api/Me', (route) =>
    route.fulfill({
      json: { ...me, userName: 'alex', permissions: options.permissions ?? [1, 2, 70] },
    }),
  )
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/CaseSearch/Workflows', (route) =>
    route.fulfill({ json: [{ guid: workflow, name: 'AML structuring', modelName: 'Retail' }] }),
  )
  await page.route('**/api/GetCaseByIdQuery/*', (route) => route.fulfill({ json: caseDetail }))
  await page.route('**/api/CaseSuppression/Awaiting**', (route) => route.fulfill({ json: items }))
  await page.route(/\/api\/CaseSuppression\/ByCase\/9041/, (route) =>
    route.fulfill({ json: items }),
  )
  await page.route(/\/api\/CaseSuppression\/\d+$/, (route) => route.fulfill({ json: items[0] }))
  await page.route('**/api/CaseSuppression/Approve', (route) => {
    decisions.push({ path: 'Approve', body: route.request().postDataJSON() })

    return route.fulfill({ json: suppression({ stateId: 2, standingId: 2 }) })
  })
  await page.route('**/api/CaseSuppression/Reject', (route) => {
    decisions.push({ path: 'Reject', body: route.request().postDataJSON() })

    return route.fulfill({ json: suppression({ stateId: 3, standingId: 3 }) })
  })
  await page.route('**/api/CaseSuppression', (route) => {
    if (route.request().method() !== 'POST') return route.fallback()

    requests.push(route.request().postDataJSON())

    return route.fulfill({ json: suppression() })
  })
  await page.route(/\/api\/CaseSuppressionCandidates\/Keys/, (route) =>
    route.fulfill({
      json: [
        { name: 'AccountId', isCaseKey: true, enabled: false, reason: 'KeyNotOverrideEnabled' },
        { name: 'IpAddress', isCaseKey: false, enabled: true, reason: null },
      ],
    }),
  )
  await page.route(/\/api\/CaseSuppressionCandidates\/Values/, (route) =>
    route.fulfill({
      json: [
        {
          value: '10.0.0.1',
          count: 14,
          firstSeenDate: '2026-10-02T00:00:00Z',
          lastSeenDate: '2026-10-29T00:00:00Z',
          lanes: [{ laneKey: '', laneValue: 'ACC-441', count: 14 }],
          widerCountStateId: 1,
          widerTransactions: 230,
          widerKeys: 213,
          widerCapped: false,
        },
        {
          value: '192.0.2.9',
          count: 2,
          firstSeenDate: null,
          lastSeenDate: null,
          lanes: [],
          widerCountStateId: 2,
          widerTransactions: null,
          widerKeys: null,
          widerCapped: false,
        },
      ],
    }),
  )
  await page.route(/\/api\/CaseSuppressionCandidates\/Transactions/, (route) =>
    route.fulfill({
      json: [
        {
          archiveId: 71,
          referenceDate: '2026-10-21T09:00:00Z',
          responseElevation: 12,
          activationCount: 1,
          activations: 'Velocity 9d',
          laneKey: null,
        },
        {
          archiveId: 72,
          referenceDate: '2026-10-22T09:00:00Z',
          responseElevation: 0,
          activationCount: 0,
          activations: '',
          laneKey: null,
        },
      ],
    }),
  )
  await page.route(/\/api\/CaseSuppressionCandidates\/InForce/, (route) =>
    route.fulfill({
      json: [
        {
          id: 3,
          isRule: false,
          overrideKey: 'IpAddress',
          overrideKeyValue: '192.0.2.9',
          entityAnalysisModelName: 'Retail',
          ruleName: null,
          overrideKindId: 0,
          expiryDate: null,
          createdUser: 'Administrator',
          createdDate: '2026-09-01T00:00:00Z',
          originCaseId: null,
        },
      ],
    }),
  )
  await page.route(/\/api\/CaseSuppressionCandidates\/ReasonDraft/, (route) =>
    route.fulfill({
      json: {
        reason: 'Suppress Retail for IpAddress 10.0.0.1: seen in 14 transactions on C-9041.',
      },
    }),
  )

  return { decisions, requests }
}
