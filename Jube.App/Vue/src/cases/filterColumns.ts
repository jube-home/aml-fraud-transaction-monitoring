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
import { caseSelectLabel } from '../filterBuilder/filters'
import { closedStatusKeys, diaryTypeKeys, statusPriorityKeys } from './labels'
import type { CaseColumn, CaseRow } from './types'

export const columnKind = {
  text: 1,
  number: 2,
  date: 3,
  yesNo: 4,
  closedStatus: 5,
  priority: 6,
  diaryType: 7,
} as const

export interface FilterColumnContext {
  t: (key: string) => string
  number: (value: number) => string
  dateTime: (value: string) => string
}

const wordKeys: Record<number, Record<number, string>> = {
  [columnKind.closedStatus]: closedStatusKeys,
  [columnKind.priority]: statusPriorityKeys,
  [columnKind.diaryType]: diaryTypeKeys,
}

export function columnTitle(column: CaseColumn): string {
  return caseSelectLabel(column.field) ?? column.label
}

export function columnText(
  column: CaseColumn,
  value: string | number | null | undefined,
  context: FilterColumnContext,
): string {
  if (value === null || value === undefined) return ''

  if (column.kindId === columnKind.yesNo)
    return context.t(Number(value) === 1 ? 'filterBuilder.yes' : 'filterBuilder.no')

  const key = wordKeys[column.kindId]?.[Number(value)]

  if (key) return context.t(key)

  if (column.kindId === columnKind.number && typeof value === 'number') return context.number(value)

  if (column.kindId === columnKind.date) return context.dateTime(String(value))

  return String(value)
}

function cell(
  column: CaseColumn,
  index: number,
  row: object,
  context: FilterColumnContext,
): HTMLElement {
  const holder = document.createElement('span')

  holder.textContent = columnText(column, (row as CaseRow).columnValues?.[index], context)

  if (column.kindId === columnKind.text) holder.dir = 'auto'

  if (column.kindId === columnKind.number || column.kindId === columnKind.date)
    holder.className = 'text-sm tabular-nums'

  return holder
}

export function buildFilterColumns(
  columns: readonly CaseColumn[],
  context: FilterColumnContext,
): GridColumn[] {
  return columns.map((column, index) => ({
    field: `filterColumn${index}`,
    title: columnTitle(column),
    minWidth: 120,
    ...(column.kindId === columnKind.number ? { align: 'end' as const } : {}),
    mono: column.kindId === columnKind.number || column.kindId === columnKind.date,
    type:
      column.kindId === columnKind.number
        ? ('number' as const)
        : column.kindId === columnKind.date
          ? ('date' as const)
          : ('text' as const),
    draw: (row) => cell(column, index, row, context),
  }))
}
