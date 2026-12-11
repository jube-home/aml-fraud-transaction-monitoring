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

import { afterEach, describe, expect, it } from 'vitest'
import type { InfiniteData } from '@tanstack/vue-query'
import type { ConversationPage, ConversationSummary } from '../types'
import {
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import ConversationList from '../ConversationList.vue'
import { useConfirmStore } from '../../stores/confirm'
import { conversationsKey, firstPageOnly } from '../useJooby'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
})

function conversation(id: number, title = `Conversation ${id}`): ConversationSummary {
  return { id, title, createdDate: '2026-11-19T10:00:00+00:00', updatedDate: null }
}

function pages(byCursor: Record<string, ConversationPage>): StubRoute[] {
  return [
    [
      'GET',
      /\/api\/AskJoobyConversation(\?.*)?$/,
      (call) => {
        const query = new URL(call.path, 'http://x').searchParams

        return {
          status: 200,
          body: byCursor[`${query.get('search') ?? ''}|${query.get('cursor') ?? ''}`] ?? {
            rows: [],
            hasMore: false,
            nextCursor: null,
          },
        }
      },
    ],
  ]
}

function titles(): string[] {
  return [
    ...harness!.root.querySelectorAll('[data-testid="conversations"] > li button.flex-col'),
  ].map((button) => button.querySelector('span')?.textContent ?? '')
}

function lists(): URLSearchParams[] {
  return api!.calls
    .filter((c) => /\/api\/AskJoobyConversation(\?.*)?$/.test(c.path))
    .map((c) => new URL(c.path, 'http://x').searchParams)
}

async function wait(milliseconds: number): Promise<void> {
  await new Promise((resolve) => setTimeout(resolve, milliseconds))
  await harness!.settle()
}

describe('ConversationList', () => {
  it('loads one page and asks for the next only when the older button is used', async () => {
    api = stubApi(
      pages({
        '|': { rows: [conversation(3), conversation(2)], hasMore: true, nextCursor: 'abc' },
        '|abc': { rows: [conversation(1)], hasMore: false, nextCursor: null },
      }),
    )
    harness = await mountWith(ConversationList, { selectedId: null })
    await harness.settle()

    expect(titles()).toEqual(['Conversation 3', 'Conversation 2'])
    expect(lists()).toHaveLength(1)
    expect(lists()[0]!.get('take')).toBe('50')
    expect(lists()[0]!.get('cursor')).toBeNull()

    ;(harness.byTestId('conversations-older')!.querySelector('button') as HTMLButtonElement).click()
    await harness.settle()

    expect(titles()).toEqual(['Conversation 3', 'Conversation 2', 'Conversation 1'])
    expect(lists().at(-1)!.get('cursor')).toBe('abc')
    expect(harness.byTestId('conversations-older')).toBeNull()
  })

  it('sends what is typed to the server after a pause and says when nothing matches', async () => {
    api = stubApi(
      pages({
        '|': { rows: [conversation(3)], hasMore: false, nextCursor: null },
        'velocity|': {
          rows: [conversation(9, 'Velocity rules')],
          hasMore: false,
          nextCursor: null,
        },
      }),
    )
    harness = await mountWith(ConversationList, { selectedId: null })
    await harness.settle()

    const input = harness.root.querySelector('input[type="search"]') as HTMLInputElement

    input.value = ' velocity '
    input.dispatchEvent(new Event('input'))
    await harness.settle()

    expect(lists()).toHaveLength(1)

    await wait(300)

    expect(lists().at(-1)!.get('search')).toBe('velocity')
    expect(titles()).toEqual(['Velocity rules'])

    input.value = 'nothing'
    input.dispatchEvent(new Event('input'))
    await wait(300)

    expect(titles()).toEqual([])
    expect(harness.byTestId('conversations-none')).not.toBeNull()
  })

  it('loads nothing when disabled', async () => {
    api = stubApi(pages({}))
    harness = await mountWith(ConversationList, {
      selectedId: null,
      disabled: true,
    })
    await harness.settle()

    expect(lists()).toEqual([])
  })

  it('has no create button and deletes only once the confirmation is answered', async () => {
    api = stubApi(pages({ '|': { rows: [conversation(3)], hasMore: false, nextCursor: null } }))
    harness = await mountWith(ConversationList, { selectedId: null }, ['remove'])
    await harness.settle()
    const confirm = useConfirmStore(harness.pinia)
    const trash = (): HTMLButtonElement =>
      harness!.root.querySelector('button[aria-label="Delete conversation"]')!

    expect(harness.byTestId('new-conversation')).toBeNull()
    expect(harness.root.querySelector('dialog')).toBeNull()

    trash().click()
    confirm.answer(false)
    await harness.settle()

    expect(harness.mounted.emitted.remove).toBeUndefined()

    trash().click()
    expect(confirm.request?.title).toBeTruthy()
    confirm.answer(true)
    await harness.settle()

    expect(harness.mounted.emitted.remove).toEqual([[3]])
  })

  it('keeps only the first page when the conversations change', () => {
    const data: InfiniteData<ConversationPage, string> = {
      pages: [
        { rows: [conversation(3)], hasMore: true, nextCursor: 'abc' },
        { rows: [conversation(2)], hasMore: true, nextCursor: 'def' },
        { rows: [conversation(1)], hasMore: false, nextCursor: null },
      ],
      pageParams: ['', 'abc', 'def'],
    }

    expect(firstPageOnly(data)).toEqual({ pages: [data.pages[0]], pageParams: [''] })
    expect(firstPageOnly(undefined)).toBeUndefined()
    expect(firstPageOnly({ pages: [data.pages[0]!], pageParams: [''] })?.pages).toHaveLength(1)
    expect(conversationsKey).toEqual(['askjooby', 'conversations'])
  })
})
