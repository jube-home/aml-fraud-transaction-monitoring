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
import { fieldColumns, storageColumns } from '../archiveKeysGrid'

const context = {
  t: (key: string) => key,
  dateTime: (value: string) => `at ${value}`,
  number: (value: number) => `#${value}`,
  percent: (value: number) => `${Math.round(value * 100)}%`,
  bytes: (value: number) => `${value}B`,
}

describe('the Archive Key field columns', () => {
  const columns = fieldColumns(context)

  it('offers the tenant, model, key, kind, status, progress and counters, ending in the actions', () => {
    expect(columns.map((column) => column.field)).toEqual([
      'tenantName',
      'entityAnalysisModelName',
      'key',
      'sourceKindId',
      'statusId',
      'percent',
      'scanned',
      'withValue',
      'inserted',
      'updated',
      'castFailed',
      'requestedUser',
      'requestedDate',
      'completedDate',
      '',
    ])
  })

  it('names the kind and draws the status as a badge with its tone', () => {
    const kind = columns.find((column) => column.field === 'sourceKindId')!
    const status = columns.find((column) => column.field === 'statusId')!

    expect(kind.format?.(13)).toBe('archiveKeys.kinds.13')
    expect(status.badge?.(4)).toEqual({ label: 'archiveKeys.states.4', tone: 'success' })
    expect(status.badge?.(5)).toEqual({ label: 'archiveKeys.states.5', tone: 'error' })
  })

  it('reads the progress as a percentage of one hundred and shows a dash for a missing date', () => {
    expect(columns.find((column) => column.field === 'percent')!.format?.(43)).toBe('43%')
    expect(columns.find((column) => column.field === 'completedDate')!.format?.(null)).toBe('–')
    expect(columns.find((column) => column.field === 'scanned')!.format?.(12)).toBe('#12')
  })

  it('opens a field from the pinned actions column', () => {
    const actions = columns.at(-1)!

    expect(actions.pinned).toBe(true)
    expect(actions.actions?.({})).toEqual([{ id: 'open', label: 'crud.open' }])
  })
})

describe('the storage columns', () => {
  it('names each structure and says plainly whether it is unique, valid and filtered', () => {
    const columns = storageColumns(context)

    expect(columns.map((column) => column.field)).toEqual([
      'indexName',
      'indexSizeBytes',
      'indexScans',
      'isUnique',
      'isValid',
      'predicate',
    ])
    expect(columns[1]!.format?.(2048)).toBe('2048B')
    expect(columns[3]!.format?.(true)).toBe('crud.yes')
    expect(columns[4]!.badge?.(false)).toEqual({
      label: 'archiveKeys.storage.validNo',
      tone: 'error',
    })
    expect(columns[5]!.format?.(null)).toBe('archiveKeys.storage.unfiltered')
    expect(columns[5]!.format?.('("Key" IS NOT NULL)')).toBe('("Key" IS NOT NULL)')
  })
})
