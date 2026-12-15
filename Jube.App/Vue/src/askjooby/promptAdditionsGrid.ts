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
import { promptAdditionAction, type PromptAddition } from './promptAdditionsApi'

type Translate = (key: string, named?: Record<string, unknown>) => string

export interface AdditionColumnsContext {
  t: Translate
  canWrite: boolean
}

export interface AdditionVersionColumnsContext {
  t: Translate
}

export interface AdditionRow extends PromptAddition {
  scopeText: string
  versionText: string
  byText: string
  whenText: string
}

export function scopeLabel(t: Translate, scope: string): string {
  if (scope === 'All') return t('promptAdditions.scopeAll')

  if (scope === 'Narrative') return t('promptAdditions.scopeNarrative')

  if (scope === 'Triage') return t('promptAdditions.scopeTriage')

  return scope
}

export function actionLabel(t: Translate, actionId: number): string {
  if (actionId === promptAdditionAction.delete) return t('promptAdditions.actionDelete')

  if (actionId === promptAdditionAction.revert) return t('promptAdditions.actionRevert')

  return t('promptAdditions.actionSet')
}

export function additionRow(
  t: Translate,
  when: (value: string | null) => string,
  addition: PromptAddition,
): AdditionRow {
  return {
    ...addition,
    scopeText: scopeLabel(t, addition.scope),
    versionText: `v${addition.version}`,
    byText: addition.updatedUser ?? addition.createdUser ?? '',
    whenText: when(addition.updatedDate ?? addition.createdDate),
  }
}

export function additionColumns(context: AdditionColumnsContext): GridColumn[] {
  const { t, canWrite } = context

  return [
    { field: 'scopeText', title: t('promptAdditions.scope'), width: 190 },
    { field: 'body', title: t('promptAdditions.body'), minWidth: 320 },
    {
      field: 'active',
      title: t('models.col.status'),
      width: 130,
      badge: (value) =>
        value
          ? { label: t('models.active'), tone: 'success' }
          : { label: t('models.inactive'), tone: 'neutral' },
    },
    { field: 'versionText', title: t('models.col.version'), width: 100, mono: true },
    { field: 'byText', title: t('models.col.by'), minWidth: 140 },
    { field: 'whenText', title: t('models.col.updated'), minWidth: 180 },
    {
      field: '',
      title: t('crud.actions'),
      hiddenTitle: t('crud.actions'),
      width: 110,
      pinned: true,
      actions: () => [
        { id: 'edit', label: canWrite ? t('environmentSettings.edit') : t('crud.open') },
      ],
    },
  ]
}

export function additionVersionColumns(context: AdditionVersionColumnsContext): GridColumn[] {
  const { t } = context

  return [
    { field: 'versionText', title: t('approval.col.version'), width: 100, mono: true },
    {
      field: 'actionText',
      title: t('caseDetail.checklist.history.columns.action'),
      minWidth: 160,
    },
    { field: 'scopeText', title: t('promptAdditions.scope'), width: 160 },
    { field: 'valueText', title: t('promptAdditions.body'), minWidth: 220 },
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
