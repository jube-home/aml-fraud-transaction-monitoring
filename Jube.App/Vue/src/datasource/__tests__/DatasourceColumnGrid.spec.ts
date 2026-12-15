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

import { defineComponent, h } from 'vue'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import type { GridColumn } from '../../components/dataGridTypes'
import type { ColumnRole } from '../state'
import type { IntrospectionColumn } from '../types'
import DatasourceColumnGrid from '../DatasourceColumnGrid.vue'

const captured = vi.hoisted(() => ({ props: undefined as Record<string, unknown> | undefined }))

vi.mock('../../components/DataGrid.vue', async () => {
  const Stub = (await import('../../test-support/gridStub')).gridStub(
    (action, row) => `${action}-${String(row.ordinal)}`,
  )

  return {
    default: defineComponent({
      inheritAttrs: false,
      setup(_, { attrs }) {
        return () => {
          captured.props = attrs

          return h(Stub, attrs)
        }
      },
    }),
  }
})

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  captured.props = undefined
})

const columns: IntrospectionColumn[] = [
  { name: 'total', ordinal: 2, dataTypeName: 'numeric', dataTypeId: 3 },
  { name: 'region', ordinal: 1, dataTypeName: 'text', dataTypeId: 1 },
  { name: 'note', ordinal: 3, dataTypeName: 'text', dataTypeId: 1 },
]

const roles = new Map<string, ColumnRole>([
  ['region', { name: 'Category', explicit: false }],
  ['total', { name: 'Values', explicit: true }],
])

function prop(name: string): unknown {
  const kebab = name.replace(/[A-Z]/g, (letter) => `-${letter.toLowerCase()}`)

  return captured.props![name] ?? captured.props![kebab]
}

function gridColumns(): GridColumn[] {
  return prop('columns') as GridColumn[]
}

function badgeOf(text: string) {
  return gridColumns().find((column) => column.field === 'role')!.badge!(text)
}

describe('DatasourceColumnGrid', () => {
  it('lists the result columns on the grid in the order of the SQL', async () => {
    harness = await mountWith(DatasourceColumnGrid, { columns, roles })

    const rows = [...harness.root.querySelectorAll('[data-testid^="datasource-column-"]')]

    expect(rows.map((row) => row.getAttribute('data-testid'))).toEqual([
      'datasource-column-1',
      'datasource-column-2',
      'datasource-column-3',
    ])
    expect(harness.byTestId('datasource-column-1')!.textContent).toContain('region')
    expect(harness.byTestId('datasource-column-2')!.textContent).toContain('numeric')
    expect(prop('rowKey')).toBe('ordinal')
    expect(prop('pageSize')).toBe(25)
    expect(prop('label')).toBe('Result columns')
  })

  it('names the role a column draws and how it was given', async () => {
    harness = await mountWith(DatasourceColumnGrid, { columns, roles })

    expect(harness.byTestId('datasource-column-1')!.textContent).toContain('Category, by position')
    expect(harness.byTestId('datasource-column-2')!.textContent).toContain('Values, chosen')
    expect(harness.byTestId('datasource-column-3')!.textContent).toContain('Not drawn')
    expect(badgeOf('Values, chosen')).toEqual({ label: 'Values, chosen', tone: 'info' })
    expect(badgeOf('Category, by position')).toEqual({
      label: 'Category, by position',
      tone: 'neutral',
    })
    expect(badgeOf('Not drawn')).toEqual({ label: 'Not drawn', tone: 'neutral' })
  })

  it('shows the four columns with the ordinal narrow and the names in mono', async () => {
    harness = await mountWith(DatasourceColumnGrid, { columns, roles })

    const shown = gridColumns()

    expect(shown.map((column) => column.field)).toEqual(['ordinal', 'name', 'dataTypeName', 'role'])
    expect(shown.map((column) => column.title)).toEqual(['#', 'Name', 'Type', 'Role'])
    expect(shown[0]).toMatchObject({ type: 'number', mono: true, width: 64 })
    expect(shown[1]!.mono).toBe(true)
    expect(shown[2]!.mono).toBe(true)
    expect(prop('movable')).toBeUndefined()
    expect(prop('stateKey')).toBeUndefined()
  })

  it('leaves the In grid column out while the tile shows no grid', async () => {
    harness = await mountWith(DatasourceColumnGrid, {
      columns,
      roles,
      includeGrid: false,
      gridHidden: ['note'],
    })

    expect(gridColumns().map((column) => column.field)).not.toContain('hidden')
    expect(harness.byTestId('inGrid-3')).toBeNull()
  })

  it('reads Shown or Hidden on each column while the grid is on', async () => {
    harness = await mountWith(DatasourceColumnGrid, {
      columns,
      roles,
      includeGrid: true,
      gridHidden: ['note'],
    })

    const inGrid = gridColumns().find((column) => column.field === 'hidden')!

    expect(inGrid.title).toBe('In grid')
    expect(harness.byTestId('inGrid-1')!.textContent).toBe('Shown')
    expect(harness.byTestId('inGrid-2')!.textContent).toBe('Shown')
    expect(harness.byTestId('inGrid-3')!.textContent).toBe('Hidden')
  })

  it('asks to toggle the column whose button is pressed', async () => {
    harness = await mountWith(
      DatasourceColumnGrid,
      { columns, roles, includeGrid: true, gridHidden: [] },
      ['toggle'],
    )

    harness.byTestId('inGrid-2')!.click()

    expect(harness.mounted.emitted.toggle).toEqual([['total']])
  })

  it('disables the switch on a locked tile', async () => {
    harness = await mountWith(DatasourceColumnGrid, {
      columns,
      roles,
      includeGrid: true,
      gridHidden: [],
      locked: true,
    })

    expect((harness.byTestId('inGrid-1') as HTMLButtonElement).disabled).toBe(true)
  })
})
