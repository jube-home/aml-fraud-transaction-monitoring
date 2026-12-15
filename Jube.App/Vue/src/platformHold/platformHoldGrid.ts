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

export interface PlatformHoldGridContext {
  t: (key: string, named?: Record<string, unknown>) => string
  dateTime: (value: string) => string
  number: (value: number) => string
}

export function nodeColumns(context: PlatformHoldGridContext): GridColumn[] {
  const { t, dateTime, number } = context

  const count = (value: unknown): string => number(Number(value ?? 0))

  return [
    { field: 'instance', title: t('platformHold.columns.instance'), minWidth: 180 },
    {
      field: 'state',
      title: t('platformHold.columns.state'),
      width: 160,
      badge: (value) => {
        if (value === 'stopped') return { label: t('platformHold.stateStopped'), tone: 'warning' }
        if (value === 'notResponding')
          return { label: t('platformHold.stateNotResponding'), tone: 'error' }

        return { label: t('platformHold.stateLive'), tone: 'success' }
      },
    },
    {
      field: 'reportedDate',
      title: t('platformHold.columns.reported'),
      minWidth: 170,
      format: (value) => (value ? dateTime(String(value)) : '–'),
    },
    {
      field: 'held',
      title: t('platformHold.columns.held'),
      width: 110,
      badge: (value) => ({
        label: value === true ? t('platformHold.yes') : t('platformHold.no'),
        tone: value === true ? 'warning' : 'neutral',
      }),
    },
    {
      field: 'quiesced',
      title: t('platformHold.columns.quiesced'),
      width: 130,
      badge: (value) => ({
        label: value === true ? t('platformHold.yes') : t('platformHold.no'),
        tone: value === true ? 'success' : 'neutral',
      }),
    },
    {
      field: 'invokeInFlight',
      title: t('platformHold.columns.invocations'),
      type: 'number',
      mono: true,
      width: 140,
      format: count,
    },
    {
      field: 'jobsRunning',
      title: t('platformHold.columns.jobs'),
      type: 'number',
      mono: true,
      width: 130,
      format: count,
    },
    {
      field: 'requestsInFlight',
      title: t('platformHold.columns.requests'),
      type: 'number',
      mono: true,
      width: 130,
      format: count,
    },
  ]
}
