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
import {blankHook, hookIssues, toMapping, toRows} from '../hookApi'
import ProcessHooksPage from '../ProcessHooksPage.vue'

const me = vi.fn()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: {queryKey: ['me-hooks-test'], queryFn: () => me()},
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  vi.clearAllMocks()
})

const hook = {
  id: 4,
  name: 'On create',
  eventKind: 1,
  scopeId: null,
  mode: 1,
  definitionKey: 'review',
  messageName: null,
  variableMapping: {theCase: 'caseId'},
  reEntrant: false,
  enabled: true,
  dedupePerBusinessKey: true,
  maxStartsPerMinute: 60,
  maxConcurrentInstances: 100,
  managedByBinding: false,
}

function routes(extra: StubRoute[] = []): StubRoute[] {
  return [
    ...extra,
    [
      'GET',
      /\/api\/ProcessDefinition$/,
      () => ({
        status: 200,
        body: [
          {id: 1, definitionKey: 'review', kind: 1, name: 'Review a case', latestVersionNumber: 1, latestStatus: 3, approvedVersionNumber: 1, createdUser: 'a'},
          {id: 2, definitionKey: 'draft-only', kind: 1, name: 'Draft only', latestVersionNumber: 1, latestStatus: 1, approvedVersionNumber: null, createdUser: 'a'},
        ],
      }),
    ],
    ['GET', /\/api\/ProcessHook$/, () => ({status: 200, body: [hook]})],
    [
      'GET',
      /\/api\/ProcessHook\/Events$/,
      () => ({
        status: 200,
        body: [
          {kind: 1, name: 'Case created', variables: ['caseId', 'status']},
          {kind: 5, name: 'Case form submitted', variables: ['caseId', 'formGuid']},
        ],
      }),
    ],
  ]
}

async function click(testId: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLElement

  expect(element, testId).not.toBeNull()
  element.click()
  await harness!.settle()
}

async function type(testId: string, value: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLInputElement

  element.value = value
  element.dispatchEvent(new Event('input', {bubbles: true}))
  await harness!.settle()
}

async function choose(testId: string, value: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLSelectElement

  element.value = value
  element.dispatchEvent(new Event('change', {bubbles: true}))
  await harness!.settle()
}

describe('ProcessHooksPage', () => {
  it('denies someone without permission 85 and loads nothing', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [82], landlord: false})
    api = stubApi(routes())
    harness = await mountWith(ProcessHooksPage, {})

    expect(harness.byTestId('hooks-denied')).not.toBeNull()
    expect(api.calls.filter((c) => c.path.startsWith('/api/ProcessHook'))).toEqual([])
  })

  it('lists hooks with the event name and the process they start', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [85], landlord: false})
    api = stubApi(routes())
    harness = await mountWith(ProcessHooksPage, {})

    const table = harness.byTestId('hooks-table')?.textContent ?? ''

    expect(table).toContain('On create')
    expect(table).toContain('Case created')
    expect(table).toContain('review')
  })

  it('shows the display name of the process when the backend supplies one and the key when it does not', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [85], landlord: false})
    api = stubApi(routes([
      [
        'GET',
        /\/api\/ProcessHook$/,
        () => ({
          status: 200,
          body: [
            {...hook, definitionName: 'Review a case'},
            {...hook, id: 5, name: 'Other', definitionKey: 'legacy-key', definitionName: null},
          ],
        }),
      ],
    ]))
    harness = await mountWith(ProcessHooksPage, {})

    const table = harness.byTestId('hooks-table')?.textContent ?? ''

    expect(table).toContain('Review a case')
    expect(table).toContain('legacy-key')
  })

  it('picks the process of a hook by name from the approved BPMN processes and keeps an unlisted saved key', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [85], landlord: false})
    api = stubApi(routes())
    harness = await mountWith(ProcessHooksPage, {})
    await click('hook-new')

    const select = harness.byTestId('hook-definition') as HTMLSelectElement

    expect(Array.from(select.options).map((o) => o.textContent?.trim())).toEqual(['Choose a process', 'Review a case'])

    harness.unmount()
    api.restore()
    api = stubApi(routes([['GET', /\/api\/ProcessHook$/, () => ({status: 200, body: [{...hook, definitionKey: 'gone-process'}]})]]))
    harness = await mountWith(ProcessHooksPage, {})
    await click('hook-edit-4')

    const kept = harness.byTestId('hook-definition') as HTMLSelectElement

    expect(Array.from(kept.options).map((o) => o.value)).toEqual(['', 'gone-process', 'review'])
    expect(kept.value).toBe('gone-process')
  })

  it('will not save a hook that is missing its name or process and saves a valid one', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [85], landlord: false})
    api = stubApi(routes([['POST', /\/api\/ProcessHook$/, () => ({status: 200, body: hook})]]))
    harness = await mountWith(ProcessHooksPage, {})
    await click('hook-new')
    await click('hook-save')

    expect(harness.byTestId('hook-issues')).not.toBeNull()
    expect(api.calls.some((c) => c.method === 'POST')).toBe(false)

    await type('hook-name', 'On create')
    await choose('hook-definition', 'review')
    await click('hook-save')

    const posted = api.calls.find((c) => c.method === 'POST')

    expect(posted?.body).toMatchObject({name: 'On create', definitionKey: 'review', eventKind: 1, mode: 1})
  })

  it('marks a hook managed by a binding and offers no edit or delete for it', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [85], landlord: false})
    api = stubApi([
      ['GET', /\/api\/ProcessHook$/, () => ({status: 200, body: [{...hook, id: 9, managedByBinding: true}]})],
      ['GET', /\/api\/ProcessHook\/Events$/, () => ({status: 200, body: [{kind: 1, name: 'Case created', variables: []}]})],
    ])
    harness = await mountWith(ProcessHooksPage, {})

    expect(harness.byTestId('hook-managed')).not.toBeNull()
    expect(harness.byTestId('hook-edit-9')).toBeNull()
    expect(harness.byTestId('hook-delete-9')).toBeNull()
  })

  it('edits an existing hook and sends its mapping back', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [85], landlord: false})
    api = stubApi(routes([['POST', /\/api\/ProcessHook$/, () => ({status: 200, body: hook})]]))
    harness = await mountWith(ProcessHooksPage, {})
    await click('hook-edit-4')
    await type('hook-name', 'Renamed')
    await click('hook-save')

    expect(api.calls.find((c) => c.method === 'POST')?.body).toMatchObject({
      id: 4, name: 'Renamed', variableMapping: {theCase: 'caseId'},
    })
  })

  it('deletes a hook', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [85], landlord: false})
    api = stubApi(routes([['DELETE', /\/api\/ProcessHook\/4$/, () => ({status: 204})]]))
    harness = await mountWith(ProcessHooksPage, {})
    await click('hook-delete-4')

    expect(api.calls.some((c) => c.method === 'DELETE' && c.path.endsWith('/ProcessHook/4'))).toBe(true)
  })
})

describe('hook helpers', () => {
  it('flags every missing or out of range field', () => {
    expect(hookIssues({...blankHook(), name: 'n', definitionKey: 'p'})).toEqual([])
    expect(hookIssues(blankHook())).toEqual(['name', 'definitionKey'])
    expect(hookIssues({...blankHook(), name: 'n', definitionKey: 'p', mode: 2})).toEqual(['messageName'])
    expect(hookIssues({...blankHook(), name: 'n', definitionKey: 'p', maxStartsPerMinute: 0, maxConcurrentInstances: 100001}))
      .toEqual(['maxStartsPerMinute', 'maxConcurrentInstances'])
  })

  it('turns a mapping into rows and back, dropping blank rows', () => {
    expect(toRows({a: 'caseId'})).toEqual([{target: 'a', source: 'caseId'}])
    expect(toMapping([{target: ' a ', source: 'caseId'}, {target: '', source: 'status'}, {target: 'b', source: ''}]))
      .toEqual({a: 'caseId'})
  })
})
