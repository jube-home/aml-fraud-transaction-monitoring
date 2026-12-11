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

import { defineComponent, h, type Component } from 'vue'

interface StubAction {
  id: string
  label: string
  disabled?: boolean
}

interface StubColumn {
  field?: string
  draw?: (row: object) => Element
  actions?: (row: object) => StubAction[]
}

function flatten(rows: Record<string, unknown>[]): Record<string, unknown>[] {
  return rows.flatMap((row) => [
    row,
    ...flatten((row._children as Record<string, unknown>[] | undefined) ?? []),
  ])
}

export function gridStub(
  actionTestId: (actionId: string, row: Record<string, unknown>) => string,
): Component {
  return defineComponent({
    props: {
      columns: { type: Array, default: () => [] },
      rows: { type: Array, default: () => [] },
      rowKey: { type: String, default: 'id' },
      emptyText: { type: String, default: '' },
      rowTestId: { type: Function, default: undefined },
    },
    emits: ['action'],
    setup:
      (props, { emit, slots }) =>
      () =>
        h(
          'div',
          { 'data-testid': 'grid-stub' },
          (props.rows as Record<string, unknown>[]).length === 0
            ? props.emptyText
            : flatten(props.rows as Record<string, unknown>[]).map((row) =>
                h(
                  'div',
                  {
                    key: String(row[props.rowKey]),
                    'data-testid': props.rowTestId
                      ? (props.rowTestId as (row: object) => string)(row)
                      : `grid-row-${String(row[props.rowKey])}`,
                    onVnodeMounted: (node) => {
                      for (const column of props.columns as StubColumn[]) {
                        if (column.draw) (node.el as HTMLElement).append(column.draw(row))
                        else if (column.field && !column.actions) {
                          const cell = document.createElement('span')

                          cell.dataset.field = column.field
                          cell.textContent = `${String(row[column.field] ?? '')} `
                          ;(node.el as HTMLElement).append(cell)
                        }
                      }
                    },
                  },
                  (props.columns as StubColumn[])
                    .flatMap((column) => column.actions?.(row) ?? [])
                    .map((action) =>
                      h(
                        'button',
                        {
                          type: 'button',
                          disabled: action.disabled === true,
                          'data-testid': actionTestId(action.id, row),
                          onClick: () => emit('action', { id: action.id, row }),
                        },
                        action.label,
                      ),
                    )
                    .concat(slots.summary ? (slots.summary({ row }) as never) : []),
                ),
              ),
        ),
  })
}
