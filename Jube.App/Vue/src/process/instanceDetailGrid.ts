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
import {
  formatWhen,
  variableTypeKeys,
  type ProcessActivity,
  type ProcessIncident,
  type ProcessStep,
  type ProcessVariable,
} from './instanceApi'
import type { InstanceGridContext } from './instanceGrid'

function dateColumn(field: string, title: string, locale: string, missing = ''): GridColumn {
  return {
    field,
    title,
    type: 'date',
    format: (value) => (value ? formatWhen(String(value), locale) : missing),
  }
}

export function incidentRows(incidents: ProcessIncident[], { t }: InstanceGridContext) {
  return incidents.map((incident) => ({
    ...incident,
    status: incident.open
      ? t('processInstances.incidentOpen')
      : t('processInstances.incidentResolved'),
  }))
}

export function incidentColumns(
  { t, locale }: InstanceGridContext,
  retrying: boolean,
): GridColumn[] {
  return [
    { field: 'activityId', title: t('processInstances.activity') },
    { field: 'type', title: t('processInstances.type') },
    {
      field: 'message',
      title: t('processInstances.message'),
      minWidth: 240,
      draw: (row) => wrappedCell((row as ProcessIncident).message ?? ''),
    },
    dateColumn('timestamp', t('processInstances.raised'), locale),
    { field: 'status', title: t('processInstances.status') },
    {
      field: 'retry',
      title: '',
      width: 110,
      actions: (row) =>
        (row as ProcessIncident).canRetry
          ? [{ id: 'retry', label: t('processInstances.retry'), disabled: retrying }]
          : [],
    },
  ]
}

export function activityRows(activities: ProcessActivity[], { t }: InstanceGridContext) {
  return activities.map((activity, index) => ({
    index,
    activity: activity.name ?? activity.activityId,
    type: activity.cancelled
      ? `${activity.type} (${t('processInstances.canceled')})`
      : activity.type,
    started: activity.startTime,
    ended: activity.endTime,
  }))
}

export function activityColumns({ t, locale }: InstanceGridContext): GridColumn[] {
  return [
    { field: 'activity', title: t('processInstances.activity') },
    { field: 'type', title: t('processInstances.type') },
    dateColumn('started', t('processInstances.started'), locale),
    dateColumn('ended', t('processInstances.ended'), locale),
  ]
}

export function stepRows(steps: ProcessStep[], { t }: InstanceGridContext) {
  return steps.map((step, index) => ({
    index,
    topic: step.topic,
    agentRun: step.correlationId ? t('processInstances.agentRun', { key: step.correlationId }) : '',
    status: t(`processInstances.stepStatuses.${step.status}`),
    attempts: step.attempts,
    code: step.errorCode ?? '',
    acknowledged: step.acknowledgedDate,
  }))
}

export function stepColumns({ t, locale }: InstanceGridContext): GridColumn[] {
  return [
    {
      field: 'topic',
      title: t('processInstances.topic'),
      minWidth: 240,
      draw: (row) => {
        const step = row as { topic: string; agentRun: string }

        return wrappedCell(step.topic, step.agentRun)
      },
    },
    { field: 'status', title: t('processInstances.status') },
    { field: 'attempts', title: t('processInstances.attempts') },
    { field: 'code', title: t('processInstances.code') },
    dateColumn(
      'acknowledged',
      t('processInstances.acknowledged'),
      locale,
      t('processInstances.notYet'),
    ),
  ]
}

export function variableRows(variables: ProcessVariable[], { t }: InstanceGridContext) {
  return variables.map((variable) => ({
    name: variable.name,
    type: t(variableTypeKeys[variable.typeId] ?? variableTypeKeys[1]!),
    value: variable.value ?? '',
  }))
}

export function variableColumns({ t }: InstanceGridContext): GridColumn[] {
  return [
    { field: 'name', title: t('processInstances.name') },
    { field: 'type', title: t('processInstances.type') },
    {
      field: 'value',
      title: t('processInstances.value'),
      minWidth: 320,
      draw: (row) => wrappedCell((row as { value: string }).value),
    },
  ]
}
