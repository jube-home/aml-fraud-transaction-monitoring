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
import { sourceLabelKey, sourceTone } from './environmentSettingsApi'

export interface EnvironmentSettingsGridContext {
  t: (key: string, named?: Record<string, unknown>) => string
}

export function settingColumns(context: EnvironmentSettingsGridContext): GridColumn[] {
  const { t } = context

  const text = (value: unknown): string =>
    value === null || value === undefined || value === '' ? '–' : String(value)

  return [
    { field: 'key', title: t('environmentSettings.columns.key'), minWidth: 260, mono: true },
    {
      field: 'value',
      title: t('environmentSettings.columns.running'),
      minWidth: 260,
      mono: true,
      format: text,
    },
    {
      field: 'sourceId',
      title: t('environmentSettings.columns.source'),
      width: 190,
      badge: (value) => ({
        label: t(sourceLabelKey(Number(value))),
        tone: sourceTone(Number(value)),
      }),
    },
    {
      field: 'overrideValue',
      title: t('environmentSettings.columns.override'),
      minWidth: 220,
      mono: true,
      format: text,
    },
    {
      field: '',
      title: t('crud.actions'),
      hiddenTitle: t('crud.actions'),
      width: 110,
      pinned: true,
      actions: () => [{ id: 'edit', label: t('environmentSettings.edit') }],
    },
  ]
}
