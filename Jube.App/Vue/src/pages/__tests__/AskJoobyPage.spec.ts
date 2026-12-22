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
import { createMemoryHistory, createRouter } from 'vue-router'
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import AskJoobyPage from '../AskJoobyPage.vue'

const state = vi.hoisted(() => ({ conversationId: null as number | null, empty: false }))

vi.mock('../../askjooby/JoobyChat.vue', () => ({ default: { render: () => null } }))

vi.mock('../../askjooby/useJooby', async (original) => {
  const { reactive } = await import('vue')

  return {
    ...(await original<typeof import('../../askjooby/useJooby')>()),
    useJooby: () => ({
      guard: (action: () => Promise<unknown>) => action(),
      controller: {
        state: reactive({ ...state }),
        openConversation: vi.fn(),
        newConversation: vi.fn(),
        removeConversation: vi.fn(),
      },
      offline: false,
      unpermitted: false,
      landlord: false,
    }),
  }
})

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  localStorage.clear()
})

async function mountPage(conversationId: number | null): Promise<Harness> {
  state.conversationId = conversationId
  api = stubApi([
    [
      'GET',
      /\/api\/AskJoobyConversation(\?.*)?$/,
      () => ({
        status: 200,
        body: {
          rows: [{ id: 3, title: 'Velocity', createdDate: '2026-11-19T10:00:00Z' }],
          hasMore: false,
          nextCursor: null,
        },
      }),
    ],
    [
      'GET',
      /\/api\/AskJoobyConversation\/3\/Summary$/,
      () => ({
        status: 200,
        body: {
          id: 3,
          origin: 'User',
          createdUser: 'Administrator',
          messages: 4,
          turns: 2,
          caseId: 77,
          processInstanceId: null,
        },
      }),
    ],
    ['GET', /\/api\/AskJoobyConversation\/StartupStats$/, () => ({ status: 200, body: {} })],
  ])
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/', component: {} },
      { path: '/cases/:caseId', name: 'caseDetail', component: {} },
    ],
  })
  await router.push('/')
  harness = await mountWith(AskJoobyPage, {}, [], [router])
  await harness.settle()

  return harness
}

describe('AskJoobyPage', () => {
  it('shows the figures of the open conversation with a link to its case', async () => {
    const page = await mountPage(3)
    await page.settle()

    expect(page.byTestId('conversation-meta')?.textContent).toContain('4')
    expect(page.byTestId('conversation-started')?.textContent).toContain('Started by Administrator')
    expect(page.byTestId('conversation-origin')).toBeNull()
    expect(page.byTestId('conversation-case')?.getAttribute('href')).toBe('/cases/77')
    expect(page.byTestId('conversation-user')).toBeNull()
    expect(page.byTestId('conversation-cards')).toBeNull()
  })

  it('keeps the conversations closed until asked for, then shows them beside the chat', async () => {
    const page = await mountPage(3)
    const button = page.byTestId('pane-toggle-right') as HTMLButtonElement

    expect(page.byTestId('pane-toggles')).toBeNull()
    expect(button.closest('header')).not.toBeNull()
    expect(page.byTestId('conversation-pane')).toBeNull()
    expect(button.getAttribute('aria-expanded')).toBe('false')
    expect(page.byTestId('conversation-title')?.textContent?.trim()).toBe('Velocity')

    button.click()
    await page.settle()

    expect(page.byTestId('conversation-pane')).not.toBeNull()
    expect(button.getAttribute('aria-expanded')).toBe('true')
  })

  it('offers a new conversation once there is one to leave', async () => {
    const page = await mountPage(3)

    expect((page.byTestId('new-conversation') as HTMLButtonElement).disabled).toBe(false)
  })

  it('disables a new conversation and says why when this one is already new', async () => {
    const page = await mountPage(null)
    const button = page.byTestId('new-conversation') as HTMLButtonElement

    expect(button.disabled).toBe(true)
    expect(button.parentElement?.getAttribute('data-tip')).toBe('This conversation is already new.')
  })
})
