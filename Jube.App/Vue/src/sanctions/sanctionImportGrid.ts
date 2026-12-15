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
import { importStatusLabelKey, importStatusTone, sanctionImportCountFields } from './api'

export interface SanctionImportGridContext {
  t: (key: string, named?: Record<string, unknown>) => string
  dateTime: (value: string) => string
  number: (value: number) => string
}

export function importColumns(context: SanctionImportGridContext): GridColumn[] {
  const { t, dateTime, number } = context

  const when = (value: unknown): string => (value ? dateTime(String(value)) : '–')
  const count = (value: unknown): string =>
    value === null || value === undefined ? '–' : number(Number(value))

  return [
    {
      field: 'createdDate',
      title: t('sanctionsLoader.columns.created'),
      minWidth: 170,
      format: when,
    },
    {
      field: 'createdUser',
      title: t('sanctionsLoader.columns.createdBy'),
      minWidth: 140,
      format: (value) => (value ? String(value) : '–'),
    },
    {
      field: 'fileName',
      title: t('sanctionsLoader.columns.file'),
      minWidth: 200,
      format: (value) => (value ? String(value) : t('sanctionsLoader.byLoader')),
    },
    {
      field: 'statusId',
      title: t('sanctionsLoader.columns.status'),
      width: 130,
      badge: (value) => ({
        label: t(importStatusLabelKey(Number(value))),
        tone: importStatusTone(Number(value)),
      }),
    },
    ...sanctionImportCountFields.map(({ field, labelKey }): GridColumn => ({
      field,
      title: t(labelKey),
      type: 'number',
      mono: true,
      width: 120,
      format: count,
    })),
  ]
}
