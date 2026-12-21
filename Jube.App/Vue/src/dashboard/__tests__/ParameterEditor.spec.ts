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
import { ApiError } from '../../api/useApi'
import {
  installDialogStubs,
  mountWith,
  type Harness,
} from '../../cases/checklist/__tests__/support'

const createParameter = vi.hoisted(() => vi.fn())
const updateParameter = vi.hoisted(() => vi.fn())
const deleteParameter = vi.hoisted(() => vi.fn())

vi.mock('../api', () => ({ dashboardApi: { createParameter, updateParameter, deleteParameter } }))

import ParameterEditor from '../ParameterEditor.vue'
import { draftOf, newDraft, type ParameterDraft } from '../parameterDraft'
import { parameterType, type ParameterDefinition, type TileDefinition } from '../types'

let harness: Harness | undefined

const from: ParameterDefinition = {
  id: 1,
  name: 'from',
  dataTypeId: parameterType.dateTime,
  defaultValue: '7',
  required: false,
  version: 3,
  visualisationRegistryId: 5,
  active: true,
  description: 'Start of the window',
}

const tile = (id: number, command: string, locked = false): TileDefinition => ({
  id,
  name: `T${id}`,
  columnSpan: 1,
  rowSpan: 1,
  priority: id,
  command,
  locked,
})

async function mount(
  definition: ParameterDefinition | undefined,
  tiles: TileDefinition[] = [],
  usedBy = 0,
): Promise<void> {
  const draft = definition ? draftOf(definition) : newDraft()

  harness = await mountWith(
    ParameterEditor,
    {
      registryId: 5,
      target: definition?.id ?? 'new',
      definition,
      baseline: draft,
      draft,
      tiles,
      usedBy,
    },
    ['update:draft', 'close', 'details'],
  )
}

async function sync(): Promise<void> {
  const changes = harness!.mounted.emitted['update:draft'] ?? []
  const last = changes[changes.length - 1]?.[0] as ParameterDraft | undefined

  if (last) harness!.mounted.setProps({ draft: last })

  await harness!.settle()
}

async function type(testId: string, value: string): Promise<void> {
  const input = harness!.byTestId(testId) as HTMLInputElement

  input.value = value
  input.dispatchEvent(new Event('input', { bubbles: true }))
  await sync()
}

async function choose(dataTypeId: number): Promise<void> {
  const select = harness!.byTestId('param-type') as HTMLSelectElement

  select.value = String(dataTypeId)
  select.dispatchEvent(new Event('change', { bubbles: true }))
  await sync()
}

async function click(testId: string): Promise<void> {
  harness!.byTestId(testId)!.click()
  await harness!.settle()
}

beforeEach(() => {
  installDialogStubs()
  for (const mock of [createParameter, updateParameter, deleteParameter]) mock.mockReset()
})

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

describe('ParameterEditor', () => {
  it('draws the default control that suits each type, a date as days before today', async () => {
    await mount(undefined)

    expect((harness!.byTestId('param-default') as HTMLInputElement).type).toBe('text')

    await choose(parameterType.integer)
    expect((harness!.byTestId('param-default') as HTMLInputElement).type).toBe('number')
    expect((harness!.byTestId('param-default') as HTMLInputElement).value).toBe('0')

    await choose(parameterType.decimal)
    expect((harness!.byTestId('param-default') as HTMLInputElement).step).toBe('any')

    await choose(parameterType.dateTime)
    expect(harness!.root.textContent).toContain('Days before today')
    expect((harness!.byTestId('param-default') as HTMLInputElement).type).toBe('number')

    await choose(parameterType.flag)
    expect((harness!.byTestId('param-default') as HTMLInputElement).className).toContain('toggle')
  })

  it('says what a name will be saved as only when the token differs from what was typed', async () => {
    await mount(undefined)

    await type('param-name', 'from_date')
    expect(harness!.byTestId('param-saved-as')).toBeNull()

    await type('param-name', 'from date')
    expect(harness!.byTestId('param-saved-as')!.textContent).toContain('Will be saved as from_date')
  })

  it('adds a parameter with the whole body, sending no default for empty text', async () => {
    createParameter.mockResolvedValue({ id: 9 })
    await mount(undefined)

    await type('param-name', 'channel')
    await click('param-save')

    expect(createParameter).toHaveBeenCalledWith({
      id: 0,
      visualisationRegistryId: 5,
      name: 'channel',
      description: null,
      active: true,
      locked: false,
      dataTypeId: parameterType.text,
      defaultValue: null,
      required: false,
    })
    expect(harness!.mounted.emitted.close).toHaveLength(1)
  })

  it('tells how many tiles a rename rewrites and sends the version with the new name', async () => {
    updateParameter.mockResolvedValue({ ...from, name: 'start' })
    await mount(from, [tile(1, 'select @from'), tile(2, 'select @from')], 2)

    expect(harness!.byTestId('param-rename-effect')).toBeNull()

    await type('param-name', 'start')
    expect(harness!.byTestId('param-rename-effect')!.textContent).toContain('2 tiles use this name')

    await click('param-save')

    expect(updateParameter).toHaveBeenCalledWith(
      expect.objectContaining({ id: 1, version: 3, name: 'start', defaultValue: '7' }),
    )
  })

  it('shows the server refusal under the field it belongs to', async () => {
    updateParameter.mockRejectedValue(
      new ApiError(400, {
        errors: [{ propertyName: 'Name', errorMessage: 'Tile Totals already uses start.' }],
      }),
    )
    await mount(from)

    await type('param-name', 'start')
    await click('param-save')

    expect(harness!.byTestId('param-name-error')!.textContent).toContain(
      'Tile Totals already uses start.',
    )
    expect(harness!.byTestId('param-name')!.getAttribute('aria-invalid')).toBe('true')
    expect(harness!.byTestId('param-failed')).toBeNull()
    expect(harness!.mounted.emitted.close).toBeUndefined()
  })

  it('says it failed when the server gives no field', async () => {
    updateParameter.mockRejectedValue(new ApiError(500, {}))
    await mount(from)

    await type('param-name', 'start')
    await click('param-save')

    expect(harness!.byTestId('param-failed')).not.toBeNull()
  })

  it('deletes only through the confirm dialog', async () => {
    deleteParameter.mockResolvedValue(undefined)
    await mount(from)

    await click('param-delete')
    expect(deleteParameter).not.toHaveBeenCalled()
    expect(harness!.byTestId('param-delete-dialog')!.hasAttribute('open')).toBe(true)

    await click('param-delete-confirm')

    expect(deleteParameter).toHaveBeenCalledWith(1)
  })

  it('disables the name, naming the tile, when a locked tile uses the parameter', async () => {
    await mount(from, [tile(1, 'select 1'), tile(7, 'select @FROM', true)])

    expect((harness!.byTestId('param-name') as HTMLInputElement).disabled).toBe(true)
    expect(harness!.byTestId('param-name-locked')!.textContent).toContain('T7')
    expect((harness!.byTestId('param-type') as HTMLSelectElement).disabled).toBe(false)
    expect(harness!.byTestId('param-save')).not.toBeNull()
  })

  it('leaves the name open when only an unlocked tile uses it', async () => {
    await mount(from, [tile(7, 'select @from')])

    expect((harness!.byTestId('param-name') as HTMLInputElement).disabled).toBe(false)
    expect(harness!.byTestId('param-name-locked')).toBeNull()
  })

  it('shows a locked parameter read only, with no Save or Delete', async () => {
    await mount({ ...from, locked: true })

    expect((harness!.byTestId('param-name') as HTMLInputElement).disabled).toBe(true)
    expect((harness!.byTestId('param-type') as HTMLSelectElement).disabled).toBe(true)
    expect(harness!.byTestId('param-save')).toBeNull()
    expect(harness!.byTestId('param-delete')).toBeNull()
    expect(harness!.byTestId('param-history')).not.toBeNull()
  })

  it('keeps Save off for an existing parameter until something changes', async () => {
    await mount(from)

    expect((harness!.byTestId('param-save') as HTMLButtonElement).disabled).toBe(true)

    await type('param-default', '14')

    expect((harness!.byTestId('param-save') as HTMLButtonElement).disabled).toBe(false)
  })
})
