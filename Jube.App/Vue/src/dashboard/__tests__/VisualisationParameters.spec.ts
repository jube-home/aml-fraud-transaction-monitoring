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

vi.mock('../api', () => ({
  dashboardApi: { createParameter: vi.fn(), updateParameter: vi.fn(), deleteParameter: vi.fn() },
}))

import VisualisationParameters from '../VisualisationParameters.vue'
import { auditParameters } from '../parameters'
import { parameterType, type ParameterDefinition, type TileDefinition } from '../types'

let harness: Harness | undefined

const definitions: ParameterDefinition[] = [
  { id: 1, name: 'from', dataTypeId: parameterType.dateTime, defaultValue: '7', required: true },
  { id: 2, name: 'spare', dataTypeId: parameterType.text, defaultValue: null, required: false },
  { id: 3, name: 'refunds', dataTypeId: parameterType.flag, defaultValue: '0', required: false },
]

const tile = (id: number, command: string): TileDefinition => ({
  id,
  name: `T${id}`,
  columnSpan: 1,
  rowSpan: 1,
  priority: id,
  command,
})

const tiles = [tile(1, 'select @from, @refunds'), tile(2, 'select @from, @channel')]

async function mount(editable: boolean, shown = definitions): Promise<void> {
  harness = await mountWith(
    VisualisationParameters,
    {
      definitions: shown,
      values: { 1: '2026-01-01T00:00', 2: '', 3: '1' },
      missing: [],
      editable,
      audit: auditParameters(shown, tiles),
      registryId: 5,
      tiles,
    },
    ['change', 'run', 'details'],
  )
}

async function click(testId: string): Promise<void> {
  harness!.byTestId(testId)!.click()
  await harness!.settle()
}

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

describe('VisualisationParameters', () => {
  it('shows the controls under a legend with Run as the one primary button when viewing', async () => {
    await mount(false)

    expect(harness!.root.querySelector('legend')!.textContent).toContain('Parameters')
    expect(harness!.byTestId('parameter-1')!.getAttribute('aria-required')).toBe('true')
    expect((harness!.byTestId('parameter-3') as HTMLInputElement).checked).toBe(true)
    expect(harness!.byTestId('param-edit-1')).toBeNull()
    expect(harness!.byTestId('param-add')).toBeNull()
    expect(harness!.byTestId('visualisation-run')!.className).toContain('btn-primary')
  })

  it('offers a pencil, the use of each parameter and a declare button while arranging', async () => {
    await mount(true)

    expect(harness!.byTestId('param-edit-1')!.getAttribute('aria-label')).toBe(
      'Edit parameter from',
    )
    expect(harness!.byTestId('param-usage-1')!.textContent).toContain('used by 2')
    expect(harness!.byTestId('param-usage-2')!.textContent).toContain('not used')
    expect(harness!.byTestId('param-usage-2')!.className).toContain('badge-warning')
    expect(harness!.byTestId('param-declare-channel')!.textContent).toContain(
      'Declare @channel, used by 1',
    )
    expect(harness!.byTestId('param-add')).not.toBeNull()
  })

  it('opens an empty text editor on Add and makes it the primary action', async () => {
    await mount(true)

    await click('param-add')

    expect(harness!.byTestId('param-editor-new')).not.toBeNull()
    expect((harness!.byTestId('param-name') as HTMLInputElement).value).toBe('')
    expect((harness!.byTestId('param-type') as HTMLSelectElement).value).toBe('1')
    expect(harness!.byTestId('visualisation-run')!.className).not.toContain('btn-primary')
  })

  it('opens Declare with the name filled and the type guessed', async () => {
    await mount(true, definitions.slice(0, 1))
    harness!.mounted.setProps({
      audit: auditParameters(definitions.slice(0, 1), [tile(3, 'select @topN')]),
    })
    await harness!.settle()

    await click('param-declare-topN')

    expect((harness!.byTestId('param-name') as HTMLInputElement).value).toBe('topN')
    expect((harness!.byTestId('param-type') as HTMLSelectElement).value).toBe(
      String(parameterType.integer),
    )
    expect((harness!.byTestId('param-default') as HTMLInputElement).value).toBe('0')
  })

  it('keeps one editor open at a time and closes it on a second press', async () => {
    await mount(true)

    await click('param-edit-1')
    expect(harness!.byTestId('param-editor-1')).not.toBeNull()

    await click('param-edit-2')
    expect(harness!.byTestId('param-editor-1')).toBeNull()
    expect(harness!.byTestId('param-editor-2')).not.toBeNull()

    await click('param-edit-2')
    expect(harness!.byTestId('param-editor-2')).toBeNull()
  })

  it('closes on Cancel and hands the record beat the parameter for its history', async () => {
    await mount(true)

    await click('param-edit-2')
    await click('param-history')
    expect(harness!.mounted.emitted.details).toEqual([[2]])

    await click('param-cancel')
    expect(harness!.byTestId('param-editor-2')).toBeNull()
  })

  it('says how to start when there is nothing declared or used', async () => {
    harness = await mountWith(VisualisationParameters, {
      definitions: [],
      values: {},
      missing: [],
      editable: true,
      audit: auditParameters([], []),
      registryId: 5,
      tiles: [],
    })

    expect(harness.byTestId('param-none')).not.toBeNull()
    expect(harness.byTestId('visualisation-run')).toBeNull()
    expect(harness.byTestId('param-add')).not.toBeNull()
  })
})
