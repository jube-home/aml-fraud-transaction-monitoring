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

import { createMemoryHistory, createRouter } from 'vue-router'
import { afterEach, describe, expect, it } from 'vitest'
import { mountWith, stubApi, type Harness } from '../../checklist/__tests__/support'
import { useToastStore } from '../../../stores/toasts'
import CaseLinks from '../CaseLinks.vue'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
})

const link = (otherCaseId: number, patch: Record<string, unknown> = {}) => ({
  otherCaseId,
  caseKey: 'AccountId',
  caseKeyValue: `ACC-${otherCaseId}`,
  closedStatusId: 1,
  reason: null,
  createdUser: 'analyst',
  createdDate: '2026-11-01T10:00:00Z',
  ...patch,
})

async function mount(
  links: unknown[],
  routes: Parameters<typeof stubApi>[0] = [],
): Promise<Harness> {
  api = stubApi([
    ...routes,
    ['GET', /\/api\/CaseLink\/ByCaseId\/9$/, () => ({ status: 200, body: links })],
  ])

  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/:path(.*)*', component: { render: () => null } }],
  })

  harness = await mountWith(CaseLinks, { caseId: 9 }, [], [router])

  return harness
}

const number = () => harness!.byTestId('case-links-number') as HTMLInputElement
const reason = () => harness!.byTestId('case-links-reason') as HTMLInputElement
const add = () => harness!.byTestId('case-links-add') as HTMLButtonElement

async function type(input: HTMLInputElement, value: string): Promise<void> {
  input.value = value
  input.dispatchEvent(new Event('input', { bubbles: true }))
  await harness!.settle()
}

const toasts = () =>
  useToastStore(harness!.pinia).items.map((toast) => `${toast.kind}:${toast.text}`)

describe('CaseLinks', () => {
  it('says there are no linked cases when the list is empty', async () => {
    await mount([])

    expect(harness!.byTestId('case-links-empty')?.textContent).toContain('No linked cases.')
    expect(harness!.byTestId('case-links-list')).toBeNull()
  })

  it('lists each linked case with its key, reason and a link to the case', async () => {
    await mount([link(12, { reason: 'same scam' }), link(15)])

    const first = harness!.byTestId('case-link-12')!

    expect(first.textContent).toContain('C-12')
    expect(first.textContent).toContain('ACC-12')
    expect(first.textContent).toContain('same scam')
    expect(first.querySelector('a')?.getAttribute('href')).toBe('/cases/12')
    expect(harness!.byTestId('case-link-15')?.textContent).not.toContain('-  ')
  })

  it('marks a linked case that is closed', async () => {
    await mount([link(12, { closedStatusId: 3 }), link(15)])

    expect(harness!.byTestId('case-link-12')?.textContent).toContain('Closed')
    expect(harness!.byTestId('case-link-15')?.textContent).not.toContain('Closed')
  })

  it('says the links could not be loaded when the request fails', async () => {
    await mount([], [['GET', /\/api\/CaseLink\/ByCaseId\/9$/, () => ({ status: 500 })]])

    expect(harness!.root.querySelector('[role="alert"]')?.textContent).toContain(
      'Could not load the linked cases.',
    )
    expect(harness!.byTestId('case-links-add')).toBeNull()
  })

  it('cannot link until a valid case number other than its own is typed', async () => {
    await mount([])

    expect(add().disabled).toBe(true)

    await type(number(), 'abc')
    expect(add().disabled).toBe(true)

    await type(number(), '9')
    expect(add().disabled).toBe(true)

    await type(number(), 'C-12')
    expect(add().disabled).toBe(false)
  })

  it('limits the reason to five hundred characters', async () => {
    await mount([])

    expect(reason().maxLength).toBe(500)
  })

  it('posts the link with the case number and trimmed reason, then clears the form and says so', async () => {
    await mount([], [['POST', /\/api\/CaseLink\/Link$/, () => ({ status: 200 })]])

    await type(number(), '#12')
    await type(reason(), '  same scam  ')
    add().click()
    await harness!.settle()

    const posted = api!.calls.find((call) => call.method === 'POST')

    expect(posted?.path).toBe('/api/CaseLink/Link')
    expect(posted?.body).toEqual({ caseId: 9, otherCaseId: 12, reason: 'same scam' })
    expect(number().value).toBe('')
    expect(reason().value).toBe('')
    expect(toasts()).toContain('success:Cases linked.')
  })

  it('posts a null reason when none is typed', async () => {
    await mount([], [['POST', /\/api\/CaseLink\/Link$/, () => ({ status: 200 })]])

    await type(number(), '12')
    add().click()
    await harness!.settle()

    expect(api!.calls.find((call) => call.method === 'POST')?.body).toEqual({
      caseId: 9,
      otherCaseId: 12,
      reason: null,
    })
  })

  it('says the cases are already linked when the server reports a conflict', async () => {
    await mount([], [['POST', /\/api\/CaseLink\/Link$/, () => ({ status: 409 })]])

    await type(number(), '12')
    add().click()
    await harness!.settle()

    expect(toasts()).toContain('error:Those cases are already linked.')
  })

  it('says the case was not found when the server cannot find it', async () => {
    await mount([], [['POST', /\/api\/CaseLink\/Link$/, () => ({ status: 404 })]])

    await type(number(), '12')
    add().click()
    await harness!.settle()

    expect(toasts()).toContain('error:That case was not found.')
  })

  it('posts an unlink for the case whose remove button is pressed and says so', async () => {
    await mount([link(12)], [['POST', /\/api\/CaseLink\/Unlink$/, () => ({ status: 200 })]])

    const remove = harness!.byTestId('case-link-remove-12')!

    expect(remove.getAttribute('aria-label')).toBe('Unlink C-12')

    remove.click()
    await harness!.settle()

    const posted = api!.calls.find((call) => call.method === 'POST')

    expect(posted?.path).toBe('/api/CaseLink/Unlink')
    expect(posted?.body).toEqual({ caseId: 9, otherCaseId: 12, reason: null })
    expect(toasts()).toContain('success:Link removed.')
  })
})
