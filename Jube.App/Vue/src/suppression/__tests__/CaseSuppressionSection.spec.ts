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

import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import { createMemoryHistory, createRouter } from 'vue-router'
import {
  installDialogStubs,
  mountWith,
  stubApi,
  view,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import CanvasPlacementsHarness from '../../cases/detail/__tests__/CanvasPlacementsHarness.vue'
import { record } from '../../cases/detail/__tests__/caseActionsSupport'
import type { CaseDetail } from '../../cases/detail/types'
import CaseSuppressionSection from '../CaseSuppressionSection.vue'

let allowRequest = true
let lockedUser: string | null = null

const routes = (): StubRoute[] => [
  [
    'GET',
    /^\/api\/Me$/,
    () => ({ status: 200, body: { userName: 'alex', permissions: [2], landlord: false } }),
  ],
  ['GET', /^\/api\/CaseChecklist\/9041$/, () => ({ status: 200, body: view([]) })],
  [
    'GET',
    /^\/api\/CaseAnalystAssessment\/ByCaseId\/9041$/,
    () => ({ status: 200, body: { current: null, history: [] } }),
  ],
  ['GET', /CaseWorkflowForm\//, () => ({ status: 200, body: [] })],
  ['GET', /CaseWorkflowMacro\//, () => ({ status: 200, body: [] })],
  ['GET', /^\/api\/ProcessOffer\/ForCase\/9041$/, () => ({ status: 200, body: [] })],
  ['GET', /^\/api\/ProcessTask$/, () => ({ status: 200, body: [] })],
  ['GET', /\/api\/ProcessInstance/, () => ({ status: 200, body: [] })],
  ['GET', /\/api\/ProcessDecision/, () => ({ status: 200, body: [] })],
  ['GET', /^\/api\/CaseSuppression\/ByCase\/9041$/, () => ({ status: 200, body: [] })],
  ['POST', /^\/api\/CaseSuppressionCandidates\/InForce$/, () => ({ status: 200, body: [] })],
  ['GET', /^\/api\/CaseSuppression\/Awaiting/, () => ({ status: 200, body: [] })],
  ['POST', /^\/api\/CaseSuppression\/Awaiting/, () => ({ status: 200, body: [] })],
]

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

beforeEach(() => {
  installDialogStubs()
  allowRequest = true
  lockedUser = null
})

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

async function pageRouter() {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/', component: { template: '<div></div>' } }],
  })

  await router.push('/')
  await router.isReady()

  return router
}

async function mount(): Promise<Harness> {
  stub = stubApi(routes())

  const router = await pageRouter()

  harness = await mountWith(
    CanvasPlacementsHarness,
    {
      detail: {
        ...record,
        caseKey: 'AccountId',
        caseKeyValue: 'A-1',
        locked: lockedUser !== null,
        lockedUser,
      } as unknown as CaseDetail,
      row: null,
      userName: 'alex',
      target: CaseSuppressionSection,
      targetProps: { caseId: 9041 },
      allow: { canSuppress: allowRequest },
    },
    [],
    [router],
  )
  await harness.settle()
  await harness.settle()

  return harness
}

function launcher(): HTMLButtonElement | null {
  return harness!.byTestId('case-launch-overrides-overrides') as HTMLButtonElement | null
}

describe('overrides band launcher', () => {
  it('puts the Overrides launcher in the header row of the band and opens the lightbox', async () => {
    await mount()

    const button = launcher()!

    expect(button).not.toBeNull()
    expect(harness!.byTestId('case-suppressions')!.contains(button)).toBe(true)
    expect(button.closest('div.justify-between')?.querySelector('h3')).not.toBeNull()

    button.click()
    await harness!.settle()

    expect(harness!.byTestId('case-overrides-dialog')?.hasAttribute('open')).toBe(true)
  })

  it('draws no launcher when the viewer may not request an override and none awaits them', async () => {
    allowRequest = false

    await mount()

    expect(launcher()).toBeNull()
    expect(harness!.byTestId('case-suppressions')).not.toBeNull()
  })

  it('draws nothing and does not fail outside the Case page provider', async () => {
    stub = stubApi(routes())
    harness = await mountWith(CaseSuppressionSection, { caseId: 9041 }, [], [await pageRouter()])
    await harness.settle()

    expect(launcher()).toBeNull()
    expect(harness.byTestId('case-suppressions')).not.toBeNull()
  })
})
