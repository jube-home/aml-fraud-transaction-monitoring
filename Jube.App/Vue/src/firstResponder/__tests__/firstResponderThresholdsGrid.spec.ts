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

import { describe, expect, it } from 'vitest'
import { thresholdColumns, thresholdVersionColumns } from '../firstResponderThresholdsGrid'

const t = (key: string) => key

describe('the first responder threshold columns', () => {
  const columns = thresholdColumns({ t })

  it('offers the columns of a check in order, ending in the actions', () => {
    expect(columns.map((column) => column.field)).toEqual([
      'title',
      'key',
      'comparisonId',
      'defaultText',
      'effectiveText',
      'sourceId',
      'active',
      '',
    ])
    expect(columns.at(-1)?.pinned).toBe(true)
  })

  it('names the comparison and badges the source and whether the check is evaluated', () => {
    const column = (field: string) => columns.find((candidate) => candidate.field === field)!

    expect(column('comparisonId').format?.(3)).toBe('firstResponder.comparisons.3')
    expect(column('sourceId').badge?.(2)).toEqual({
      label: 'firstResponder.sources.2',
      tone: 'warning',
    })
    expect(column('active').badge?.(false)).toEqual({
      label: 'firstResponder.thresholds.off',
      tone: 'warning',
    })
    expect(column('active').badge?.(true)).toEqual({
      label: 'firstResponder.thresholds.on',
      tone: 'success',
    })
  })

  it('opens an orphaned override and edits every other check', () => {
    const actions = columns.at(-1)!.actions!

    expect(actions({ orphaned: false })).toEqual([
      { id: 'edit', label: 'environmentSettings.edit' },
    ])
    expect(actions({ orphaned: true })).toEqual([{ id: 'edit', label: 'crud.open' }])
  })
})

describe('the first responder threshold version columns', () => {
  const columns = thresholdVersionColumns({ t })

  it('offers revert only on a revertable version', () => {
    const actions = columns.at(-1)!.actions!

    expect(actions({ revertable: true })).toEqual([
      { id: 'revert', label: 'firstResponder.thresholds.revert' },
    ])
    expect(actions({ revertable: false })).toEqual([])
  })
})
