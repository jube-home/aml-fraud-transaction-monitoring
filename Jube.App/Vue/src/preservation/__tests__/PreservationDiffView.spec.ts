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
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import type { RecordedGrid } from '../../test-support/recordingGrid'
import type { Diff } from '../types'
import PreservationDiffView from '../PreservationDiffView.vue'

const grids = vi.hoisted(() => [] as RecordedGrid[])

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/recordingGrid')).recordingGrid(grids),
}))

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  grids.length = 0
})

function diff(patch: Partial<Diff> = {}): Diff {
  return {
    id: 1,
    diffKindId: 2,
    left: { snapshotId: 1, label: 'Snapshot', createdDate: null },
    right: { snapshotId: null, label: 'Live', createdDate: null },
    identical: false,
    added: 3,
    removed: 1,
    changed: 2,
    unchanged: 1234,
    referencesIgnored: 0,
    truncated: false,
    sections: [{ name: 'EntityAnalysisModel', added: 3, removed: 1, changed: 2, unchanged: 40 }],
    entries: [
      {
        section: 'EntityAnalysisModel',
        path: ['Fraud', 'Rule'],
        kindId: 1,
        changes: [],
        nestedCount: 2,
      },
    ],
    ...patch,
  }
}

describe('PreservationDiffView', () => {
  it('shows the four counts with thousands separated', async () => {
    harness = await mountWith(PreservationDiffView, { diff: diff() })

    expect(harness.byTestId('preview-added')!.textContent!.trim()).toBe('3')
    expect(harness.byTestId('preview-removed')!.textContent!.trim()).toBe('1')
    expect(harness.byTestId('preview-changed')!.textContent!.trim()).toBe('2')
    expect(harness.byTestId('preview-unchanged')!.textContent!.trim()).toBe('1,234')
  })

  it('says nothing would change when the diff is identical, and otherwise says nothing of the kind', async () => {
    harness = await mountWith(PreservationDiffView, { diff: diff({ identical: true }) })

    expect(harness.byTestId('preview-identical')!.textContent).toContain('Nothing would change')

    harness.unmount()
    harness = await mountWith(PreservationDiffView, { diff: diff() })

    expect(harness.byTestId('preview-identical')).toBeNull()
  })

  it('lists the sections and the entries, each in its own grid, entries paged by 25', async () => {
    harness = await mountWith(PreservationDiffView, { diff: diff() })

    expect(grids.map((grid) => grid.label)).toEqual(['By section', 'Differences'])
    expect(grids[0]!.rows).toHaveLength(1)
    expect(grids[1]!.rows).toMatchObject([
      { section: 'EntityAnalysisModel', path: 'Fraud › Rule', detail: '+2' },
    ])
  })

  it('leaves out the section and entry grids when there are none', async () => {
    harness = await mountWith(PreservationDiffView, { diff: diff({ sections: [], entries: [] }) })

    expect(grids).toHaveLength(0)
  })

  it('warns when the listed differences are not all of them', async () => {
    harness = await mountWith(PreservationDiffView, { diff: diff({ truncated: true }) })

    expect(harness.byTestId('preview-truncated')!.textContent).toContain(
      'more differences than are listed',
    )
  })

  it('says how many references to other entities were left out', async () => {
    harness = await mountWith(PreservationDiffView, { diff: diff({ referencesIgnored: 4 }) })

    expect(harness.root.textContent).toContain(
      'References to other entities that differed and are not listed: 4.',
    )
  })
})
