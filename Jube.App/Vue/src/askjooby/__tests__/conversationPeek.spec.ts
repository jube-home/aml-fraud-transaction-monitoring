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

import { describe, expect, it } from 'vitest'
import {
  conversationPeek,
  peekFacts,
  peekStats,
  peekText,
  type ConversationPeekContext,
} from '../conversationPeek'
import type { ConversationRow } from '../conversationSearchApi'
import type { TranscriptEntry } from '../types'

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

const context: ConversationPeekContext = {
  t: (key, named) => (named ? `${key}:${JSON.stringify(named)}` : key),
  when: (value) => (value === null ? '' : `when(${value})`),
}

function message(
  role: 'User' | 'Assistant',
  text: string,
  patch: Record<string, unknown> = {},
): TranscriptEntry {
  return {
    kind: 'Message',
    id: 1,
    role,
    text,
    createdDate: '2026-11-01T10:00:00Z',
    attachments: null,
    ...patch,
  }
}

const step: TranscriptEntry = {
  kind: 'Step',
  text: 'Looking',
  detail: null,
  iconId: null,
  createdDate: '2026-11-01T10:00:00Z',
}

describe('peekText', () => {
  it('reads as plain words without the markdown marks', () => {
    expect(
      peekText('## Found\n\nIt is **"Model risk"**, see `Score` and *why*.\n\n> Two tenants'),
    ).toBe('Found\n\nIt is "Model risk", see Score and why.\n\nTwo tenants')
  })

  it('keeps the words of a link and of an image and drops the address', () => {
    expect(peekText('See [the case](/cases/4) and ![a chart](/files/9).')).toBe(
      'See the case and a chart.',
    )
  })

  it('drops code fences, table rules and diagrams, and keeps a product of two numbers', () => {
    expect(peekText('| A | B |\n|---|---|\n| 1 | 2 |\n\n```sql\nSELECT 2 * 3\n```')).toBe(
      '| A | B |\n\n| 1 | 2 |\n\nSELECT 2 * 3',
    )
    expect(peekText('Before\n\n```svg\n<svg></svg>\n```')).toBe('Before')
  })
})

describe('conversationPeek', () => {
  it('takes the first question and the last answer and adds up the work', () => {
    const view = conversationPeek([
      message('User', 'First **ask**', { attachments: [{ id: 1, name: 'a.csv' }] }),
      step,
      step,
      message('Assistant', 'First answer', {
        durationMs: 1000,
        inputTokens: 100,
        outputTokens: 10,
        totalCost: 0.01,
      }),
      message('User', 'Second ask'),
      step,
      message('Assistant', 'Last answer', {
        durationMs: 500,
        inputTokens: 50,
        outputTokens: 5,
        totalCost: 0.02,
      }),
    ])

    expect(view).toEqual({
      asked: 'First ask',
      answered: 'Last answer',
      steps: 3,
      files: 1,
      durationMs: 1500,
      inputTokens: 150,
      outputTokens: 15,
      cost: 0.03,
    })
  })

  it('leaves the work unknown when no answer carries it', () => {
    const view = conversationPeek([message('User', 'Ask')])

    expect(view.answered).toBe('')
    expect(view.durationMs).toBeNull()
    expect(view.inputTokens).toBeNull()
    expect(view.cost).toBeNull()
  })
})

describe('peekStats', () => {
  it('lists the duration, the tokens, the cost and the steps', () => {
    const view = conversationPeek([
      message('User', 'Ask'),
      step,
      message('Assistant', 'Answer', {
        durationMs: 4873,
        inputTokens: 33149,
        outputTokens: 357,
        totalCost: 0.0103731,
      }),
    ])

    expect(peekStats(view, context)).toEqual([
      { label: 'askJoobyRuns.col.duration', value: '4.9 s' },
      { label: 'askJoobyConversations.peek.tokensIn', value: '33.1k' },
      { label: 'askJoobyConversations.peek.tokensOut', value: '357' },
      { label: 'askJoobyRuns.col.cost', value: '0.0104' },
      { label: 'askJoobyConversations.peek.steps', value: '1' },
    ])
  })

  it('shows a dash for work that is unknown and counts the files when there are any', () => {
    const stats = peekStats(
      conversationPeek([message('User', 'Ask', { attachments: [{ id: 1, name: 'a.csv' }] })]),
      context,
    )

    expect(stats.slice(0, 4).map((stat) => stat.value)).toEqual(['—', '—', '—', '—'])
    expect(stats.at(-1)).toEqual({ label: 'askJoobyConversations.peek.files', value: '1' })
  })
})

describe('peekFacts', () => {
  it('says nothing the row already says', () => {
    expect(peekFacts(conversation(), context)).toEqual([])
  })

  it('adds the run as user when there is one', () => {
    expect(peekFacts(conversation({ runAsUser: 'service' }), context)).toEqual([
      { label: 'askJoobyConversations.col.runAs', value: 'service' },
    ])
  })

  it('adds who deleted it and when for a deleted conversation', () => {
    expect(
      peekFacts(
        conversation({ deleted: true, deletedUser: 'admin', deletedDate: '2026-11-03' }),
        context,
      ),
    ).toEqual([
      {
        label: 'askJoobyConversations.marks.deleted',
        value: 'askJoobyConversations.deletedBy:{"user":"admin","when":"when(2026-11-03)"}',
      },
    ])
  })
})
