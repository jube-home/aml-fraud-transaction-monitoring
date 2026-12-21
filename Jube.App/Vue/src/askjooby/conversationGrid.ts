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

import type { GridColumn } from '../components/dataGridTypes'
import { badgeChips, element, gradeChips, tokensText } from './turnGrid'
import {
  excerptParts,
  originClass,
  type ConversationFilter,
  type ConversationRow,
} from './conversationSearchApi'

export interface ConversationsView {
  applied: ConversationFilter
  cursors: (number | null)[]
}

export interface ConversationGridContext {
  t: (key: string, named?: Record<string, unknown>) => string
  when: (value: string | null) => string
  href: (conversationId: number) => string
  open: (conversationId: number) => void
  canReadTranscript: boolean
  canReadTurns: boolean
}

export function startedCell(row: ConversationRow, context: ConversationGridContext): HTMLElement {
  const holder = element('div', 'flex flex-col py-0.5 leading-tight whitespace-nowrap')

  holder.append(element('span', '', context.when(row.createdDate)))
  holder.append(element('span', 'text-xs text-base-content/70', row.createdUser ?? ''))

  return holder
}

export function excerptElement(excerpt: string | null): HTMLElement {
  const holder = element('span', 'text-xs text-base-content/70')

  for (const part of excerptParts(excerpt)) {
    holder.append(
      part.match
        ? element('mark', 'rounded-sm bg-warning/30 px-0.5 text-base-content', part.text)
        : part.text,
    )
  }

  return holder
}

export function conversationCell(
  row: ConversationRow,
  context: ConversationGridContext,
): HTMLElement {
  const holder = element('div', 'flex flex-col items-start py-0.5 leading-tight whitespace-normal')
  const untitled = context.canReadTranscript
    ? context.t('askJooby.untitled')
    : context.t('askJoobyConversations.numbered', { id: row.id })
  const anchor = element('a', 'link', row.title || untitled)

  anchor.setAttribute('href', context.href(row.id))
  anchor.dataset.testid = `conversations-open-${row.id}`
  anchor.addEventListener('click', (event) => {
    if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey) return

    event.preventDefault()
    context.open(row.id)
  })

  holder.append(anchor)

  if (row.excerpt) holder.append(excerptElement(row.excerpt))

  return holder
}

export function originCell(row: ConversationRow, context: ConversationGridContext): HTMLElement {
  const badge = element(
    'span',
    `badge badge-sm whitespace-nowrap ${originClass(row.origin)}`,
    context.t(`askJoobyConversations.origins.${row.origin}`),
  )

  badge.dataset.testid = `conversations-origin-${row.id}`

  return badge
}

export function marksCell(row: ConversationRow, context: ConversationGridContext): HTMLElement {
  const holder = element('div', 'flex flex-wrap gap-1 py-0.5')

  holder.dataset.testid = `conversations-marks-${row.id}`

  if (row.liveTurns > 0) {
    holder.append(
      element(
        'span',
        'badge badge-sm badge-info whitespace-nowrap',
        context.t('askJoobyRuns.states.Live'),
      ),
    )
  }

  if (row.deleted) {
    holder.append(
      element(
        'span',
        'badge badge-sm badge-error whitespace-nowrap',
        context.t('askJoobyConversations.marks.deleted'),
      ),
    )
  }

  if (row.flagged) {
    holder.append(
      element(
        'span',
        'badge badge-sm badge-warning whitespace-nowrap',
        context.t('askJoobyConversations.marks.flagged'),
      ),
    )
  }

  if (row.guardRejected) {
    holder.append(
      element(
        'span',
        'badge badge-sm badge-warning whitespace-nowrap',
        context.t('askJoobyConversations.marks.guard'),
      ),
    )
  }

  return holder
}

export function healthCell(row: ConversationRow, context: ConversationGridContext): HTMLElement {
  return row.healthLevel === null
    ? element('span', 'text-base-content/70', '—')
    : gradeChips(
        row.healthLevel,
        row.healthEffort ?? 'Proportionate',
        context.t,
        `conversations-health-${row.id}`,
      )
}

function turnColumns(context: ConversationGridContext): GridColumn[] {
  const { t } = context

  return [
    {
      field: 'healthLevel',
      title: t('askJoobyRuns.col.turnHealth'),
      width: 190,
      draw: (row) => healthCell(row as ConversationRow, context),
    },
    {
      field: 'health',
      title: t('askJoobyRuns.col.health'),
      width: 220,
      draw: (row) =>
        badgeChips(
          (row as ConversationRow).health,
          t,
          `conversations-badge-${(row as ConversationRow).id}`,
        ),
    },
    {
      field: 'inputTokens',
      title: t('askJoobyRuns.col.tokens'),
      width: 200,
      draw: (row) =>
        element('span', 'font-mono text-xs whitespace-nowrap', tokensText(row as ConversationRow)),
    },
  ]
}

export function conversationColumns(context: ConversationGridContext): GridColumn[] {
  const { t } = context

  return [
    {
      field: 'createdDate',
      title: t('askJoobyConversations.col.started'),
      width: 190,
      draw: (row) => startedCell(row as ConversationRow, context),
    },
    {
      field: 'title',
      title: t('askJoobyConversations.col.conversation'),
      minWidth: 320,
      draw: (row) => conversationCell(row as ConversationRow, context),
    },
    {
      field: 'origin',
      title: t('askJoobyConversations.col.origin'),
      width: 160,
      draw: (row) => originCell(row as ConversationRow, context),
    },
    {
      field: 'lastActivityDate',
      title: t('askJoobyConversations.col.lastActivity'),
      width: 170,
      format: (value) => context.when(typeof value === 'string' ? value : null),
    },
    {
      field: 'messages',
      title: t('askJoobyConversations.col.messages'),
      width: 120,
      type: 'number',
    },
    { field: 'turns', title: t('askJoobyConversations.col.turns'), width: 100, type: 'number' },
    ...(context.canReadTurns ? turnColumns(context) : []),
    {
      field: 'deleted',
      title: t('askJoobyConversations.col.marks'),
      width: 220,
      draw: (row) => marksCell(row as ConversationRow, context),
    },
    {
      field: '',
      title: t('crud.actions'),
      hiddenTitle: t('crud.actions'),
      width: 110,
      pinned: true,
      actions: () => [{ id: 'open', label: t('crud.open') }],
    },
  ]
}
