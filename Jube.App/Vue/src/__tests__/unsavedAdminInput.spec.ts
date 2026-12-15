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

import { afterEach, describe, expect, it, vi } from 'vitest'
import { mountWith, stubApi, type Harness } from '../cases/checklist/__tests__/support'
import ErasurePage from '../erasure/ErasurePage.vue'
import ModelSynchronisation from '../integrity/ModelSynchronisation.vue'
import HeldPaymentSummary from '../models/holds/HeldPaymentSummary.vue'
import PlatformHoldPage from '../platformHold/PlatformHoldPage.vue'
import ReplayResultRecord from '../replay/ReplayResultRecord.vue'
import ResolutionPanel from '../resolution/ResolutionPanel.vue'
import { useConfirmStore } from '../stores/confirm'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
})

const me = { userName: 'alex', permissions: [44, 51, 78, 79], landlord: true }

function unsaved(): boolean {
  const event = new Event('beforeunload', { cancelable: true })
  window.dispatchEvent(event)

  return event.defaultPrevented
}

async function type(element: Element | null, value: string): Promise<void> {
  const input = element as HTMLInputElement

  expect(input).not.toBeNull()
  input.value = value
  input.dispatchEvent(new Event('input', { bubbles: true }))
  await harness!.settle()
}

async function click(testId: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLElement

  expect(element, testId).not.toBeNull()
  element.click()
  await harness!.settle()
}

async function expectTypedIsUnsaved(selector: string): Promise<void> {
  expect(unsaved()).toBe(false)
  await type(harness!.root.querySelector(selector), '2030-01-02T03:04')
  expect(unsaved()).toBe(true)
}

describe('unsaved administration input', () => {
  it('covers the erasure reason', async () => {
    api = stubApi([['GET', /\/api\/Me$/, () => ({ status: 200, body: me })]])
    harness = await mountWith(ErasurePage, {})

    await expectTypedIsUnsaved('[data-testid="erasure-reason"]')
  })

  it('covers a match note', async () => {
    api = stubApi([
      ['GET', /\/api\/Me$/, () => ({ status: 200, body: me })],
      [
        'POST',
        /\/api\/GraphEntityMatch$/,
        () => ({
          status: 200,
          body: [{ id: 1, decisionId: 1, sourceId: 1, posterior: 0.5, evidence: null }],
        }),
      ],
    ])
    harness = await mountWith(ResolutionPanel, {})

    await expectTypedIsUnsaved('[data-testid="resolution-1"] input')
  })

  it('covers the platform hold reason', async () => {
    api = stubApi([
      ['GET', /\/api\/Me$/, () => ({ status: 200, body: me })],
      ['GET', /\/api\/PlatformHold/, () => ({ status: 200, body: { held: false, nodes: [] } })],
    ])
    harness = await mountWith(PlatformHoldPage, {})

    await expectTypedIsUnsaved('[data-testid="platform-hold-reason-input"]')
  })

  it('covers a chosen synchronisation time', async () => {
    api = stubApi([
      [
        'GET',
        /\/api\/EntityAnalysisModelSynchronisationSchedule/,
        () => ({ status: 200, body: { scheduleDate: null } }),
      ],
    ])
    harness = await mountWith(ModelSynchronisation, {})

    await expectTypedIsUnsaved('[data-testid="sync-when"]')
  })

  it('covers a replay note', async () => {
    api = stubApi([
      [
        'GET',
        /\/Results$/,
        () => ({
          status: 200,
          body: {
            replay: null,
            withheld: 0,
            results: [
              {
                id: 4,
                caseId: 1,
                verdictId: 1,
                humanOutcomeId: 1,
                recommendedOutcomeId: 1,
                asOfDate: '2026-11-20T09:00:00Z',
                evidence: [],
                dispositionId: null,
              },
            ],
          },
        }),
      ],
    ])
    const { createMemoryHistory, createRouter } = await import('vue-router')
    const router = createRouter({
      history: createMemoryHistory(),
      routes: [
        { path: '/', component: {} },
        { path: '/cases/:caseId', name: 'caseDetail', component: {} },
      ],
    })

    await router.push('/')
    harness = await mountWith(ReplayResultRecord, { guid: 'g', resultId: 4 }, [], [router])

    await expectTypedIsUnsaved('[data-testid="replay-note"]')
  })

  it('covers a held payment reason and asks before Back drops it', async () => {
    harness = await mountWith(HeldPaymentSummary, {
      modelId: 1,
      canRequest: true,
      hold: {
        id: 1,
        entityAnalysisModelInstanceEntryGuid: 'e1',
        stateId: 1,
        legs: [],
        stampedDate: '2026-11-20T09:00:00Z',
        releaseHookName: 'hook',
        decision: null,
        request: null,
      },
    })

    await click('held-payment-refuse')
    await expectTypedIsUnsaved('[data-testid="held-payment-reason"]')

    const back = harness.byTestId('held-payment-reason')!.closest('fieldset')!

    back.querySelector('button')!.click()
    await harness.settle()
    useConfirmStore(harness.pinia).answer(false)
    await harness.settle()

    expect(unsaved()).toBe(true)
    expect(harness.byTestId('held-payment-reason')).not.toBeNull()
  })
})
