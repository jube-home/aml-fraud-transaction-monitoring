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

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import type { GridModelFilter } from '../../gridModel/types'

const useApi = vi.hoisted(() => vi.fn())

vi.mock('../../api/useApi', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../../api/useApi')>()),
  useApi,
}))

import PayloadFilterSelect from '../PayloadFilterSelect.vue'

let harness: Harness | undefined

const optionsFilter: GridModelFilter = {
  param: 'status',
  label: 'Status',
  kind: 'select',
  options: [
    { value: 1, label: 'Open' },
    { value: 2, label: 'Closed' },
  ],
  lookup: null,
}

const lookupFilter: GridModelFilter = {
  param: 'model',
  label: 'Model',
  kind: 'lookup',
  options: [],
  lookup: 'EntityAnalysisModel',
}

beforeEach(() => {
  useApi.mockReset()
})

afterEach(() => harness?.unmount())

const select = (param: string) => harness!.byTestId(`payload-filter-${param}`) as HTMLSelectElement
const texts = (element: HTMLSelectElement) =>
  [...element.options].map((option) => option.textContent?.trim())

describe('PayloadFilterSelect', () => {
  it('shows the label and an all option followed by the static options', async () => {
    harness = await mountWith(PayloadFilterSelect, { filter: optionsFilter, modelValue: '' })

    expect(harness.root.textContent).toContain('Status')
    expect(texts(select('status'))).toEqual(['All', 'Open', 'Closed'])
    expect([...select('status').options].map((option) => option.value)).toEqual(['', '1', '2'])
    expect(useApi).not.toHaveBeenCalled()
  })

  it('shows the current value', async () => {
    harness = await mountWith(PayloadFilterSelect, { filter: optionsFilter, modelValue: '2' })

    expect(select('status').value).toBe('2')
  })

  it('emits the selected value as text', async () => {
    harness = await mountWith(PayloadFilterSelect, { filter: optionsFilter, modelValue: '' }, [
      'update:modelValue',
    ])

    select('status').value = '1'
    select('status').dispatchEvent(new Event('change', { bubbles: true }))

    expect(harness.mounted.emitted['update:modelValue']).toEqual([['1']])
  })

  it('loads the options of a lookup filter from its api and uses guid and name', async () => {
    useApi.mockResolvedValue([
      { id: 1, guid: 'aaa', name: 'Fraud' },
      { id: 2, name: 'AML' },
      { id: 3 },
    ])

    harness = await mountWith(PayloadFilterSelect, { filter: lookupFilter, modelValue: '' })

    expect(useApi).toHaveBeenCalledWith('/api/EntityAnalysisModel')
    expect([...select('model').options].map((option) => option.value)).toEqual([
      '',
      'aaa',
      '2',
      '3',
    ])
    expect(texts(select('model'))).toEqual(['All', 'Fraud', 'AML', '3'])
  })

  it('offers only the all option while a lookup is still loading or fails', async () => {
    useApi.mockRejectedValue(new Error('refused'))

    harness = await mountWith(PayloadFilterSelect, { filter: lookupFilter, modelValue: '' })

    expect(texts(select('model'))).toEqual(['All'])
  })
})
