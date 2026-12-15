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
import { beforeEach, describe, expect, it, vi } from 'vitest'

const useApi = vi.hoisted(() => vi.fn())

vi.mock('../../api/useApi', () => ({ useApi }))

import {
  anyImportActive,
  importCounts,
  importRefetchInterval,
  importsRefetchInterval,
  importStatusLabelKey,
  importStatusTone,
  isImportActive,
  sanctionsApi,
  type SanctionImport,
} from '../../sanctions/api'
import { sanctionApi } from '../api'
import { sanctionDefaults } from '../types'

const params = { multiPartString: '  Robert Mugabe ', ...sanctionDefaults }

const queued: SanctionImport = {
  guid: '0f8fad5b-d9cb-469f-a165-70867728950e',
  sanctionEntrySourceId: 7,
  statusId: 1,
  fileName: 'sdn.csv',
  startDate: null,
  endDate: null,
  totalRows: null,
  insertedCount: null,
  revivedCount: null,
  unchangedCount: null,
  removedCount: null,
  rejectedCount: null,
  error: null,
  createdUser: 'Administrator',
  createdDate: '2026-11-26T10:00:00Z',
}

beforeEach(() => {
  useApi.mockReset()
})

describe('sanctionApi.search', () => {
  it('sends the trimmed text and the three limits as the query of the invoke endpoint', async () => {
    useApi.mockResolvedValue({})

    await sanctionApi.search(params)

    expect(useApi).toHaveBeenCalledWith('/api/Invoke/Sanction', {
      query: {
        multiPartString: 'Robert Mugabe',
        distance: 2,
        maxDistanceRatio: 0.3,
        maxCoverageRatio: 2,
      },
    })
  })

  it('turns a missing aggregation block into empty results rather than undefined', async () => {
    useApi.mockResolvedValue({ entries: null, aggregations: null })

    await expect(sanctionApi.search(params)).resolves.toEqual({
      entries: [],
      total: null,
      bySource: [],
    })
  })

  it('passes entries, the total and the per-source breakdown through', async () => {
    const total = { sum: 0, count: 1, confidence: 1 }
    const bySource = [{ sourceId: 1, sourceName: 'SDN' }]
    const entries = [{ id: 1, value: 'robert mugabe', distance: 0 }]
    useApi.mockResolvedValue({ entries, aggregations: { total, bySource } })

    await expect(sanctionApi.search(params)).resolves.toEqual({ entries, total, bySource })
  })
})

describe('sanctionsApi.importFile', () => {
  it('posts the file alone as multipart form data to a route that names the source', async () => {
    useApi.mockResolvedValue({})
    const file = new File(['1,A,B'], 'sdn.csv', { type: 'text/csv' })

    await sanctionsApi.importFile(7, file)

    const [url, options] = useApi.mock.calls[0]!
    const form = options.formData as FormData

    expect(url).toBe('/api/SanctionEntrySource/7/Import')
    expect(options.method).toBe('POST')
    expect([...form.keys()]).toEqual(['files'])
    expect((form.get('files') as File).name).toBe('sdn.csv')
  })

  it('returns the queued import the server answers 202 with', async () => {
    useApi.mockResolvedValue(queued)

    await expect(
      sanctionsApi.importFile(7, new File(['1,A,B'], 'sdn.csv', { type: 'text/csv' })),
    ).resolves.toEqual(queued)
  })

  it('returns nothing when the server answers 200 with an empty body', async () => {
    useApi.mockResolvedValue(undefined)

    await expect(
      sanctionsApi.importFile(7, new File(['1,A,B'], 'sdn.csv', { type: 'text/csv' })),
    ).resolves.toBeUndefined()
  })
})

describe('sanctionsApi.importByGuid', () => {
  it('reads one import by its guid', async () => {
    useApi.mockResolvedValue(queued)

    await expect(sanctionsApi.importByGuid(queued.guid)).resolves.toEqual(queued)

    expect(useApi).toHaveBeenCalledWith(`/api/SanctionEntryImport/ByGuid/${queued.guid}`)
  })
})

describe('sanctionsApi.imports', () => {
  it('asks for the imports of one source', async () => {
    useApi.mockResolvedValue([queued])

    await expect(sanctionsApi.imports(7)).resolves.toEqual([queued])

    expect(useApi).toHaveBeenCalledWith('/api/SanctionEntryImport', {
      query: { sanctionEntrySourceId: 7 },
    })
  })
})

describe('following a sanctions import', () => {
  it('counts pending and running as active and the two ends as not', () => {
    expect([1, 2, 3, 4, undefined].map(isImportActive)).toEqual([true, true, false, false, false])
  })

  it('reads again every two seconds while active and stops at the end', () => {
    expect(importRefetchInterval(1)).toBe(2000)
    expect(importRefetchInterval(2)).toBe(2000)
    expect(importRefetchInterval(3)).toBe(false)
    expect(importRefetchInterval(4)).toBe(false)
    expect(importRefetchInterval(undefined)).toBe(false)
  })

  it('reads the list again only while one of its imports is active', () => {
    const ended = { ...queued, statusId: 3 }

    expect(anyImportActive([ended, queued])).toBe(true)
    expect(importsRefetchInterval([ended, queued])).toBe(2000)
    expect(importsRefetchInterval([ended])).toBe(false)
    expect(importsRefetchInterval(undefined)).toBe(false)
  })

  it('names each status and gives it the tone of its badge', () => {
    expect([1, 2, 3, 4].map(importStatusLabelKey)).toEqual([
      'sanctionsLoader.states.pending',
      'sanctionsLoader.states.running',
      'sanctionsLoader.states.succeeded',
      'sanctionsLoader.states.failed',
    ])
    expect([1, 2, 3, 4].map(importStatusTone)).toEqual(['neutral', 'info', 'success', 'error'])
  })

  it('lists the six counts in order and reads a missing one as zero', () => {
    const counts = importCounts({
      ...queued,
      statusId: 3,
      totalRows: 12,
      insertedCount: 5,
      revivedCount: 1,
      unchangedCount: 4,
      removedCount: 2,
      rejectedCount: null,
    })

    expect(counts.map((count) => count.field)).toEqual([
      'totalRows',
      'insertedCount',
      'revivedCount',
      'unchangedCount',
      'removedCount',
      'rejectedCount',
    ])
    expect(counts.map((count) => count.labelKey)).toEqual([
      'sanctionsLoader.counts.rows',
      'sanctionsLoader.counts.inserted',
      'sanctionsLoader.counts.revived',
      'sanctionsLoader.counts.unchanged',
      'sanctionsLoader.counts.removed',
      'sanctionsLoader.counts.rejected',
    ])
    expect(counts.map((count) => count.value)).toEqual([12, 5, 1, 4, 2, 0])
  })
})
