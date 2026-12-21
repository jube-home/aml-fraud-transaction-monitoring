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
import { sourceTone, type AskJoobySetting, type SettingSource } from './askJoobySettingsApi'

const sourceKeys: Record<SettingSource, string> = {
  Default: 'askJoobySettings.sources.Default',
  Environment: 'askJoobySettings.sources.Environment',
  Tenant: 'askJoobySettings.sources.Tenant',
}

type Translate = (key: string, named?: Record<string, unknown>) => string

export interface SettingColumnsContext {
  t: Translate
  canWrite: boolean
}

export interface SettingVersionColumnsContext {
  t: Translate
}

function text(value: unknown): string {
  return value === null || value === undefined || value === '' ? '–' : String(value)
}

export function settingColumns(context: SettingColumnsContext): GridColumn[] {
  const { t, canWrite } = context

  return [
    { field: 'label', title: t('environmentSettings.columns.key'), minWidth: 300 },
    { field: 'shown', title: t('ruleBuilder.value'), minWidth: 140, mono: true },
    {
      field: 'source',
      title: t('environmentSettings.columns.source'),
      width: 170,
      badge: (value) => ({
        label: t(sourceKeys[value as SettingSource]),
        tone: sourceTone(value as SettingSource),
      }),
    },
    {
      field: 'default',
      title: t('askJoobySettings.sources.Default'),
      minWidth: 120,
      mono: true,
      format: text,
    },
    {
      field: '',
      title: t('crud.actions'),
      hiddenTitle: t('crud.actions'),
      width: 110,
      pinned: true,
      actions: (row) => [
        {
          id: 'edit',
          label:
            canWrite && (row as AskJoobySetting).editable
              ? t('environmentSettings.edit')
              : t('crud.open'),
        },
      ],
    },
  ]
}

export function settingVersionColumns(context: SettingVersionColumnsContext): GridColumn[] {
  const { t } = context

  return [
    { field: 'versionText', title: t('approval.col.version'), width: 100, mono: true },
    {
      field: 'actionText',
      title: t('caseDetail.checklist.history.columns.action'),
      minWidth: 160,
    },
    { field: 'valueText', title: t('ruleBuilder.value'), minWidth: 160, mono: true },
    { field: 'createdUser', title: t('models.col.by'), minWidth: 140 },
    { field: 'whenText', title: t('approval.col.when'), minWidth: 180 },
    { field: 'changeNote', title: t('askJoobySettings.note'), minWidth: 200 },
    {
      field: '',
      title: t('crud.actions'),
      hiddenTitle: t('crud.actions'),
      width: 150,
      pinned: true,
      actions: (row) =>
        (row as { revertable: boolean }).revertable
          ? [{ id: 'revert', label: t('askJoobySettings.revert') }]
          : [],
    },
  ]
}
