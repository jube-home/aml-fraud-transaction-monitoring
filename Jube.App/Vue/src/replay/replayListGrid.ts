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
import { actionButtonClass } from '../components/gridActionTones'
import { percent, replayState, stateTone, toneClass, type Replay } from './replayApi'

export interface ReplayListContext {
  t: (key: string, named?: Record<string, unknown>) => string
  dateTime: (value: string) => string
  selected: () => string[]
  toggle: (guid: string, checked: boolean) => void
}

function element(tag: string, className: string, text?: string): HTMLElement {
  const created = document.createElement(tag)

  created.className = className
  if (text !== undefined) created.textContent = text

  return created
}

export function selectCell(row: Replay, context: ReplayListContext): HTMLElement {
  const box = element('input', 'checkbox checkbox-xs') as HTMLInputElement

  box.type = 'checkbox'
  box.value = row.guid
  box.checked = context.selected().includes(row.guid)
  box.disabled = row.statusId !== replayState.completed
  box.setAttribute('aria-label', context.t('replay.select'))
  box.dataset.testid = `replay-select-${row.guid}`
  box.addEventListener('change', () => context.toggle(row.guid, box.checked))

  return box
}

export function requestedCell(row: Replay, context: ReplayListContext): HTMLElement {
  const holder = element('div', 'flex flex-col leading-tight py-0.5')

  holder.append(element('span', '', context.dateTime(row.createdDate)))
  holder.append(element('span', 'text-xs text-base-content/70', row.createdUser))

  return holder
}

export function promptCell(row: Replay, context: ReplayListContext): HTMLElement {
  const holder = element('div', 'flex flex-col leading-tight py-0.5')

  holder.append(
    element(
      'span',
      '',
      row.builtInPrompt ? context.t('replay.builtIn') : context.t('replay.custom'),
    ),
  )
  holder.append(
    element('span', 'font-mono text-xs text-base-content/70', row.agentDefinitionHash.slice(0, 10)),
  )

  return holder
}

export function stateCell(row: Replay, context: ReplayListContext): HTMLElement {
  const badge = element(
    'span',
    `badge badge-sm whitespace-nowrap ${toneClass('badge', stateTone(row.statusId))}`,
    context.t(`replay.states.${row.statusId}`),
  )

  badge.dataset.testid = `replay-state-${row.guid}`

  return badge
}

export function missedCell(row: Replay): HTMLElement {
  return element('span', row.missedRisk > 0 ? 'text-error' : '', String(row.missedRisk))
}

export function auditStateCell(row: Replay, context: ReplayListContext): HTMLElement {
  if (row.awaitingAudit > 0) {
    const waiting = element(
      'span',
      'badge badge-sm badge-warning whitespace-nowrap',
      context.t('replay.audit.waiting', { count: row.awaitingAudit }),
    )

    waiting.dataset.testid = `replay-awaiting-${row.guid}`

    return waiting
  }

  if (row.audited > 0) {
    return element(
      'span',
      'badge badge-sm badge-success whitespace-nowrap',
      context.t('replay.audit.done', { count: row.audited }),
    )
  }

  return element('span', '')
}

export function openCell(
  row: Replay,
  context: ReplayListContext,
  open: (guid: string) => void,
): HTMLElement {
  const button = element('button', actionButtonClass('open'), context.t('crud.open'))

  button.setAttribute('type', 'button')
  button.dataset.testid = `replay-open-${row.guid}`
  button.addEventListener('click', () => open(row.guid))

  return button
}

export function replayColumns(
  context: ReplayListContext,
  open: (guid: string) => void,
): GridColumn[] {
  const { t } = context

  return [
    {
      field: 'guid',
      title: t('replay.select'),
      hiddenTitle: t('replay.select'),
      width: 56,
      draw: (row) => selectCell(row as Replay, context),
    },
    {
      field: 'createdDate',
      title: t('replay.requested'),
      minWidth: 170,
      draw: (row) => requestedCell(row as Replay, context),
    },
    {
      field: 'statusId',
      title: t('replay.status'),
      width: 130,
      draw: (row) => stateCell(row as Replay, context),
    },
    {
      field: 'builtInPrompt',
      title: t('replay.prompt'),
      minWidth: 140,
      draw: (row) => promptCell(row as Replay, context),
    },
    {
      field: 'modelName',
      title: t('replay.model'),
      minWidth: 120,
      format: (value) => (value ? String(value) : '–'),
    },
    { field: 'casesSelected', title: t('replay.selected'), type: 'number', mono: true, width: 100 },
    { field: 'scored', title: t('replay.scored'), type: 'number', mono: true, width: 90 },
    { field: 'agreed', title: t('replay.agreed'), type: 'number', mono: true, width: 90 },
    {
      field: 'missedRisk',
      title: t('replay.missed'),
      type: 'number',
      mono: true,
      width: 90,
      draw: (row) => missedCell(row as Replay),
    },
    { field: 'overEscalation', title: t('replay.over'), type: 'number', mono: true, width: 90 },
    {
      field: 'agreementRate',
      title: t('replay.rate'),
      mono: true,
      width: 90,
      format: (value) => percent(value === null || value === undefined ? null : Number(value)),
    },
    {
      field: 'awaitingAudit',
      title: t('replay.audit.column'),
      minWidth: 160,
      draw: (row) => auditStateCell(row as Replay, context),
    },
    {
      field: '',
      title: '',
      hiddenTitle: t('crud.actions'),
      width: 100,
      buttons: true,
      draw: (row) => openCell(row as Replay, context, open),
    },
  ]
}
