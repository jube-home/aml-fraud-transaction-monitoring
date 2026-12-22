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

import type { Translate } from '../cases/duration'
import type { GridBadge, GridColumn } from '../components/dataGridTypes'
import { formatWhen } from './instanceApi'
import { searchRowState, searchRowStateNames, type SearchRow } from './searchApi'
import { duration } from './statusApi'

export interface InstanceGridContext {
  t: Translate
  locale: string
}

export interface InstanceGridRow extends SearchRow {
  process: string
  about: string
  step: string
  waiting: string
  age: string
  due: string
  result: string
  attention: string
}

export interface InstanceGridCells {
  process?: (row: InstanceGridRow) => Element
  about?: (row: InstanceGridRow) => Element
}

export function instanceAge(row: SearchRow, t: Translate): string {
  const end = row.endedDate === null ? Date.now() : new Date(row.endedDate).getTime()
  const { unit, value } = duration(Math.max((end - new Date(row.createdDate).getTime()) / 1000, 0))

  return t(`processStatus.durations.${unit}`, { n: value })
}

export function instanceWaiting(row: SearchRow, t: Translate): string {
  if (row.waitingOnKindId === null || row.stateId !== searchRowState.running) return ''

  const kind = t(`processSearch.waiting.${row.waitingOnKindId}`)

  return row.waitingOnName ? `${kind}: ${row.waitingOnName}` : kind
}

export function instanceRow(row: SearchRow, context: InstanceGridContext): InstanceGridRow {
  const running = row.stateId === searchRowState.running

  return {
    ...row,
    process: row.definitionName ?? row.definitionKey,
    about: row.caseKeyValue ?? row.businessKey,
    step: running ? (row.stepName ?? '') : '',
    waiting: instanceWaiting(row, context.t),
    age: instanceAge(row, context.t),
    due: running ? formatWhen(row.dueDate, context.locale) : '',
    result: running ? '' : (row.outcome ?? ''),
    attention: row.hasIncident ? 'incident' : row.overdue && running ? 'overdue' : '',
  }
}

export function instanceStateBadge(value: unknown, t: Translate): GridBadge {
  const label = t(`processSearch.rowStates.${searchRowStateNames[Number(value)]}`)

  if (value === searchRowState.running) return { label, tone: 'info' }

  return { label, tone: value === searchRowState.completed ? 'success' : 'warning' }
}

export function attentionCell(row: InstanceGridRow, t: Translate): HTMLElement {
  const holder = document.createElement('span')

  holder.className = 'flex flex-wrap items-center gap-1'

  const add = (key: string, text: string): void => {
    const badge = document.createElement('span')

    badge.className = 'badge badge-sm badge-error'
    badge.textContent = text
    badge.dataset.testid = `search-${key}-${row.instanceId}`
    holder.append(badge)
  }

  if (row.hasIncident) add('incident', t('processSearch.incident'))
  if (row.overdue && row.stateId === searchRowState.running)
    add('overdue', t('processSearch.overdue'))

  return holder
}

export function instanceColumns(
  context: InstanceGridContext,
  cells: InstanceGridCells = {},
): GridColumn[] {
  const { t } = context
  const { process, about } = cells

  return [
    ...(process
      ? [
          {
            field: 'process',
            title: t('processSearch.col.process'),
            minWidth: 180,
            draw: (row: object) => process(row as InstanceGridRow),
          },
        ]
      : []),
    about
      ? {
          field: 'about',
          title: t('processSearch.col.case'),
          minWidth: 180,
          mono: true,
          draw: (row: object) => about(row as InstanceGridRow),
        }
      : { field: 'about', title: t('processSearch.col.case'), minWidth: 180, mono: true },
    {
      field: 'stateId',
      title: t('processSearch.col.state'),
      width: 130,
      badge: (value) => instanceStateBadge(value, t),
    },
    { field: 'step', title: t('processSearch.col.step'), minWidth: 200 },
    { field: 'waiting', title: t('processSearch.col.waiting'), width: 220 },
    { field: 'age', title: t('processSearch.col.age'), width: 110, mono: true },
    { field: 'due', title: t('processSearch.col.due'), width: 190, mono: true },
    {
      field: 'attention',
      title: t('processSearch.col.overdue'),
      width: 170,
      draw: (row) => attentionCell(row as InstanceGridRow, t),
    },
    { field: 'startedUser', title: t('processSearch.col.startedBy'), width: 150 },
    { field: 'result', title: t('processSearch.col.outcome'), width: 200 },
    {
      field: '',
      title: t('process.actions'),
      hiddenTitle: t('process.actions'),
      width: 110,
      pinned: true,
      actions: () => [{ id: 'open', label: t('processSearch.open') }],
    },
  ]
}
