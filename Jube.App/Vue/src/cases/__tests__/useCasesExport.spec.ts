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
import { runInApp } from '../../test-support/runInApp'
import { row } from './fixtures'

const page = vi.hoisted(() => vi.fn())
const buildWorkbook = vi.hoisted(() => vi.fn())
const saveBuffer = vi.hoisted(() => vi.fn())
const saveText = vi.hoisted(() => vi.fn())

vi.mock('vue-i18n', () => ({ useI18n: () => ({ t: (key: string) => key }) }))
vi.mock('../api', () => ({ casesApi: { page } }))
vi.mock('../../export/xlsx', () => ({ buildWorkbook, saveBuffer }))
vi.mock('../exportRows', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../exportRows')>()),
  saveText,
}))

import { exportCap, exportPage } from '../exportRows'
import { defaultState } from '../pageState'
import { useCasesExport } from '../useCasesExport'

beforeEach(() => {
  page.mockReset()
  buildWorkbook.mockReset()
  saveBuffer.mockReset()
  saveText.mockReset()
  buildWorkbook.mockResolvedValue(new ArrayBuffer(8))
})

describe('useCasesExport', () => {
  it('fetches a page at a time until every row is read and saves one csv', async () => {
    page
      .mockResolvedValueOnce({ total: 3, rows: [row({ caseId: 1 }), row({ caseId: 2 })] })
      .mockResolvedValueOnce({ total: 3, rows: [row({ caseId: 3 })] })
    const { result } = runInApp(() => useCasesExport())

    await result.run('csv', defaultState)

    expect(page).toHaveBeenCalledTimes(2)
    expect(page.mock.calls[0]![0]).toMatchObject({ skip: 0, take: exportPage })
    expect(page.mock.calls[1]![0]).toMatchObject({ skip: 2, take: exportPage })
    expect(saveText).toHaveBeenCalledTimes(1)
    expect(saveText.mock.calls[0]![0].split('\r\n').length).toBe(5)
    expect(saveText.mock.calls[0]![1]).toMatch(/^cases-\d{4}-\d{2}-\d{2}\.csv$/)
    expect(result.capped.value).toBe(false)
    expect(result.failed.value).toBe(false)
    expect(result.busy.value).toBe(false)
  })

  it('exports the columns a filter shows after the list columns, in the same order', async () => {
    page.mockResolvedValue({
      total: 1,
      columns: [
        { field: 'CreatedDate', label: 'CreatedDate', kindId: 3 },
        { field: 'Locked', label: 'Locked', kindId: 4 },
      ],
      rows: [row({ columnValues: ['2026-10-20T09:30:00Z', 1] })],
    })
    const { result } = runInApp(() => useCasesExport())

    await result.run('csv', defaultState)

    const [header, line] = saveText.mock.calls[0]![0].split('\r\n')

    expect(header.endsWith(',CreatedDate,Locked')).toBe(true)
    expect(line.endsWith(',2026-10-20T09:30:00.000Z,filterBuilder.yes')).toBe(true)
  })

  it('carries the find text into every page request', async () => {
    page.mockResolvedValue({ total: 1, rows: [row()] })
    const { result } = runInApp(() => useCasesExport())

    await result.run('csv', defaultState, '  ACME  ')

    expect(page.mock.calls[0]![0]).toMatchObject({ caseKeyValue: 'ACME' })
  })

  it('builds a workbook for the excel kind and saves it with an xlsx name', async () => {
    page.mockResolvedValue({ total: 1, rows: [row()] })
    const { result } = runInApp(() => useCasesExport())

    await result.run('excel', defaultState)

    expect(buildWorkbook).toHaveBeenCalledTimes(1)
    expect(buildWorkbook.mock.calls[0]![2]).toBe('cases.export.sheet')
    expect(saveBuffer).toHaveBeenCalledTimes(1)
    expect(saveBuffer.mock.calls[0]![1]).toMatch(/\.xlsx$/)
    expect(saveText).not.toHaveBeenCalled()
  })

  it('stops when the server returns an empty page even if the total says more', async () => {
    page.mockResolvedValue({ total: 10, rows: [] })
    const { result } = runInApp(() => useCasesExport())

    await result.run('csv', defaultState)

    expect(page).toHaveBeenCalledTimes(1)
    expect(saveText).toHaveBeenCalledTimes(1)
  })

  it('flags the export as capped when there are more rows than the cap', async () => {
    page.mockImplementation(() =>
      Promise.resolve({
        total: exportCap + 100,
        rows: Array.from({ length: exportPage }, () => row()),
      }),
    )
    const { result } = runInApp(() => useCasesExport())

    await result.run('csv', defaultState)

    expect(result.capped.value).toBe(true)
    expect(page).toHaveBeenCalledTimes(exportCap / exportPage)
  })

  it('reports a failure, saves nothing and clears busy when a request fails', async () => {
    page.mockRejectedValue(new Error('refused'))
    const { result } = runInApp(() => useCasesExport())

    await result.run('csv', defaultState)

    expect(result.failed.value).toBe(true)
    expect(result.busy.value).toBe(false)
    expect(saveText).not.toHaveBeenCalled()
  })

  it('clears an earlier failure when it runs again', async () => {
    page.mockRejectedValueOnce(new Error('refused')).mockResolvedValue({ total: 1, rows: [row()] })
    const { result } = runInApp(() => useCasesExport())

    await result.run('csv', defaultState)
    await result.run('csv', defaultState)

    expect(result.failed.value).toBe(false)
    expect(saveText).toHaveBeenCalledTimes(1)
  })

  it('ignores a second run while one is in progress', async () => {
    let release!: (value: unknown) => void
    page.mockReturnValue(new Promise((resolve) => (release = resolve)))
    const { result } = runInApp(() => useCasesExport())

    const first = result.run('csv', defaultState)

    expect(result.busy.value).toBe(true)
    await result.run('csv', defaultState)
    expect(page).toHaveBeenCalledTimes(1)

    release({ total: 0, rows: [] })
    await first
  })
})
