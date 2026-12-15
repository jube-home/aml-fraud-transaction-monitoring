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

import { TabulatorFull } from 'tabulator-tables'
import type { WaitingItem } from '../waitingGrid'

export function gridTable(): TabulatorFull {
  return (TabulatorFull.findTable('.tabulator') as TabulatorFull[])[0]!
}

export async function gridReady(settle: () => Promise<void>): Promise<void> {
  for (let attempt = 0; attempt < 20; attempt++) {
    const found = TabulatorFull.findTable('.tabulator') as TabulatorFull[] | false

    if (found && found.length > 0 && found[0]!.getRows().length > 0) return

    await settle()
  }
}

export function gridItems(): WaitingItem[] {
  return gridTable().getData('active') as WaitingItem[]
}

export function gridOrder(): string[] {
  return gridItems().map((item) => item.rowId)
}

export function cellOf(rowId: string, field: string): HTMLElement {
  const row = gridTable()
    .getRows()
    .find((candidate) => (candidate.getData() as WaitingItem).rowId === rowId)!

  return row.getCell(field).getElement()
}

export function actionOf(rowId: string): HTMLButtonElement {
  return cellOf(rowId, 'actions').querySelector('button')!
}
