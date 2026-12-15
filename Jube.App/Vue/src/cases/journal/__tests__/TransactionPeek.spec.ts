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

import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import { installHotkeys } from '../../../hotkeys/dispatcher'
import { mountWith, stubApi, type Harness, type StubRoute } from '../../checklist/__tests__/support'
import TransactionPeek from '../TransactionPeek.vue'

const card = {
  id: 2,
  entityAnalysisModelInstanceEntryGuid: 'tx-2',
  referenceDate: '2026-10-20T09:00:00Z',
  createdDate: '2026-10-20T09:00:00Z',
  responseElevation: 912,
  responseElevationName: null,
  hold: null,
  entryKeyValue: 'ACC-441',
  modelName: 'Structuring',
  tags: [],
  activations: [{ name: 'Structuring 9d' }],
  values: [{ group: 'counter', name: 'Deposits9d', value: 9500 }],
  keys: [],
  adaptations: [
    {
      name: 'StructNet',
      sourceId: 1,
      model: null,
      calibration: null,
      result: null,
      contribution: null,
      journey: [],
    },
  ],
}

const routes = (): StubRoute[] => [
  ['GET', /^\/api\/Me$/, () => ({ status: 200, body: { userName: 'alex', permissions: [1] } })],
  ['POST', /^\/api\/CaseKeyJournal\/Transaction$/, () => ({ status: 200, body: card })],
  [
    'POST',
    /^\/api\/CaseKeyJournal\/Transaction\/Activations$/,
    () => ({ status: 200, body: { cards: [] } }),
  ],
]

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined
let uninstall: (() => void) | undefined

beforeEach(() => {
  uninstall = installHotkeys()
})

afterEach(() => {
  harness?.unmount()
  stub?.restore()
  uninstall?.()
})

async function mount(patch: Record<string, unknown> = {}): Promise<Harness> {
  stub = stubApi(routes())
  harness = await mountWith(
    TransactionPeek,
    {
      workflow: 'workflow',
      id: 2,
      lanes: [],
      canAddLane: true,
      tab: null,
      active: true,
      ...patch,
    },
    ['close', 'tab'],
  )

  for (let turn = 0; turn < 3; turn++) await harness.settle()

  return harness
}

async function escape(): Promise<void> {
  window.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }))
  await harness!.settle()
}

describe('journal transaction panel', () => {
  it('shows the transaction tab with its sections and the counts on the other tabs', async () => {
    await mount()

    expect(harness!.byTestId('journal-drawer')?.textContent).toContain('Transaction 2')
    expect(harness!.byTestId('tab-journal-transaction')?.getAttribute('aria-selected')).toBe('true')
    expect(harness!.byTestId('tab-journal-fired')?.textContent).toContain('1')
    expect(harness!.byTestId('tab-journal-facts')?.textContent).toContain('1')
    expect(harness!.byTestId('journal-drawer-values')?.textContent).toContain('Deposits9d')
    expect(harness!.byTestId('journal-fired-drawer')).toBeNull()
  })

  it('asks for the fired and facts tabs through the address state', async () => {
    await mount()
    harness!.byTestId('tab-journal-fired')!.click()
    harness!.byTestId('tab-journal-facts')!.click()
    harness!.byTestId('tab-journal-transaction')!.click()
    await harness!.settle()

    expect(harness!.mounted.emitted.tab).toEqual([['activations'], ['models'], [null]])
  })

  it('draws the tab it is given in place of the transaction sections', async () => {
    await mount({ tab: 'models' })

    expect(harness!.byTestId('journal-facts-drawer')).not.toBeNull()
    expect(harness!.byTestId('journal-facts-model-StructNet')).not.toBeNull()
    expect(harness!.byTestId('journal-drawer-values')).toBeNull()

    harness!.mounted.setProps({ tab: 'activations' })
    for (let turn = 0; turn < 3; turn++) await harness!.settle()

    expect(harness!.byTestId('journal-fired-drawer')).not.toBeNull()
    expect(harness!.byTestId('journal-facts-drawer')).toBeNull()
  })

  it('goes back to the transaction tab on the first Escape and closes on the next', async () => {
    await mount({ tab: 'activations' })
    await escape()

    expect(harness!.mounted.emitted.tab).toEqual([[null]])
    expect(harness!.mounted.emitted.close).toBeUndefined()

    harness!.mounted.setProps({ tab: null })
    await harness!.settle()
    await escape()

    expect(harness!.mounted.emitted.close).toHaveLength(1)
  })

  it('leaves Escape alone when it is not the open transaction', async () => {
    await mount({ active: false })
    await escape()

    expect(harness!.mounted.emitted.close).toBeUndefined()
  })

  it('closes from its button', async () => {
    await mount()
    harness!.byTestId('journal-drawer-close')!.click()
    await harness!.settle()

    expect(harness!.mounted.emitted.close).toHaveLength(1)
  })
})
