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
  excerptElement,
  healthCell,
  marksCell,
  originCell,
  startedCell,
  type ConversationGridContext,
} from '../conversationGrid'

function conversation(patch: Partial<ConversationRow> = {}): ConversationRow {
  return {
    id: 12,
    guid: null,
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
    liveTurns: 0,
    healthLevel: null,
    healthEffort: null,
    health: [],
    inputTokens: 0,
    outputTokens: 0,
    cachedInputTokens: 0,
    ...patch,
  }
}

function context(patch: Partial<ConversationGridContext> = {}): ConversationGridContext {
  return {
    t: (key, named) => (named ? `${key}:${JSON.stringify(named)}` : key),
    when: (value) => (value === null ? '' : `when(${value})`),
    href: (id) => `/askjooby/conversations/${id}`,
    open: vi.fn(),
    canReadTranscript: true,
    canReadTurns: false,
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

describe('a reader of runs who may not read what was said', () => {
  it('names an untitled conversation by its number, never as untitled', () => {
    const cell = conversationCell(
      conversation({ title: null }),
      context({ canReadTranscript: false }),
    )

    expect(byTestId(cell, 'conversations-open-12')?.textContent).toBe(
      'askJoobyConversations.numbered:{"id":12}',
    )
  })
})

describe('the live mark', () => {
  it('leads the marks of a conversation with a run still going', () => {
    const cell = marksCell(conversation({ liveTurns: 1, flagged: true }), context())

    expect(cell.children).toHaveLength(2)
    expect(cell.children[0]!.textContent).toBe('askJoobyRuns.states.Live')
    expect(cell.children[0]!.className).toContain('badge-info')
  })
})

describe('healthCell', () => {
  it('shows a dash for a conversation with no graded run', () => {
    expect(healthCell(conversation(), context()).textContent).toBe('—')
  })

  it('shows the worst level, and the effort only when it is not proportionate', () => {
    const quiet = healthCell(conversation({ healthLevel: 'Watching' }), context())
    const loud = healthCell(
      conversation({ healthLevel: 'OffTrack', healthEffort: 'Extreme' }),
      context(),
    )

    expect(quiet.dataset.testid).toBe('conversations-health-12')
    expect(quiet.children).toHaveLength(1)
    expect(quiet.textContent).toBe('turnHealth.levels.Watching')
    expect([...loud.children].map((chip) => chip.textContent)).toEqual([
      'turnHealth.levels.OffTrack',
      'turnHealth.efforts.Extreme',
    ])
  })
})

describe('the run columns', () => {
  it('follow the run count, before the marks, only for someone who may read runs', () => {
    expect(
      conversationColumns(context({ canReadTurns: true })).map((column) => column.field),
    ).toEqual([
      'createdDate',
      'title',
      'origin',
      'lastActivityDate',
      'messages',
      'turns',
      'healthLevel',
      'health',
      'inputTokens',
      'deleted',
      '',
    ])
  })

  it('draw the health chips, a badge for each flag and the three token sums', () => {
    const columns = conversationColumns(context({ canReadTurns: true }))
    const row = conversation({
      healthLevel: 'Watching',
      health: ['Drift', 'WrapUp'],
      inputTokens: 3500,
      outputTokens: 250,
      cachedInputTokens: 1_400_000,
    })

    expect(columns[6]!.draw?.(row).textContent).toBe('turnHealth.levels.Watching')
    expect(byTestId(columns[7]!.draw!(row), 'conversations-badge-12-Drift')?.className).toContain(
      'badge-error',
    )
    expect(byTestId(columns[7]!.draw!(row), 'conversations-badge-12-WrapUp')).not.toBeNull()
    expect(columns[8]!.draw?.(row).textContent).toBe('3.5k / 250 / 1.4M')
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
