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
import { kindLabelKey, statusLabelKey, statusTone } from './archiveKeysApi'

export interface ArchiveKeysGridContext {
  t: (key: string, named?: Record<string, unknown>) => string
  dateTime: (value: string) => string
  number: (value: number) => string
  percent: (value: number) => string
}

export function fieldColumns(context: ArchiveKeysGridContext): GridColumn[] {
  const { t, dateTime, number, percent } = context

  const when = (value: unknown): string => (value ? dateTime(String(value)) : '–')
  const count = (value: unknown): string => number(Number(value ?? 0))

  return [
    { field: 'tenantName', title: t('archiveKeys.columns.tenant'), minWidth: 130 },
    { field: 'entityAnalysisModelName', title: t('archiveKeys.columns.model'), minWidth: 150 },
    { field: 'key', title: t('archiveKeys.columns.key'), minWidth: 160, mono: true },
    {
      field: 'sourceKindId',
      title: t('archiveKeys.columns.kind'),
      minWidth: 150,
      format: (value) => t(kindLabelKey(Number(value))),
    },
    {
      field: 'statusId',
      title: t('archiveKeys.columns.status'),
      width: 170,
      badge: (value) => ({
        label: t(statusLabelKey(Number(value))),
        tone: statusTone(Number(value)),
      }),
    },
    {
      field: 'percent',
      title: t('archiveKeys.columns.progress'),
      type: 'number',
      mono: true,
      width: 100,
      format: (value) => percent(Number(value ?? 0) / 100),
    },
    {
      field: 'scanned',
      title: t('archiveKeys.columns.scanned'),
      type: 'number',
      mono: true,
      width: 120,
      format: count,
    },
    {
      field: 'withValue',
      title: t('archiveKeys.columns.withValue'),
      type: 'number',
      mono: true,
      width: 120,
      format: count,
    },
    {
      field: 'inserted',
      title: t('archiveKeys.columns.inserted'),
      type: 'number',
      mono: true,
      width: 110,
      format: count,
    },
    {
      field: 'updated',
      title: t('archiveKeys.columns.updated'),
      type: 'number',
      mono: true,
      width: 110,
      format: count,
    },
    {
      field: 'castFailed',
      title: t('archiveKeys.columns.castFailed'),
      type: 'number',
      mono: true,
      width: 120,
      format: count,
    },
    { field: 'requestedUser', title: t('archiveKeys.columns.requestedBy'), minWidth: 130 },
    {
      field: 'requestedDate',
      title: t('archiveKeys.columns.requested'),
      minWidth: 170,
      format: when,
    },
    {
      field: 'completedDate',
      title: t('archiveKeys.columns.completed'),
      minWidth: 170,
      format: when,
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

export function storageColumns(
  context: ArchiveKeysGridContext & { bytes: (value: number) => string },
): GridColumn[] {
  const { t, number, bytes } = context

  return [
    { field: 'indexName', title: t('archiveKeys.storage.name'), minWidth: 220, mono: true },
    {
      field: 'indexSizeBytes',
      title: t('archiveKeys.storage.size'),
      type: 'number',
      mono: true,
      width: 110,
      format: (value) => bytes(Number(value ?? 0)),
    },
    {
      field: 'indexScans',
      title: t('archiveKeys.storage.scans'),
      type: 'number',
      mono: true,
      width: 110,
      format: (value) => number(Number(value ?? 0)),
    },
    {
      field: 'isUnique',
      title: t('archiveKeys.storage.unique'),
      width: 100,
      format: (value) => (value ? t('crud.yes') : t('crud.no')),
    },
    {
      field: 'isValid',
      title: t('archiveKeys.storage.valid'),
      width: 130,
      badge: (value) =>
        value
          ? { label: t('archiveKeys.storage.validYes'), tone: 'success' }
          : { label: t('archiveKeys.storage.validNo'), tone: 'error' },
    },
    {
      field: 'predicate',
      title: t('archiveKeys.storage.filter'),
      minWidth: 220,
      mono: true,
      format: (value) => (value ? String(value) : t('archiveKeys.storage.unfiltered')),
    },
  ]
}

export function estimateColumns(context: ArchiveKeysGridContext): GridColumn[] {
  const { t, number, percent } = context

  return [
    { field: 'key', title: t('archiveKeys.columns.key'), minWidth: 220, mono: true },
    {
      field: 'frequency',
      title: t('archiveKeys.storage.share'),
      type: 'number',
      mono: true,
      width: 150,
      format: (value) => percent(Number(value ?? 0)),
    },
    {
      field: 'estimatedRows',
      title: t('archiveKeys.storage.rows'),
      type: 'number',
      mono: true,
      width: 170,
      format: (value) => number(Math.round(Number(value ?? 0))),
    },
  ]
}
