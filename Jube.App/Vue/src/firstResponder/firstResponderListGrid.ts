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
import { statusLabelKey, statusTone } from './firstResponderApi'

export interface FirstResponderListContext {
  t: (key: string, named?: Record<string, unknown>) => string
  dateTime: (value: string) => string
  number: (value: number) => string
}

export function instanceColumns(context: FirstResponderListContext): GridColumn[] {
  const { t, dateTime, number } = context

  const when = (value: unknown): string => (value ? dateTime(String(value)) : '–')
  const count = (value: unknown): string => number(Number(value ?? 0))

  return [
    {
      field: 'createdDate',
      title: t('firstResponder.columns.created'),
      minWidth: 170,
      format: when,
    },
    {
      field: 'windowFromDate',
      title: t('firstResponder.columns.windowFrom'),
      minWidth: 170,
      format: when,
    },
    {
      field: 'windowToDate',
      title: t('firstResponder.columns.windowTo'),
      minWidth: 170,
      format: when,
    },
    {
      field: 'statusId',
      title: t('firstResponder.columns.status'),
      width: 130,
      badge: (value) => ({
        label: t(statusLabelKey(Number(value))),
        tone: statusTone(Number(value)),
      }),
    },
    {
      field: 'checksEvaluated',
      title: t('firstResponder.columns.checks'),
      type: 'number',
      mono: true,
      width: 150,
      format: count,
    },
    {
      field: 'alertCount',
      title: t('firstResponder.columns.alerts'),
      type: 'number',
      mono: true,
      width: 100,
      format: count,
    },
    {
      field: 'newAlertCount',
      title: t('firstResponder.columns.newAlerts'),
      type: 'number',
      mono: true,
      width: 120,
      format: count,
    },
    {
      field: 'noteCount',
      title: t('firstResponder.columns.notes'),
      type: 'number',
      mono: true,
      width: 100,
      format: count,
    },
    {
      field: 'createdUser',
      title: t('firstResponder.columns.createdBy'),
      minWidth: 140,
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
