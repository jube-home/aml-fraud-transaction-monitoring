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

import {afterEach, describe, expect, it, vi} from 'vitest'
import {mountWith, stubApi, type Harness, type StubRoute} from '../../cases/checklist/__tests__/support'
import ProcessBindingPanel from '../ProcessBindingPanel.vue'
import {blankBinding} from '../bindingApi'

const me = vi.fn()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: {queryKey: ['me-binding-test'], queryFn: () => me()},
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

const guid = 'f1111111-1111-1111-1111-111111111111'

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  vi.clearAllMocks()
})

const definitionsRoute: StubRoute = [
  'GET',
  /\/api\/ProcessDefinition$/,
  () => ({
    status: 200,
    body: [
      {id: 1, definitionKey: 'review', kind: 1, name: 'Review a case', latestVersionNumber: 1, latestStatus: 3, approvedVersionNumber: 1, createdUser: 'a'},
      {id: 2, definitionKey: 'reopen-review', kind: 1, name: 'Review a reopening', latestVersionNumber: 1, latestStatus: 3, approvedVersionNumber: 1, createdUser: 'a'},
      {id: 3, definitionKey: 'hold', kind: 1, name: 'Hold', latestVersionNumber: 1, latestStatus: 3, approvedVersionNumber: 1, createdUser: 'a'},
      {id: 4, definitionKey: 'close-review', kind: 1, name: 'Review a closure', latestVersionNumber: 1, latestStatus: 3, approvedVersionNumber: 1, createdUser: 'a'},
      {id: 5, definitionKey: 'approval-review', kind: 1, name: 'Approve a change', latestVersionNumber: 1, latestStatus: 3, approvedVersionNumber: 1, createdUser: 'a'},
      {id: 6, definitionKey: 'draft-only', kind: 1, name: 'Draft only', latestVersionNumber: 1, latestStatus: 1, approvedVersionNumber: null, createdUser: 'a'},
      {id: 7, definitionKey: 'routing', kind: 2, name: 'Routing table', latestVersionNumber: 1, latestStatus: 3, approvedVersionNumber: 1, createdUser: 'a'},
    ],
  }),
]

async function pick(value: string): Promise<void> {
  const select = harness!.byTestId('binding-process') as HTMLSelectElement

  select.value = value
  select.dispatchEvent(new Event('change', {bubbles: true}))
  await harness!.settle()
}

async function click(testId: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLElement

  expect(element, testId).not.toBeNull()
  element.click()
  await harness!.settle()
}

describe('ProcessBindingPanel', () => {
  it('shows nothing and loads nothing for someone without permission 85', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [82], landlord: false})
    api = stubApi([])
    harness = await mountWith(ProcessBindingPanel, {kind: 1, guid, decision: 0})

    expect(harness.byTestId('binding-panel')).toBeNull()
    expect(api.calls.filter((c) => c.path.startsWith('/api/ProcessBinding'))).toEqual([])
  })

  it('offers an empty binding that is saved with the trimmed process key', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [85], landlord: false})
    api = stubApi([
      definitionsRoute,
      ['GET', /\/api\/ProcessBinding\/1\/f1111111-1111-1111-1111-111111111111\?decision=0$/, () => ({status: 204})],
      ['POST', /\/api\/ProcessBinding$/, () => ({status: 200, body: {...blankBinding(1, guid, 0), id: 3, definitionKey: 'review'}})],
    ])
    harness = await mountWith(ProcessBindingPanel, {kind: 1, guid, decision: 0})

    expect((harness.byTestId('binding-save') as HTMLButtonElement).disabled).toBe(true)
    expect(harness.byTestId('binding-remove')).toBeNull()

    await pick('review')
    await harness.settle()
    await click('binding-save')

    const posted = api.calls.find((c) => c.method === 'POST')

    expect(posted?.body).toMatchObject({entityKind: 1, entityGuid: guid, definitionKey: 'review', mode: 1, enabled: true})
  })

  it('offers a case workflow a deciding process for reopening, saved as mode 2 decision 3 without the re-entry option', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [85], landlord: false})
    api = stubApi([
      definitionsRoute,
      ['GET', /\/api\/ProcessBinding\/4\/f1111111-1111-1111-1111-111111111111\?decision=3$/, () => ({status: 204})],
      ['POST', /\/api\/ProcessBinding$/, () => ({status: 200, body: {...blankBinding(4, guid, 3), id: 5, definitionKey: 'reopen-review'}})],
    ])
    harness = await mountWith(ProcessBindingPanel, {kind: 4, guid, decision: 3})

    expect(harness.byTestId('binding-reentrant')).toBeNull()

    await pick('reopen-review')
    await harness.settle()
    await click('binding-save')

    expect(api.calls.find((c) => c.method === 'POST')?.body).toMatchObject({
      entityKind: 4,
      entityGuid: guid,
      definitionKey: 'reopen-review',
      mode: 2,
      decision: 3,
    })
  })

  it('saves a start binding with its completion policy and a decision with its expiry', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [85], landlord: false})
    api = stubApi([
      definitionsRoute,
      ['GET', /\/api\/ProcessBinding\/3\//, () => ({status: 204})],
      ['POST', /\/api\/ProcessBinding$/, () => ({status: 200, body: {...blankBinding(3, guid, 0), id: 9}})],
    ])
    harness = await mountWith(ProcessBindingPanel, {kind: 3, guid, decision: 0})

    expect(harness.byTestId('binding-expire')).toBeNull()

    const policy = harness.byTestId('binding-policy') as HTMLSelectElement

    expect(Array.from(policy.options).map((o) => o.value)).toEqual(['0', '1', '2'])

    policy.value = '2'
    policy.dispatchEvent(new Event('change', {bubbles: true}))

    await pick('hold')
    await harness.settle()
    await click('binding-save')

    expect(api.calls.find((c) => c.method === 'POST')?.body).toMatchObject({completionPolicy: 2, expireAfterHours: null})
  })

  it('offers an expiry only to a process that decides and sends it as a number', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [85], landlord: false})
    api = stubApi([
      definitionsRoute,
      ['GET', /\/api\/ProcessBinding\/4\//, () => ({status: 204})],
      ['POST', /\/api\/ProcessBinding$/, () => ({status: 200, body: {...blankBinding(4, guid, 1), id: 4}})],
    ])
    harness = await mountWith(ProcessBindingPanel, {kind: 4, guid, decision: 1})

    expect(harness.byTestId('binding-policy')).toBeNull()

    const hours = harness.byTestId('binding-expire') as HTMLInputElement

    hours.value = '24'
    hours.dispatchEvent(new Event('input', {bubbles: true}))

    await pick('close-review')
    await harness.settle()
    await click('binding-save')

    expect(api.calls.find((c) => c.method === 'POST')?.body).toMatchObject({expireAfterHours: 24, completionPolicy: 0})
  })

  it('takes the approvals of a model with a reviewer count and a switch for the ordinary buttons and never an expiry', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [85], landlord: false})
    api = stubApi([
      definitionsRoute,
      ['GET', /\/api\/ProcessBinding\/6\//, () => ({status: 204})],
      ['POST', /\/api\/ProcessBinding$/, () => ({status: 200, body: {...blankBinding(6, guid, 9), id: 5}})],
    ])
    harness = await mountWith(ProcessBindingPanel, {kind: 6, guid, decision: 9})

    expect(harness.byTestId('binding-expire')).toBeNull()

    const required = harness.byTestId('binding-required') as HTMLInputElement

    required.value = '2'
    required.dispatchEvent(new Event('input', {bubbles: true}))

    const outside = harness.byTestId('binding-outside') as HTMLInputElement

    outside.click()

    await pick('approval-review')
    await harness.settle()
    await click('binding-save')

    expect(api.calls.find((c) => c.method === 'POST')?.body).toMatchObject({
      entityKind: 6,
      decision: 9,
      mode: 2,
      requiredApprovers: 2,
      allowOutside: false,
      expireAfterHours: null,
    })
  })

  it('offers only approved BPMN processes by name with the key as the title, and keeps a saved key that is not among them', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [85], landlord: false})
    api = stubApi([
      definitionsRoute,
      [
        'GET',
        /\/api\/ProcessBinding\/3\//,
        () => ({status: 200, body: {...blankBinding(3, guid, 0), id: 8, definitionKey: 'retired-process'}}),
      ],
    ])
    harness = await mountWith(ProcessBindingPanel, {kind: 3, guid, decision: 0})

    const select = harness.byTestId('binding-process') as HTMLSelectElement
    const options = Array.from(select.options).filter((o) => o.value !== '')

    expect(options.map((o) => o.value)).toEqual([
      'retired-process', 'review', 'reopen-review', 'hold', 'close-review', 'approval-review',
    ])
    expect(options.find((o) => o.value === 'approval-review')?.textContent?.trim()).toBe('Approve a change')
    expect(options.find((o) => o.value === 'approval-review')?.title).toBe('approval-review')
    expect(options[0]?.textContent?.trim()).toBe('retired-process')
    expect(select.value).toBe('retired-process')
  })

  it('shows an existing binding and removes it', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [85], landlord: false})
    api = stubApi([
      definitionsRoute,
      [
        'GET',
        /\/api\/ProcessBinding\/3\/f1111111-1111-1111-1111-111111111111\?decision=0$/,
        () => ({status: 200, body: {...blankBinding(3, guid, 0), id: 8, definitionKey: 'on-status', entityName: 'Fraud / Review'}}),
      ],
      ['DELETE', /\/api\/ProcessBinding\/3\/f1111111-1111-1111-1111-111111111111\?decision=0$/, () => ({status: 204})],
    ])
    harness = await mountWith(ProcessBindingPanel, {kind: 3, guid, decision: 0})

    expect((harness.byTestId('binding-process') as HTMLSelectElement).value).toBe('on-status')

    await click('binding-remove')

    expect(api.calls.some((c) => c.method === 'DELETE')).toBe(true)
  })
})
