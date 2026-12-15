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
} from '../../checklist/__tests__/support'
import CaseDecide from './CaseActionsHarness.vue'
import type { CaseDetail } from '../types'

const record = {
  id: 9041,
  caseWorkflowGuid: 'workflow',
  caseWorkflowStatusGuid: 'a',
  locked: true,
  lockedUser: 'sam',
  closedStatusId: 0,
  rating: 0,
  diary: false,
  diaryDate: null,
}

const materialTiles = [
  'case-decide-tab-status',
  'case-close',
  'case-decide-tab-macro',
  'case-decide-tab-form',
]
const annotationTiles = ['case-decide-tab-note', 'case-decide-tab-research']

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

beforeEach(() => installDialogStubs())

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

async function mount(options: {
  permissions: number[]
  detail?: Partial<CaseDetail>
  userName?: string
  takeOver?: { status: number; body: unknown }
}): Promise<Harness> {
  const routes = [
    [
      'GET',
      /^\/api\/Me$/,
      () => ({ status: 200, body: { userName: 'alex', permissions: options.permissions } }),
    ],
    ['GET', /^\/api\/CaseChecklist\/9041$/, () => ({ status: 200, body: view([]) })],
    [
      'GET',
      /CaseWorkflowMacro\//,
      () => ({ status: 200, body: [{ id: 7, name: 'Escalate', description: 'Escalates' }] }),
    ],
    [
      'GET',
      /CaseWorkflowForm\//,
      () => ({ status: 200, body: [{ id: 4, name: 'Customer contact' }] }),
    ],
    [
      'POST',
      /^\/api\/CaseSupervision\/TakeOver$/,
      () => options.takeOver ?? { status: 200, body: { previousHolder: 'sam' } },
    ],
  ] satisfies StubRoute[]

  stub = stubApi(routes)

  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/', component: { template: '<div></div>' } }],
  })

  await router.push('/')
  await router.isReady()

  return mountWith(
    CaseDecide,
    {
      detail: { ...record, ...options.detail } as unknown as CaseDetail,
      row: null,
      userName: options.userName ?? 'alex',
    },
    [],
    [router],
  )
}

function tile(testid: string): HTMLButtonElement | null {
  return harness!.byTestId(testid) as HTMLButtonElement | null
}

describe('CaseDecide owner and take over', () => {
  it('offers Take and no take over when nobody holds the case', async () => {
    harness = await mount({ permissions: [18], detail: { locked: false, lockedUser: null } })
    await harness.settle()

    expect(tile('case-take')).not.toBeNull()
    expect(tile('case-takeover')).toBeNull()
    expect(tile('case-decide-tab-status')!.disabled).toBe(false)
    expect(harness.root.textContent).not.toContain('Held by sam')
  })

  it('offers Release and no take over when the user holds the case, with every tile enabled', async () => {
    harness = await mount({ permissions: [18], detail: { lockedUser: 'alex' } })
    await harness.settle()

    expect(tile('case-release')).not.toBeNull()
    expect(tile('case-takeover')).toBeNull()

    for (const id of [...materialTiles, ...annotationTiles]) {
      expect(tile(id)!.disabled).toBe(false)
    }
  })

  it('offers an enabled Take over to a user with permission 18 when someone else holds the case', async () => {
    harness = await mount({ permissions: [18] })
    await harness.settle()

    expect(tile('case-takeover')!.disabled).toBe(false)
    expect(harness.byTestId('case-takeover-needs')).toBeNull()
    expect(tile('case-decide-tab-status')!.textContent).toContain('Held by sam')
    expect(tile('case-close')!.textContent).toContain('Held by sam')
  })

  it('keeps the annotation tiles enabled and free of the held state while another user holds the case', async () => {
    harness = await mount({ permissions: [18] })
    await harness.settle()

    for (const id of annotationTiles) {
      expect(tile(id)!.disabled).toBe(false)
      expect(tile(id)!.textContent).not.toContain('Held by sam')
    }
  })

  it('shows Take over disabled with the permission named, not hidden, when permission 18 is missing', async () => {
    harness = await mount({ permissions: [1] })
    await harness.settle()

    expect(tile('case-takeover')!.disabled).toBe(true)
    expect(harness.byTestId('case-takeover-needs')!.textContent).toContain(
      'Read Write Case Workflow',
    )

    for (const id of materialTiles) {
      expect(tile(id)!.disabled).toBe(true)
    }

    for (const id of annotationTiles) {
      expect(tile(id)!.disabled).toBe(false)
    }
  })

  it('offers no take over on a closed case', async () => {
    harness = await mount({ permissions: [18], detail: { closedStatusId: 3 } })
    await harness.settle()

    expect(tile('case-takeover')).toBeNull()
  })

  it('opens the take over dialog from a material tile and needs a reason before it sends', async () => {
    harness = await mount({ permissions: [18] })
    await harness.settle()

    tile('case-decide-tab-status')!.click()
    await harness.settle()

    expect(harness.byTestId('case-takeover-dialog')!.hasAttribute('open')).toBe(true)
    expect(harness.byTestId('case-takeover-stays')!.textContent).toContain('sam')

    const confirm = tile('case-takeover-confirm')!

    expect(confirm.disabled).toBe(true)

    const reason = harness.byTestId('case-takeover-reason') as HTMLTextAreaElement

    reason.value = 'Analyst is on leave'
    reason.dispatchEvent(new Event('input', { bubbles: true }))
    await harness.settle()

    expect(confirm.disabled).toBe(false)

    confirm.click()
    await harness.settle()

    const post = stub!.calls.find((call) => call.path === '/api/CaseSupervision/TakeOver')

    expect(post!.body).toEqual({ caseId: 9041, reason: 'Analyst is on leave' })
  })

  it('keeps the take over in the footer, last, and shows a refusal in the lightbox', async () => {
    harness = await mount({
      permissions: [18],
      takeOver: { status: 409, body: { message: 'The case is no longer held.' } },
    })
    await harness.settle()
    tile('case-decide-tab-status')!.click()
    await harness.settle()

    const confirm = tile('case-takeover-confirm')!

    expect([...confirm.closest('footer')!.querySelectorAll('button')].at(-1)).toBe(confirm)

    const reason = harness.byTestId('case-takeover-reason') as HTMLTextAreaElement

    reason.value = 'Analyst is on leave'
    reason.dispatchEvent(new Event('input', { bubbles: true }))
    await harness.settle()
    confirm.click()
    await harness.settle()

    expect(harness.byTestId('case-takeover-dialog')!.textContent).toContain(
      'The case is no longer held.',
    )
    expect(harness.byTestId('case-takeover-dialog')!.hasAttribute('open')).toBe(true)
  })
})
