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
import type { DeadRow } from './queueApi'

export interface QueueGridContext {
  t: (key: string) => string
  dateTime: (value: string) => string
  requeue: (id: number) => void
  remove: (id: number) => void
}

function element(tag: string, className: string, text?: string): HTMLElement {
  const created = document.createElement(tag)

  created.className = className
  if (text !== undefined) created.textContent = text

  return created
}

function button(label: string, className: string, testId: string, click: () => void): HTMLElement {
  const created = element('button', className, label)

  created.setAttribute('type', 'button')
  created.dataset.testid = testId
  created.addEventListener('click', click)

  return created
}

export function errorCell(row: DeadRow): HTMLElement {
  return element('span', 'whitespace-normal', row.lastError ?? '')
}

export function actionsCell(row: DeadRow, context: QueueGridContext): HTMLElement {
  const holder = element('div', 'flex gap-1 py-0.5')

  holder.append(
    button(
      context.t('queue.requeue'),
      actionButtonClass('requeue'),
      `queue-requeue-${row.id}`,
      () => context.requeue(row.id),
    ),
    button(context.t('queue.delete'), actionButtonClass('delete'), `queue-delete-${row.id}`, () =>
      context.remove(row.id),
    ),
  )

  return holder
}

export function deadColumns(context: QueueGridContext): GridColumn[] {
  const { t } = context

  return [
    { field: 'entityAnalysisModelGuid', title: t('queue.model'), mono: true, minWidth: 280 },
    { field: 'attempts', title: t('queue.attempts'), type: 'number', mono: true, width: 100 },
    {
      field: 'lastError',
      title: t('queue.error'),
      minWidth: 280,
      draw: (row) => errorCell(row as DeadRow),
    },
    { field: 'enqueuedBy', title: t('queue.by'), minWidth: 120 },
    {
      field: 'createdDate',
      title: t('queue.created'),
      mono: true,
      width: 190,
      format: (value) => context.dateTime(String(value)),
    },
    {
      field: '',
      title: '',
      hiddenTitle: t('queue.requeue'),
      width: 190,
      buttons: true,
      draw: (row) => actionsCell(row as DeadRow, context),
    },
  ]
}
