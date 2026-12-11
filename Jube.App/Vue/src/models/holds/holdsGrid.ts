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

import type { GridColumn } from '../../components/dataGridTypes'
import { isPast, stateClass, stateText } from '../../cases/detail/holdText'
import { requestStatusKey, type ModelHold } from './api'

export interface HoldGridContext {
  t: (key: string) => string
  dateTime: (value: string) => string
}

export function isOverdue(hold: ModelHold): boolean {
  return hold.stateId === 1 && !!hold.dueDate && isPast(hold.dueDate)
}

export function holdColumns({ t, dateTime }: HoldGridContext): GridColumn[] {
  return [
    {
      field: 'stateId',
      title: t('models.holds.filter'),
      width: 120,
      draw: (row) => {
        const { stateId } = row as ModelHold
        const badge = document.createElement('span')

        badge.className = `badge badge-sm ${stateClass(stateId)}`
        badge.textContent = stateText(t, stateId)

        return badge
      },
    },
    { field: 'entryKeyValue', title: t('models.holds.key'), mono: true, minWidth: 160 },
    { field: 'rangeName', title: t('models.holds.range'), minWidth: 140 },
    {
      field: 'elevation',
      title: t('models.holds.elevation'),
      mono: true,
      align: 'end',
      width: 100,
    },
    {
      field: 'stampedDate',
      title: t('caseDetail.hold.heldSince'),
      mono: true,
      width: 170,
      format: (value) => (value ? dateTime(String(value)) : ''),
    },
    {
      field: 'dueDate',
      title: t('caseDetail.hold.duePeriod'),
      mono: true,
      width: 200,
      draw: (row) => {
        const hold = row as ModelHold
        const cell = document.createElement('span')

        if (hold.stateId !== 1 || !hold.dueDate) return cell

        cell.textContent = dateTime(hold.dueDate)

        if (isOverdue(hold)) {
          cell.className = 'badge badge-error badge-sm'
          cell.textContent = `${t('models.holds.overdue')} ${cell.textContent}`
          cell.dataset.testid = 'held-payment-overdue'
        }

        return cell
      },
    },
    {
      field: 'request',
      title: t('models.holds.request'),
      minWidth: 150,
      format: (value) => {
        const request = value as ModelHold['request']

        return request ? t(requestStatusKey(request.statusId)) : ''
      },
    },
  ]
}
