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
import { outcomeKey, verdictTone, type ReplayResult } from './replayApi'

export interface ReplayGridContext {
  t: (key: string, named?: Record<string, unknown>) => string
  open: (id: number) => void
}

function element(tag: string, className: string, text?: string): HTMLElement {
  const created = document.createElement(tag)

  created.className = className
  if (text !== undefined) created.textContent = text

  return created
}

export function caseCell(row: ReplayResult, context: ReplayGridContext): HTMLElement {
  const holder = element('div', 'flex flex-col items-start py-0.5 leading-tight')
  const button = element('button', 'link text-start', row.caseKeyValue ?? String(row.caseId))

  button.setAttribute('type', 'button')
  button.dataset.testid = `replay-result-open-${row.id}`
  button.addEventListener('click', () => context.open(row.id))
  holder.append(button)
  holder.append(element('span', 'text-xs text-base-content/70', row.caseWorkflowName ?? ''))

  return holder
}

export function auditCell(row: ReplayResult, context: ReplayGridContext): HTMLElement {
  const holder = element('div', 'flex flex-wrap items-center gap-1 py-0.5')

  if (row.dispositionId !== null) {
    holder.append(
      element(
        'span',
        'badge badge-sm badge-info whitespace-nowrap',
        context.t(`replay.dispositions.${row.dispositionId}`),
      ),
    )
  } else if (row.verdictId !== 1) {
    holder.append(
      element(
        'span',
        'badge badge-sm badge-warning whitespace-nowrap',
        context.t('replay.audit.none'),
      ),
    )
  }

  if (row.notes > 0) {
    holder.append(
      element(
        'span',
        'text-xs text-base-content/70 whitespace-nowrap',
        context.t('replay.audit.notes', { count: row.notes }),
      ),
    )
  }

  holder.dataset.testid = `replay-result-audit-${row.id}`

  return holder
}

export function resultColumns(context: ReplayGridContext): GridColumn[] {
  const { t } = context

  return [
    {
      field: 'caseKeyValue',
      title: t('replay.result.case'),
      minWidth: 200,
      draw: (row) => caseCell(row as ReplayResult, context),
    },
    {
      field: 'verdictId',
      title: t('replay.result.verdict'),
      width: 160,
      badge: (value) => ({
        label: t(`replay.verdicts.${Number(value)}`),
        tone: verdictTone(Number(value)),
      }),
    },
    {
      field: 'humanOutcomeId',
      title: t('replay.result.human'),
      width: 150,
      format: (value) => t(`replay.outcomes.${outcomeKey(Number(value))}`),
    },
    {
      field: 'recommendedOutcomeId',
      title: t('replay.result.agent'),
      width: 150,
      format: (value) =>
        t(
          `replay.outcomes.${outcomeKey(value === null || value === undefined ? null : Number(value))}`,
        ),
    },
    {
      field: 'rationale',
      title: t('replay.result.reason'),
      minWidth: 320,
      draw: (row) =>
        element(
          'span',
          'line-clamp-2 text-xs whitespace-normal',
          (row as ReplayResult).rationale ?? '',
        ),
    },
    {
      field: 'dispositionId',
      title: t('replay.audit.column'),
      width: 220,
      draw: (row) => auditCell(row as ReplayResult, context),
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
