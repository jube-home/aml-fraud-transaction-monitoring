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
import { shareDigits, tagField, type SignalGridRow } from './monitoring'

function element(tag: string, className: string, text?: string): HTMLElement {
  const created = document.createElement(tag)

  created.className = className
  if (text !== undefined) created.textContent = text

  return created
}

export function statusClass(id: number): string {
  return id === 4
    ? 'badge-error'
    : id === 3 || id === 5
      ? 'badge-warning'
      : id === 2
        ? 'badge-success'
        : 'badge-ghost'
}

export interface SignalGridContext {
  t: (key: string) => string
  tags: readonly string[]
  scores: boolean
  number: (value: number) => string
  percent: (value: number, digits?: number) => string
  fixed: (value: number | null, digits?: number) => string
}

export function driftClass(id: number): string {
  return id === 3 ? 'badge-error' : id === 2 ? 'badge-warning' : 'badge-success'
}

export function countCell(count: number, whole: number, context: SignalGridContext): HTMLElement {
  const holder = element('span', 'inline-flex items-baseline gap-2 font-mono tabular-nums')

  holder.append(element('span', '', context.number(count)))

  if (whole > 0 && count > 0)
    holder.append(
      element(
        'span',
        'text-base-content/60 text-xs',
        context.percent(count / whole, shareDigits(count / whole)),
      ),
    )

  return holder
}

export function driftCell(row: SignalGridRow, context: SignalGridContext): HTMLElement {
  if (row.driftStatusId === null)
    return element('span', 'text-base-content/60 text-xs', context.t('governance.noDrift'))

  const badge = element(
    'span',
    `badge badge-sm ${driftClass(row.driftStatusId)}`,
    context.t(`governance.drifts.${row.driftStatusId}`),
  )

  badge.dataset.testid = `governance-signal-drift-${row.key}`

  return badge
}

export function reviewCell(row: SignalGridRow, context: SignalGridContext): HTMLElement {
  if (row.reviewStatusId === null) return element('span', '')

  return element(
    'span',
    `badge badge-sm ${statusClass(row.reviewStatusId)}`,
    context.t(`governance.statuses.${row.reviewStatusId}`),
  )
}

export function signalColumns(context: SignalGridContext): GridColumn[] {
  const { t, tags, scores, number, fixed } = context

  return [
    { field: 'name', title: t(scores ? 'governance.score' : 'governance.rule'), minWidth: 220 },
    ...(scores
      ? [
          {
            field: 'threshold',
            title: t('governance.threshold'),
            type: 'number',
            mono: true,
            width: 120,
            format: (value) => (value === null ? '' : `≥ ${fixed(Number(value), 2)}`),
          } satisfies GridColumn,
          {
            field: 'observed',
            title: t('governance.scored'),
            type: 'number',
            mono: true,
            width: 110,
            format: (value) => number(Number(value)),
          } satisfies GridColumn,
        ]
      : []),
    {
      field: 'fired',
      title: t(scores ? 'governance.breached' : 'governance.activated'),
      type: 'number',
      width: 150,
      draw: (row) => {
        const signal = row as SignalGridRow

        return countCell(signal.fired, signal.observed, context)
      },
    },
    ...tags.map((tag, index): GridColumn => ({
      field: tagField(index),
      title: tag,
      type: 'number',
      width: 150,
      draw: (row) => {
        const signal = row as SignalGridRow

        return countCell(signal.tagCounts[index] ?? 0, signal.fired, context)
      },
    })),
    {
      field: 'untagged',
      title: t('governance.untagged'),
      type: 'number',
      width: 132,
      draw: (row) => {
        const signal = row as SignalGridRow

        return countCell(signal.untagged, signal.fired, context)
      },
    },
    {
      field: 'held',
      title: t('governance.held'),
      type: 'number',
      mono: true,
      width: 90,
      format: (value) => number(Number(value)),
    },
    {
      field: 'declined',
      title: t('governance.declined'),
      type: 'number',
      mono: true,
      width: 100,
      format: (value) => number(Number(value)),
    },
    {
      field: 'driftStatusId',
      title: t('governance.drift'),
      width: 130,
      draw: (row) => driftCell(row as SignalGridRow, context),
    },
    ...(scores
      ? [
          {
            field: 'reviewStatusId',
            title: t('governance.status'),
            width: 150,
            draw: (row) => reviewCell(row as SignalGridRow, context),
          } satisfies GridColumn,
        ]
      : []),
  ]
}
