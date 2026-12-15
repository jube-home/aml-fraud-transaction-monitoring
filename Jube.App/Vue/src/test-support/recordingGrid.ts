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
import type { GridColumn } from '../components/dataGridTypes'

export interface RecordedGrid {
  label: string
  emptyText: string
  columns: GridColumn[]
  rows: Record<string, unknown>[]
  rowKey: string
}

export function recordingGrid(grids: RecordedGrid[]): Component {
  return defineComponent({
    props: {
      columns: { type: Array, default: () => [] },
      rows: { type: Array, default: () => [] },
      rowKey: { type: String, default: 'id' },
      emptyText: { type: String, default: '' },
      label: { type: String, default: '' },
    },
    setup(props, { slots }) {
      const recorded = {} as RecordedGrid

      Object.defineProperties(recorded, {
        label: { get: () => props.label, enumerable: true },
        emptyText: { get: () => props.emptyText, enumerable: true },
        columns: { get: () => props.columns as GridColumn[], enumerable: true },
        rows: { get: () => props.rows as Record<string, unknown>[], enumerable: true },
        rowKey: { get: () => props.rowKey, enumerable: true },
      })
      grids.push(recorded)

      return () =>
        h(
          'div',
          { 'data-testid': `grid-${props.label}` },
          (props.rows as Record<string, unknown>[]).length === 0
            ? props.emptyText
            : (props.rows as Record<string, unknown>[]).map((row) =>
                h(
                  'div',
                  {
                    key: String(row[props.rowKey]),
                    'data-testid': `grid-row-${String(row[props.rowKey])}`,
                  },
                  slots.summary?.({ id: row[props.rowKey], row }),
                ),
              ),
        )
    },
  })
}
