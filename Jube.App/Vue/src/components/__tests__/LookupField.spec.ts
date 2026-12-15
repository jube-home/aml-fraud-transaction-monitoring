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
import type { FormLookup } from '../../formModel/types'

const useApi = vi.hoisted(() => vi.fn())

vi.mock('../../api/useApi', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../../api/useApi')>()),
  useApi,
}))

import LookupField from '../LookupField.vue'

let harness: Harness | undefined

const lookup: FormLookup = {
  source: '/api/Currency',
  textField: 'name',
  valueField: 'id',
  parentField: null,
  allowEmpty: true,
}

const base = { id: 'currency', lookup, modelValue: null, label: 'Currency' }

const rows = [
  { id: 1, name: 'Pound' },
  { id: 2, name: 'Euro' },
]

beforeEach(() => {
  useApi.mockReset()
  useApi.mockResolvedValue(rows)
})

afterEach(() => harness?.unmount())

const select = () => harness!.byTestId('field-currency') as HTMLSelectElement

describe('LookupField', () => {
  it('loads the choices from the lookup source and lists them after a prompt', async () => {
    harness = await mountWith(LookupField, base)

    expect(useApi).toHaveBeenCalledWith('/api/Currency')
    expect([...select().options].map((option) => option.textContent?.trim())).toEqual([
      'Choose',
      'Pound',
      'Euro',
    ])
  })

  it('is labelled for assistive technology and shows the current value', async () => {
    harness = await mountWith(LookupField, { ...base, modelValue: 2 })

    expect(select().getAttribute('aria-label')).toBe('Currency')
    expect(select().value).toBe('2')
  })

  it('emits the chosen value with its original type', async () => {
    harness = await mountWith(LookupField, base, ['update:modelValue'])

    select().value = '2'
    select().dispatchEvent(new Event('change', { bubbles: true }))

    expect(harness.mounted.emitted['update:modelValue']).toEqual([[2]])
  })

  it('emits null when the prompt is chosen again', async () => {
    harness = await mountWith(LookupField, { ...base, modelValue: 1 }, ['update:modelValue'])

    select().value = ''
    select().dispatchEvent(new Event('change', { bubbles: true }))

    expect(harness.mounted.emitted['update:modelValue']).toEqual([[null]])
  })

  it('does not let the prompt be chosen when the lookup does not allow empty', async () => {
    harness = await mountWith(LookupField, { ...base, lookup: { ...lookup, allowEmpty: false } })

    expect(select().options[0]!.disabled).toBe(true)
  })

  it('is disabled when told to and marks required and invalid states', async () => {
    harness = await mountWith(LookupField, {
      ...base,
      disabled: true,
      required: true,
      invalid: true,
    })

    expect(select().disabled).toBe(true)
    expect(select().getAttribute('aria-required')).toBe('true')
    expect(select().className).toContain('select-error')
  })

  it('marks a changed value', async () => {
    harness = await mountWith(LookupField, { ...base, changed: true })

    expect(select().className).toContain('select-info')
  })

  it('waits, disabled and without asking, until the parent value is known', async () => {
    const dependent = { ...lookup, source: '/api/Branch', parentField: 'bankId' }

    harness = await mountWith(LookupField, { ...base, lookup: dependent, parentValue: '' })

    expect(useApi).not.toHaveBeenCalled()
    expect(select().disabled).toBe(true)
  })

  it('asks for the choices of the parent once the parent value is known', async () => {
    const dependent = { ...lookup, source: '/api/Branch', parentField: 'bankId' }

    harness = await mountWith(LookupField, { ...base, lookup: dependent, parentValue: 'a b' })

    expect(useApi).toHaveBeenCalledWith('/api/Branch/a%20b')
    expect(select().disabled).toBe(false)
  })

  it('shows a stored value the rows no longer hold, marked as an error', async () => {
    harness = await mountWith(LookupField, { ...base, modelValue: 9 })

    expect(select().value).toBe('9')
    expect(select().selectedOptions[0]!.textContent).toContain('9 (no longer exists)')
    expect(select().className).toContain('select-error')
  })

  it('selects a stored value that is present without calling it gone', async () => {
    harness = await mountWith(LookupField, { ...base, modelValue: 1 })

    expect(select().options).toHaveLength(3)
    expect(select().className).not.toContain('select-error')
  })

  it('offers the empty choice, enabled, when nothing is stored', async () => {
    harness = await mountWith(LookupField, { ...base, modelValue: '' })

    expect(select().value).toBe('')
    expect(select().options[0]!.disabled).toBe(false)
    expect(select().className).not.toContain('select-error')
  })

  it('is disabled when the choices cannot be loaded', async () => {
    useApi.mockRejectedValue(new Error('refused'))

    harness = await mountWith(LookupField, base)

    expect(select().disabled).toBe(true)
  })
})

describe('LookupField over ranges', () => {
  const ranged: FormLookup = {
    ...lookup,
    textField: 'label',
    valueField: 'minimum',
    upperField: 'maximum',
  }
  const stored = { ...base, lookup: ranged }
  const level = () => harness!.byTestId('field-currency-level') as HTMLInputElement

  function type(value: string): void {
    level().value = value
    level().dispatchEvent(new Event('change', { bubbles: true }))
  }

  beforeEach(() => {
    useApi.mockResolvedValue([
      { label: 'Review', minimum: 100, maximum: 199 },
      { label: 'Decline', minimum: 500, maximum: 599 },
    ])
  })

  it('shows no number until a range is chosen', async () => {
    harness = await mountWith(LookupField, { ...stored, modelValue: 0 })

    expect(select().options).toHaveLength(3)
    expect(level()).toBeNull()
  })

  it('keeps a stored value inside a range, bounded by that range', async () => {
    harness = await mountWith(LookupField, { ...stored, modelValue: 150 })

    expect(select().value).toBe('100')
    expect(level().value).toBe('150')
    expect(level().min).toBe('100')
    expect(level().max).toBe('199')
  })

  it('emits the minimum when a range is chosen', async () => {
    harness = await mountWith(LookupField, { ...stored, modelValue: 150 }, ['update:modelValue'])

    select().value = '500'
    select().dispatchEvent(new Event('change', { bubbles: true }))

    expect(harness.mounted.emitted['update:modelValue']).toEqual([[500]])
  })

  it('emits the typed value, held inside the range and whole', async () => {
    harness = await mountWith(LookupField, { ...stored, modelValue: 150 }, ['update:modelValue'])

    type('175')
    type('900')
    type('1')
    type('120.7')
    type('')

    expect(harness.mounted.emitted['update:modelValue']).toEqual([
      [175],
      [199],
      [100],
      [120],
      [100],
    ])
  })

  it('draws no number for a lookup without ranges', async () => {
    useApi.mockResolvedValue(rows)

    harness = await mountWith(LookupField, { ...base, modelValue: 1 })

    expect(select().value).toBe('1')
    expect(level()).toBeNull()
  })
})
