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
import { mountWith, settle, type Harness } from '../../cases/checklist/__tests__/support'

vi.mock('../caseSqlApi', () => ({
  caseSqlApi: { test: vi.fn<(sql: string, caseId: number) => Promise<unknown>>() },
}))

import { caseSqlApi } from '../caseSqlApi'
import CaseSqlEditor from '../CaseSqlEditor.vue'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  vi.mocked(caseSqlApi.test).mockReset()
})

function run(): HTMLButtonElement {
  return harness!.byTestId('case-sql-run') as HTMLButtonElement
}

async function enter(caseId: string): Promise<void> {
  const input = harness!.byTestId('case-sql-case-id') as HTMLInputElement

  input.value = caseId
  input.dispatchEvent(new Event('input'))
  await settle()
}

describe('CaseSqlEditor', () => {
  it('shows the author access note and the bound parameters', async () => {
    harness = await mountWith(CaseSqlEditor, { modelValue: '' })

    expect(harness.byTestId('case-sql-author-access')?.getAttribute('role')).toBe('note')
    expect(
      [...harness.byTestId('sql-parameters')!.querySelectorAll('kbd')].map(
        (key) => key.textContent,
      ),
    ).toEqual(['@Id', '@CaseKeyValue'])
  })

  it('keeps run disabled until there is SQL and a positive case id', async () => {
    harness = await mountWith(CaseSqlEditor, { modelValue: 'select 1' })

    expect(run().disabled).toBe(true)
    expect(harness.byTestId('case-sql-nocase')?.getAttribute('data-tip')).toBeTruthy()

    await enter('0')
    expect(run().disabled).toBe(true)

    await enter('9')
    expect(run().disabled).toBe(false)
    expect(harness.byTestId('case-sql-nocase')?.getAttribute('data-tip')).toBeFalsy()
  })

  it('keeps run disabled while the SQL is empty', async () => {
    harness = await mountWith(CaseSqlEditor, { modelValue: '  ' })

    await enter('9')

    expect(run().disabled).toBe(true)
  })

  it('draws the error the run reports', async () => {
    vi.mocked(caseSqlApi.test).mockResolvedValue({
      ok: false,
      error: 'refused',
      columns: [],
      rows: [],
      rowCount: 0,
      truncated: false,
      milliseconds: 1,
    })
    harness = await mountWith(CaseSqlEditor, { modelValue: 'select 1' })

    await enter('9')
    run().click()
    await settle()

    expect(harness.byTestId('case-sql-error')?.textContent).toContain('refused')
    expect(harness.byTestId('case-sql-summary')).toBeNull()
  })

  it('draws the rows a run returns', async () => {
    vi.mocked(caseSqlApi.test).mockResolvedValue({
      ok: true,
      error: null,
      columns: [{ name: 'Name' }],
      rows: [{ Name: 'Ada' }],
      rowCount: 1,
      truncated: false,
      milliseconds: 4,
    } as never)
    harness = await mountWith(CaseSqlEditor, { modelValue: 'select 1' })

    await enter('7')
    run().click()
    await settle()

    expect(harness.byTestId('case-sql-summary')?.textContent).toContain('4 ms')
    expect(harness.byTestId('case-sql-error')).toBeNull()
  })
})
