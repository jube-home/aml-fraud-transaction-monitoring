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

import type { GridSummaryFact, GridSummaryStat } from '../components/gridRowSummaryTypes'
import { duration, tokens } from './askJoobyRunMonitorApi'
import type { ConversationRow } from './conversationSearchApi'
import { unwrapMarkdownBlocks, withoutSvgBlocks, withoutValidationNotes } from './render'
import { costText } from './turnGrid'
import type { TranscriptEntry } from './types'

export interface ConversationPeekView {
  asked: string
  answered: string
  steps: number
  files: number
  durationMs: number | null
  inputTokens: number | null
  outputTokens: number | null
  cost: number | null
}

export interface ConversationPeekContext {
  t: (key: string, named?: Record<string, unknown>) => string
  when: (value: string | null) => string
}

export function peekText(text: string): string {
  return unwrapMarkdownBlocks(withoutSvgBlocks(text))
    .replace(/^[ \t]*`{3,}.*$/gm, '')
    .replace(/!?\[([^\]]*)\]\([^)]*\)/g, '$1')
    .replace(/^[ \t]*\|?[ \t:|-]*-{3,}[ \t:|-]*$/gm, '')
    .replace(/^[ \t]{0,3}(?:#{1,6}|>+)[ \t]?/gm, '')
    .replace(/\*\*|__|`/g, '')
    .replace(/(^|[^*\w])\*(?=\S)([^*\n]+)\*/g, '$1$2')
    .replace(/\n{3,}/g, '\n\n')
    .trim()
}

function sum(current: number | null, value: number | null | undefined): number | null {
  return value === null || value === undefined ? current : (current ?? 0) + value
}

export function conversationPeek(entries: TranscriptEntry[]): ConversationPeekView {
  const view: ConversationPeekView = {
    asked: '',
    answered: '',
    steps: 0,
    files: 0,
    durationMs: null,
    inputTokens: null,
    outputTokens: null,
    cost: null,
  }

  let asked = false

  for (const entry of entries) {
    if (entry.kind !== 'Message') {
      view.steps++

      continue
    }

    view.files += entry.attachments?.length ?? 0

    if (entry.role === 'User') {
      if (!asked) view.asked = peekText(entry.text)

      asked = true

      continue
    }

    view.answered = peekText(withoutValidationNotes(entry.text))
    view.durationMs = sum(view.durationMs, entry.durationMs)
    view.inputTokens = sum(view.inputTokens, entry.inputTokens)
    view.outputTokens = sum(view.outputTokens, entry.outputTokens)
    view.cost = sum(view.cost, entry.totalCost)
  }

  return view
}

export function peekStats(
  view: ConversationPeekView,
  context: ConversationPeekContext,
): GridSummaryStat[] {
  const { t } = context

  return [
    { label: t('askJoobyRuns.col.duration'), value: duration(view.durationMs) || '—' },
    {
      label: t('askJoobyConversations.peek.tokensIn'),
      value: view.inputTokens === null ? '—' : tokens(view.inputTokens),
    },
    {
      label: t('askJoobyConversations.peek.tokensOut'),
      value: view.outputTokens === null ? '—' : tokens(view.outputTokens),
    },
    { label: t('askJoobyRuns.col.cost'), value: costText(view.cost) || '—' },
    { label: t('askJoobyConversations.peek.steps'), value: String(view.steps) },
    ...(view.files > 0
      ? [{ label: t('askJoobyConversations.peek.files'), value: String(view.files) }]
      : []),
  ]
}

export function peekFacts(
  row: ConversationRow,
  context: ConversationPeekContext,
): GridSummaryFact[] {
  const { t } = context

  return [
    ...(row.runAsUser
      ? [{ label: t('askJoobyConversations.col.runAs'), value: row.runAsUser }]
      : []),
    ...(row.deleted
      ? [
          {
            label: t('askJoobyConversations.marks.deleted'),
            value: t('askJoobyConversations.deletedBy', {
              user: row.deletedUser ?? '—',
              when: context.when(row.deletedDate),
            }),
          },
        ]
      : []),
  ]
}
