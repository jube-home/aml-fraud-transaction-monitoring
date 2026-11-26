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
import { actionButtonClass } from '../components/gridActionTones'
import { governanceApi, type InventoryRow } from './governanceApi'

export interface GovernanceGridContext {
  t: (key: string) => string
  edit: (row: InventoryRow) => void
}

function element(tag: string, className: string, text?: string): HTMLElement {
  const created = document.createElement(tag)

  created.className = className
  if (text !== undefined) created.textContent = text

  return created
}

export function statusClass(id: number): string {
  return id === 4
    ? 'badge-error'
    : id === 3
      ? 'badge-warning'
      : id === 2
        ? 'badge-success'
        : 'badge-ghost'
}

export function statusCell(row: InventoryRow, context: GovernanceGridContext): HTMLElement {
  const badge = element(
    'span',
    `badge badge-sm ${statusClass(row.reviewStatusId)}`,
    context.t(`governance.statuses.${row.reviewStatusId}`),
  )

  badge.dataset.testid = `governance-status-${row.modelGuid}`

  return badge
}

export function actionsCell(row: InventoryRow, context: GovernanceGridContext): HTMLElement {
  const holder = element('div', 'flex gap-1 py-0.5')
  const edit = element('button', actionButtonClass('edit'), context.t('governance.edit'))
  const card = element(
    'a',
    actionButtonClass('card'),
    context.t('governance.card'),
  ) as HTMLAnchorElement

  edit.setAttribute('type', 'button')
  edit.dataset.testid = `governance-edit-${row.modelGuid}`
  edit.addEventListener('click', () => context.edit(row))

  card.href = governanceApi.cardUrl(row.kindId, row.modelGuid)
  card.download = ''
  card.dataset.testid = `governance-card-${row.modelGuid}`

  holder.append(edit, card)

  return holder
}

export function inventoryColumns(context: GovernanceGridContext): GridColumn[] {
  const { t } = context

  return [
    { field: 'name', title: t('governance.model'), minWidth: 200 },
    {
      field: 'kindId',
      title: t('governance.kind'),
      width: 160,
      format: (value) => t(`governance.kinds.${Number(value)}`),
    },
    { field: 'ownerUser', title: t('governance.owner'), minWidth: 140 },
    {
      field: 'riskTierId',
      title: t('governance.tier'),
      width: 130,
      format: (value) => (value ? t(`governance.tiers.${Number(value)}`) : ''),
    },
    {
      field: 'nextReviewDate',
      title: t('governance.nextReview'),
      mono: true,
      width: 140,
      format: (value) => (value ? String(value).slice(0, 10) : ''),
    },
    {
      field: 'reviewStatusId',
      title: t('governance.status'),
      width: 150,
      draw: (row) => statusCell(row as InventoryRow, context),
    },
    {
      field: '',
      title: '',
      hiddenTitle: t('governance.edit'),
      width: 190,
      buttons: true,
      draw: (row) => actionsCell(row as InventoryRow, context),
    },
  ]
}
