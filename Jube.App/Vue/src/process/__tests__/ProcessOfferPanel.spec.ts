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
import {
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import ProcessOfferPanel from '../ProcessOfferPanel.vue'
import { kindStatus, kindWorkflow } from '../bindingApi'

const me = vi.fn()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-offer-panel-test'], queryFn: () => me() },
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

const guid = 'a3333333-3333-3333-3333-333333333333'

const definitions = [
  {
    id: 1,
    definitionKey: 'request-information',
    kind: 1,
    name: 'Request information',
    latestVersionNumber: 1,
    latestStatus: 3,
    approvedVersionNumber: 1,
  },
  {
    id: 2,
    definitionKey: 'escalate',
    kind: 1,
    name: 'Escalate',
    latestVersionNumber: 1,
    latestStatus: 3,
    approvedVersionNumber: 1,
  },
  {
    id: 3,
    definitionKey: 'draft-one',
    kind: 1,
    name: 'Draft',
    latestVersionNumber: 1,
    latestStatus: 1,
    approvedVersionNumber: null,
  },
  {
    id: 5,
    definitionKey: 'sign-off',
    kind: 1,
    name: 'Sign off',
    latestVersionNumber: 1,
    latestStatus: 3,
    approvedVersionNumber: 1,
    processTypeId: 2,
  },
  {
    id: 4,
    definitionKey: 'a-decision',
    kind: 2,
    name: 'Decision table',
    latestVersionNumber: 1,
    latestStatus: 3,
    approvedVersionNumber: 1,
  },
]

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  vi.clearAllMocks()
})

async function mount(
  kind: number,
  offers: object[],
  permissions: number[] = [85],
): Promise<Harness> {
  me.mockResolvedValue({ userName: 'x', permissions, landlord: false })

  const routes = [
    [
      'GET',
      /^\/api\/ProcessOffer\/ByEntityKindEntityGuid\//,
      () => ({ status: 200, body: offers }),
    ],
    ['GET', /^\/api\/ProcessDefinition$/, () => ({ status: 200, body: definitions })],
    [
      'PUT',
      /^\/api\/ProcessOffer$/,
      (call) => ({
        status: 200,
        body: (call.body as { definitionKeys: string[] }).definitionKeys.map(
          (definitionKey, index) => ({
            id: index + 1,
            definitionKey,
            definitionName: definitionKey,
            sortOrder: index,
          }),
        ),
      }),
    ],
  ] satisfies StubRoute[]

  api = stubApi(routes)

  return mountWith(ProcessOfferPanel, { kind, guid })
}

const offers = [
  { id: 2, definitionKey: 'escalate', definitionName: 'Escalate', sortOrder: 1 },
  {
    id: 1,
    definitionKey: 'request-information',
    definitionName: 'Request information',
    sortOrder: 0,
  },
]

function names(): string[] {
  return [...harness!.root.querySelectorAll('[data-testid^="offer-row-"] span')].map((node) =>
    node.textContent!.trim(),
  )
}

async function click(testId: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLElement

  expect(element, testId).not.toBeNull()
  element.click()
  await harness!.settle()
}

describe('ProcessOfferPanel', () => {
  it('offers a process with no type to a case and never an approval process', async () => {
    harness = await mount(kindStatus, [])
    await harness.settle()

    const values = [...harness.root.querySelectorAll('option')].map((option) => option.value)

    expect(values).toContain('escalate')
    expect(values).not.toContain('sign-off')
  })

  it('is hidden without permission 85 and does not ask for the list', async () => {
    harness = await mount(kindStatus, offers, [82])

    expect(harness.byTestId('offer-panel')).toBeNull()
    expect(api!.calls.some((call) => call.path.startsWith('/api/ProcessOffer'))).toBe(false)
  })

  it('asks for the offers of the status and lists them by name in their saved order', async () => {
    harness = await mount(kindStatus, offers)

    expect(
      api!.calls.some((call) => call.path === `/api/ProcessOffer/ByEntityKindEntityGuid/3/${guid}`),
    ).toBe(true)
    expect(harness.root.textContent).toContain('Processes offered to analysts')
    expect(names()).toEqual(['Request information', 'Escalate'])
  })

  it('labels a case workflow record as the default and asks with entity kind 4', async () => {
    harness = await mount(kindWorkflow, [])

    expect(
      api!.calls.some((call) => call.path === `/api/ProcessOffer/ByEntityKindEntityGuid/4/${guid}`),
    ).toBe(true)
    expect(harness.root.textContent).toContain('Processes offered to analysts')
    expect(harness.byTestId('offer-empty')).not.toBeNull()
  })

  it('moves a process up and down and removes one, each with an accessible name', async () => {
    harness = await mount(kindStatus, offers)

    expect(harness.byTestId('offer-up-request-information')!.getAttribute('aria-label')).toBe(
      'Move Request information up',
    )
    expect((harness.byTestId('offer-up-request-information') as HTMLButtonElement).disabled).toBe(
      true,
    )
    expect((harness.byTestId('offer-down-escalate') as HTMLButtonElement).disabled).toBe(true)

    await click('offer-up-escalate')

    expect(names()).toEqual(['Escalate', 'Request information'])

    await click('offer-down-escalate')

    expect(names()).toEqual(['Request information', 'Escalate'])
    expect(harness.byTestId('offer-remove-escalate')!.getAttribute('aria-label')).toBe(
      'Remove Escalate',
    )

    await click('offer-remove-request-information')

    expect(names()).toEqual(['Escalate'])
  })

  it('adds only approved BPMN processes that are not already listed', async () => {
    harness = await mount(kindStatus, [offers[1]!])

    const picker = harness.byTestId('offer-add') as HTMLSelectElement

    expect(picker.getAttribute('aria-label')).toBe('Add a process')
    expect(Array.from(picker.options).map((option) => option.value)).toEqual(['', 'escalate'])

    picker.value = 'escalate'
    picker.dispatchEvent(new Event('change', { bubbles: true }))
    await harness.settle()

    expect(names()).toEqual(['Request information', 'Escalate'])
    expect(
      Array.from((harness.byTestId('offer-add') as HTMLSelectElement).options).map(
        (option) => option.value,
      ),
    ).toEqual([''])
  })

  it('saves the whole list in the shown order with a PUT and says so', async () => {
    harness = await mount(kindStatus, offers)
    await click('offer-up-escalate')
    await click('offer-save')

    const put = api!.calls.find((call) => call.method === 'PUT')

    expect(put?.path).toBe('/api/ProcessOffer')
    expect(put?.body).toEqual({
      entityKind: 3,
      entityGuid: guid,
      definitionKeys: ['escalate', 'request-information'],
    })
  })
})

function unloadBlocked(): boolean {
  const event = new Event('beforeunload', { cancelable: true })
  window.dispatchEvent(event)

  return event.defaultPrevented
}

describe('ProcessOfferPanel unsaved order', () => {
  it('counts a reorder as unsaved until it is reverted or saved', async () => {
    harness = await mount(kindStatus, offers)

    expect(unloadBlocked()).toBe(false)

    await click('offer-up-escalate')

    expect(unloadBlocked()).toBe(true)

    await click('offer-down-escalate')

    expect(unloadBlocked()).toBe(false)

    await click('offer-up-escalate')
    await click('offer-save')

    expect(unloadBlocked()).toBe(false)
  })
})
