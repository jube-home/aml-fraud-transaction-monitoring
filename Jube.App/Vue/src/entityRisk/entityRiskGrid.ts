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

import type { GridBadge, GridColumn, GridTone } from '../components/dataGridTypes'
import { actionButtonClass } from '../components/gridActionTones'

export interface EntityRiskGridContext {
  t: (key: string) => string
}

export function tierTone(id: number): GridTone {
  return id === 3 ? 'error' : id === 2 ? 'warning' : 'success'
}

export function tierBadge(value: unknown, context: EntityRiskGridContext): GridBadge {
  return { label: context.t(`entityRisk.tiers.${Number(value)}`), tone: tierTone(Number(value)) }
}

export interface DueGridContext extends EntityRiskGridContext {
  openCase?: (caseId: number) => void
}

function openCaseCell(caseId: number | null | undefined, context: DueGridContext): Element {
  const holder = document.createElement('div')

  if (!caseId || !context.openCase) return holder

  const button = document.createElement('button')

  button.type = 'button'
  button.className = actionButtonClass('edit')
  button.textContent = context.t('entityRisk.openCase')
  button.dataset.testid = `entity-risk-open-case-${caseId}`
  button.addEventListener('click', () => context.openCase?.(caseId))
  holder.append(button)

  return holder
}

export function dueColumns(context: DueGridContext): GridColumn[] {
  const { t } = context
  const columns: GridColumn[] = [
    { field: 'keyName', title: t('entityRisk.keyName'), mono: true, minWidth: 160 },
    { field: 'keyValue', title: t('entityRisk.keyValue'), mono: true, minWidth: 200 },
    {
      field: 'tierId',
      title: t('entityRisk.tier'),
      width: 140,
      badge: (value) => tierBadge(value, context),
    },
    {
      field: 'reviewByDate',
      title: t('entityRisk.review'),
      mono: true,
      align: 'end',
      width: 150,
      format: (value) => (value ? String(value).slice(0, 10) : ''),
    },
  ]

  if (context.openCase)
    columns.push({
      field: 'openCaseId',
      title: '',
      hiddenTitle: t('entityRisk.openCase'),
      width: 140,
      buttons: true,
      draw: (row) => openCaseCell((row as { openCaseId?: number | null }).openCaseId, context),
    })

  return columns
}
