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

export interface EntityRiskGridContext {
  t: (key: string) => string
}

export function tierTone(id: number): GridTone {
  return id === 3 ? 'error' : id === 2 ? 'warning' : 'success'
}

export function tierBadge(value: unknown, context: EntityRiskGridContext): GridBadge {
  return { label: context.t(`entityRisk.tiers.${Number(value)}`), tone: tierTone(Number(value)) }
}

export function dueColumns(context: EntityRiskGridContext): GridColumn[] {
  const { t } = context

  return [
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
}
