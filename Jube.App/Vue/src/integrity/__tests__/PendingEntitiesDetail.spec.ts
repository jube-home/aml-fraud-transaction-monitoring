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

import { afterEach, describe, expect, it, vi } from 'vitest'
import { defineComponent } from 'vue'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import type { GridColumn } from '../../components/dataGridTypes'
import PendingEntitiesDetail from '../PendingEntitiesDetail.vue'

const seen: { columns: GridColumn[]; rows: Record<string, unknown>[] } = { columns: [], rows: [] }

vi.mock('../../components/DataGrid.vue', () => ({
  default: defineComponent({
    props: ['columns', 'rows'],
    setup(props: { columns: GridColumn[]; rows: Record<string, unknown>[] }) {
      seen.columns = props.columns
      seen.rows = props.rows

      return () => null
    },
  }),
}))

const entity = (entityId: number) => ({
  kind: 1,
  entityId,
  name: `Rule ${entityId}`,
  version: 2,
  deleted: false,
  makerUser: 'maker',
  parentId: null,
  values: [],
  valueCount: 0,
  change: 'edit' as const,
})

const actionsOf = (row: Record<string, unknown>) =>
  seen.columns.find((column) => column.actions)!.actions!(row as never)

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

describe('PendingEntitiesDetail', () => {
  it('disables the buttons of the entity being decided and leaves the others usable', async () => {
    harness = await mountWith(PendingEntitiesDetail, {
      entities: [entity(1), entity(2)],
      busyId: '1|1',
    })

    expect(actionsOf(seen.rows[0]!).every((action) => action.disabled)).toBe(true)
    expect(actionsOf(seen.rows[1]!).some((action) => action.disabled)).toBe(false)
  })

  it('carries the approval step an entity is waiting on into its row', async () => {
    harness = await mountWith(PendingEntitiesDetail, {
      entities: [entity(1), entity(2)],
      stepNames: { '1|1|2': 'Review the change' },
    })

    expect(seen.rows[0]!.step).toBe('Review the change')
    expect(seen.rows[1]!.step).toBe('')
  })
})
