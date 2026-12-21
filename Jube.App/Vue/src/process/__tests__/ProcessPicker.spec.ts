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
import { afterEach, describe, expect, it } from 'vitest'
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import ProcessPicker from '../ProcessPicker.vue'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
})

const definition = (key: string, patch: object = {}) => ({
  id: 1,
  definitionKey: key,
  kind: 1,
  name: key.toUpperCase(),
  latestVersionNumber: 2,
  latestStatus: 3,
  approvedVersionNumber: 2,
  createdUser: null,
  createdDate: null,
  ...patch,
})

function server(
  body: object[] | null = [
    definition('onboard'),
    definition('review', { name: '' }),
    definition('draft', { approvedVersionNumber: null }),
    definition('rules', { kind: 2 }),
  ],
) {
  api = stubApi([
    [
      'GET',
      /^\/api\/ProcessDefinition$/,
      () => (body === null ? { status: 500 } : { status: 200, body }),
    ],
  ])
}

const select = () => harness!.root.querySelector('select') as HTMLSelectElement
const options = () =>
  [...select().querySelectorAll('option')].map((option) => [
    option.value,
    option.textContent!.trim(),
  ])

describe('ProcessPicker', () => {
  it('offers the approved process definitions, by name or by key when unnamed', async () => {
    server()
    harness = await mountWith(ProcessPicker, { modelValue: '', label: 'Process' })
    await harness.settle()

    expect(options()).toEqual([
      ['', 'Choose a process'],
      ['onboard', 'ONBOARD'],
      ['review', 'review'],
    ])
  })

  it('leaves out definitions without an approved version, decisions and the excluded ones', async () => {
    server()
    harness = await mountWith(ProcessPicker, {
      modelValue: '',
      label: 'Process',
      exclude: ['onboard'],
    })
    await harness.settle()

    expect(options().map(([value]) => value)).toEqual(['', 'review'])
  })

  it('offers a case process and one with no type, and not an approval process', async () => {
    server([
      definition('triage', { processTypeId: 1 }),
      definition('signoff', { processTypeId: 2 }),
      definition('older', { processTypeId: null }),
    ])
    harness = await mountWith(ProcessPicker, { modelValue: '', label: 'Process' })
    await harness.settle()

    expect(options().map(([value]) => value)).toEqual(['', 'triage', 'older'])
  })

  it('keeps a saved key that is no longer offered so the choice is not lost silently', async () => {
    server()
    harness = await mountWith(ProcessPicker, { modelValue: 'retired', label: 'Process' })
    await harness.settle()

    expect(options()[1]).toEqual(['retired', 'retired'])
    expect(select().value).toBe('retired')
  })

  it('is labelled for assistive technology and reports the chosen key', async () => {
    server()
    harness = await mountWith(ProcessPicker, { modelValue: '', label: 'Process to start' }, [
      'update:modelValue',
    ])
    await harness.settle()

    expect(select().getAttribute('aria-label')).toBe('Process to start')

    select().value = 'review'
    select().dispatchEvent(new Event('change', { bubbles: true }))

    expect(harness.mounted.emitted['update:modelValue']).toEqual([['review']])
  })

  it('offers nothing but the prompt when the definitions cannot be read', async () => {
    server(null)
    harness = await mountWith(ProcessPicker, { modelValue: '', label: 'Process' })
    await harness.settle()

    expect(options()).toEqual([['', 'Choose a process']])
  })
})
