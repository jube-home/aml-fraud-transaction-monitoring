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

import { describe, expect, it, vi } from 'vitest'
import type { ConversationRow } from '../conversationSearchApi'
import {
  conversationCell,
  conversationColumns,
  conversationFacts,
  conversationStats,
  excerptElement,
  marksCell,
  originCell,
  startedCell,
  type ConversationGridContext,
} from '../conversationGrid'

function conversation(patch: Partial<ConversationRow> = {}): ConversationRow {
  return {
    id: 12,
    guid: null,
    tenantRegistryId: null,
    tenantName: null,
    title: 'Why was this flagged',
    createdUser: 'analyst',
    runAsUser: null,
    origin: 'User',
    createdDate: '2026-11-01T10:00:00Z',
    lastActivityDate: '2026-11-02T10:00:00Z',
    deleted: false,
    deletedDate: null,
    deletedUser: null,
    messages: 4,
    turns: 2,
    flagged: false,
    guardRejected: false,
    excerpt: null,
    caseId: null,
    processInstanceId: null,
    ...patch,
  }
}

function context(patch: Partial<ConversationGridContext> = {}): ConversationGridContext {
  return {
    t: (key, named) => (named ? `${key}:${JSON.stringify(named)}` : key),
    landlord: false,
    when: (value) => (value === null ? '' : `when(${value})`),
    href: (id) => `/askjooby/conversations/${id}`,
    open: vi.fn(),
    ...patch,
  }
}

const byTestId = (root: Element, id: string) =>
  root.matches(`[data-testid="${id}"]`) ? root : root.querySelector(`[data-testid="${id}"]`)

describe('startedCell', () => {
  it('shows when the conversation started and who started it', () => {
    const cell = startedCell(conversation(), context())

    expect(cell.textContent).toContain('when(2026-11-01T10:00:00Z)')
    expect(cell.textContent).toContain('analyst')
  })

  it('shows the tenant only for a landlord and only when the row has one', () => {
    const row = conversation({ tenantName: 'Acme' })

    expect(
      byTestId(startedCell(row, context({ landlord: true })), 'conversations-tenant-12')
        ?.textContent,
    ).toBe('Acme')
    expect(
      byTestId(startedCell(row, context({ landlord: false })), 'conversations-tenant-12'),
    ).toBeNull()
    expect(
      byTestId(startedCell(conversation(), context({ landlord: true })), 'conversations-tenant-12'),
    ).toBeNull()
  })

  it('leaves the user blank when there is none', () => {
    const cell = startedCell(conversation({ createdUser: null }), context())

    expect(cell.children[1]?.textContent).toBe('')
  })
})

describe('excerptElement', () => {
  it('marks the matched parts and leaves the rest as plain text', () => {
    const element = excerptElement('before [[hit]] after')

    expect(element.querySelectorAll('mark')).toHaveLength(1)
    expect(element.querySelector('mark')?.textContent).toBe('hit')
    expect(element.textContent).toBe('before hit after')
  })

  it('is empty for a null excerpt', () => {
    expect(excerptElement(null).textContent).toBe('')
  })
})

describe('conversationCell', () => {
  it('links to the conversation with its title', () => {
    const anchor = byTestId(conversationCell(conversation(), context()), 'conversations-open-12')

    expect(anchor?.getAttribute('href')).toBe('/askjooby/conversations/12')
    expect(anchor?.textContent).toBe('Why was this flagged')
  })

  it('falls back to the untitled wording when there is no title', () => {
    const anchor = byTestId(
      conversationCell(conversation({ title: null }), context()),
      'conversations-open-12',
    )

    expect(anchor?.textContent).toBe('askJooby.untitled')
  })

  it('opens the conversation in place on a plain left click', () => {
    const open = vi.fn()
    const anchor = byTestId(
      conversationCell(conversation(), context({ open })),
      'conversations-open-12',
    )!
    const click = new MouseEvent('click', { button: 0, cancelable: true, bubbles: true })

    anchor.dispatchEvent(click)

    expect(open).toHaveBeenCalledWith(12)
    expect(click.defaultPrevented).toBe(true)
  })

  it.each([
    ['control', { ctrlKey: true }],
    ['meta', { metaKey: true }],
    ['shift', { shiftKey: true }],
    ['middle button', { button: 1 }],
  ])('lets the browser handle a %s click', (_name, init) => {
    const open = vi.fn()
    const anchor = byTestId(
      conversationCell(conversation(), context({ open })),
      'conversations-open-12',
    )!
    const click = new MouseEvent('click', { cancelable: true, bubbles: true, ...init })

    anchor.addEventListener('click', (event) => event.preventDefault())
    anchor.dispatchEvent(click)

    expect(open).not.toHaveBeenCalled()
  })

  it('shows the excerpt only when the row has one', () => {
    expect(conversationCell(conversation(), context()).querySelector('mark')).toBeNull()
    expect(
      conversationCell(conversation({ excerpt: 'a [[b]] c' }), context()).querySelector('mark')
        ?.textContent,
    ).toBe('b')
  })
})

describe('originCell', () => {
  it('names the origin and gives a user origin the ghost badge', () => {
    const badge = byTestId(originCell(conversation(), context()), 'conversations-origin-12')

    expect(badge?.textContent).toBe('askJoobyConversations.origins.User')
    expect(badge?.className).toContain('badge-ghost')
  })

  it('gives any other origin the info badge', () => {
    const badge = byTestId(
      originCell(conversation({ origin: 'CaseTriage' }), context()),
      'conversations-origin-12',
    )

    expect(badge?.className).toContain('badge-info')
  })
})

describe('marksCell', () => {
  it('has no marks for an ordinary conversation', () => {
    expect(
      byTestId(marksCell(conversation(), context()), 'conversations-marks-12')?.children,
    ).toHaveLength(0)
  })

  it('shows a mark for each of deleted, flagged and guard rejected', () => {
    const cell = marksCell(
      conversation({ deleted: true, flagged: true, guardRejected: true }),
      context(),
    )

    expect([...cell.children].map((child) => child.textContent)).toEqual([
      'askJoobyConversations.marks.deleted',
      'askJoobyConversations.marks.flagged',
      'askJoobyConversations.marks.guard',
    ])
  })
})

describe('conversationColumns', () => {
  it('lists the started, conversation, origin, activity, counts, marks and action columns in order', () => {
    expect(conversationColumns(context()).map((column) => column.field)).toEqual([
      'createdDate',
      'title',
      'origin',
      'lastActivityDate',
      'messages',
      'turns',
      'deleted',
      '',
    ])
  })

  it('draws each rich cell from its row', () => {
    const columns = conversationColumns(context())
    const row = conversation()

    expect(columns[0]!.draw?.(row).textContent).toContain('analyst')
    expect(columns[1]!.draw?.(row).textContent).toContain('Why was this flagged')
    expect(columns[2]!.draw?.(row).textContent).toContain('origins.User')
    expect(columns[6]!.draw?.(row)).toBeInstanceOf(HTMLElement)
  })

  it('formats the last activity through the context and tolerates a non string value', () => {
    const column = conversationColumns(context())[3]!

    expect(column.format?.('2026-11-02')).toBe('when(2026-11-02)')
    expect(column.format?.(5)).toBe('')
  })

  it('right aligns nothing but marks the counts as numbers and pins one open action', () => {
    const columns = conversationColumns(context())

    expect(columns[4]!.type).toBe('number')
    expect(columns[5]!.type).toBe('number')
    expect(columns[7]!.pinned).toBe(true)
    expect(columns[7]!.actions?.({})).toEqual([{ id: 'open', label: 'crud.open' }])
  })
})

describe('conversationStats', () => {
  it('lists the message and turn counts and the last activity', () => {
    expect(conversationStats(conversation(), context())).toEqual([
      { label: 'askJoobyConversations.col.messages', value: '4' },
      { label: 'askJoobyConversations.col.turns', value: '2' },
      { label: 'askJoobyConversations.col.lastActivity', value: 'when(2026-11-02T10:00:00Z)' },
    ])
  })

  it('shows a dash when there has been no activity', () => {
    expect(conversationStats(conversation({ lastActivityDate: null }), context())[2]!.value).toBe(
      '—',
    )
  })
})

describe('conversationFacts', () => {
  it('lists the title, the user and the origin', () => {
    expect(conversationFacts(conversation(), context())).toEqual([
      { label: 'askJoobyConversations.col.conversation', value: 'Why was this flagged' },
      { label: 'askJoobyConversations.filters.user', value: 'analyst' },
      { label: 'askJoobyConversations.col.origin', value: 'askJoobyConversations.origins.User' },
    ])
  })

  it('adds the run as user when there is one', () => {
    const facts = conversationFacts(conversation({ runAsUser: 'service' }), context())

    expect(facts).toContainEqual({ label: 'askJoobyConversations.col.runAs', value: 'service' })
  })

  it('adds who deleted it and when for a deleted conversation', () => {
    const facts = conversationFacts(
      conversation({ deleted: true, deletedUser: 'admin', deletedDate: '2026-11-03' }),
      context(),
    )

    expect(facts.at(-1)).toEqual({
      label: 'askJoobyConversations.marks.deleted',
      value: 'askJoobyConversations.deletedBy:{"user":"admin","when":"when(2026-11-03)"}',
    })
  })

  it('uses the untitled wording and a dash when title and user are missing', () => {
    const facts = conversationFacts(conversation({ title: null, createdUser: null }), context())

    expect(facts[0]!.value).toBe('askJooby.untitled')
    expect(facts[1]!.value).toBe('—')
  })
})
