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
import { wrappedCell } from '../components/gridCells'
import type { Translate } from '../cases/duration'
import { definitionLabel } from './definitionName'
import { gridLink, gridText } from './gridLink'
import { formatWhen } from './instanceApi'
import type { StepStatistic } from './searchApi'

export interface StatusGridContext {
  t: Translate
  locale: string
}

export interface StatisticLink {
  href: string
  open: () => void
}

export type StatisticLinker = (
  row: StepStatistic,
  extra: { overdue?: boolean; hasIncident?: boolean },
) => StatisticLink

function when(title: string, locale: string, field = 'createdDate'): GridColumn {
  return {
    field,
    title,
    type: 'date',
    format: (value) => formatWhen((value as string | null) ?? null, locale),
  }
}

function eventColumns({ t }: StatusGridContext): GridColumn[] {
  return [
    {
      field: 'eventKind',
      title: t('processStatus.event'),
      format: (value) => t(`processStatus.eventKinds.${value}`),
    },
    { field: 'businessKey', title: t('processStatus.businessKey'), mono: true },
  ]
}

export function backlogColumns(
  { t }: StatusGridContext,
  span: (seconds: number | null) => string,
): GridColumn[] {
  return [
    { field: 'topic', title: t('processStatus.topic'), mono: true, minWidth: 240 },
    { field: 'waiting', title: t('processStatus.waiting'), mono: true },
    { field: 'locked', title: t('processStatus.locked'), mono: true },
    {
      field: 'oldestWaitingSeconds',
      title: t('processStatus.oldestWait'),
      format: (value) => span((value as number | null) ?? null),
    },
  ]
}

export function deadColumns(
  context: StatusGridContext,
  mayRequeue: boolean,
  requeuing: boolean,
): GridColumn[] {
  const { t, locale } = context
  const columns: GridColumn[] = [
    ...eventColumns(context),
    { field: 'attempts', title: t('processStatus.attempts'), mono: true },
    { field: 'reasonCode', title: t('processStatus.reason') },
    when(t('processStatus.created'), locale),
  ]

  if (mayRequeue)
    columns.push({
      field: 'requeue',
      title: '',
      width: 120,
      actions: () => [{ id: 'requeue', label: t('processStatus.requeue'), disabled: requeuing }],
    })

  return columns
}

export function emissionColumns(context: StatusGridContext): GridColumn[] {
  const { t, locale } = context

  return [
    ...eventColumns(context),
    {
      field: 'status',
      title: t('processStatus.outcome'),
      format: (value) => t(`processStatus.emissionStatuses.${value}`),
    },
    { field: 'reasonCode', title: t('processStatus.reason') },
    when(t('processStatus.created'), locale),
  ]
}

export function definitionRows<T extends { definitionKey: string; definitionName?: string | null }>(
  definitions: T[],
) {
  return definitions.map((row) => ({
    ...row,
    process: definitionLabel(row.definitionName, row.definitionKey),
  }))
}

export function definitionColumns({ t, locale }: StatusGridContext): GridColumn[] {
  return [
    { field: 'process', title: t('processStatus.process'), minWidth: 240 },
    { field: 'approvedVersion', title: t('processStatus.approvedVersion'), mono: true },
    { field: 'instancesStarted', title: t('processStatus.instancesStarted'), mono: true },
    when(t('processStatus.lastStarted'), locale, 'lastStarted'),
  ]
}

export function stepColumns(
  { t }: StatusGridContext,
  link: StatisticLinker,
  minutes: (value: number | null) => string,
  firstTitle: string = t('processStatus.process'),
): GridColumn[] {
  const count = (
    field: 'running' | 'overdue' | 'incidents',
    title: string,
    extra: Parameters<StatisticLinker>[1],
  ): GridColumn => ({
    field,
    title,
    mono: true,
    draw: (data) => {
      const row = data as StepStatistic

      return row[field] > 0
        ? gridLink({ text: String(row[field]), className: 'link', ...link(row, extra) })
        : gridText(String(row[field]))
    },
  })
  const plain = (
    field: string,
    title: string,
    text: (row: StepStatistic) => string,
    className = '',
  ): GridColumn => ({
    field,
    title,
    draw: (data) => {
      const row = data as StepStatistic

      return wrappedCell(text(row), '', row.stepName === '' ? 'font-semibold' : className)
    },
  })

  return [
    plain('process', firstTitle, (row) =>
      row.stepName === '' ? (row.definitionName ?? row.definitionKey) : row.stepName,
    ),
    count('running', t('processStatus.running'), {}),
    plain('completedLast24Hours', t('processStatus.completedDay'), (row) =>
      String(row.completedLast24Hours),
    ),
    count('overdue', t('processStatus.overdueColumn'), { overdue: true }),
    count('incidents', t('processStatus.incidentsColumn'), { hasIncident: true }),
    plain('averageMinutesInStep', t('processStatus.averageInStep'), (row) =>
      minutes(row.averageMinutesInStep),
    ),
  ]
}
