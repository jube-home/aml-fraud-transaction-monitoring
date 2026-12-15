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
import {
  installDialogStubs,
  settle,
  type Harness,
  type stubApi,
} from '../../checklist/__tests__/support'
import { mountActions } from './caseActionsSupport'

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

beforeEach(() => installDialogStubs())

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

async function mount(
  props: Record<string, unknown>,
  detail: Record<string, unknown> = {},
): Promise<Harness> {
  const mounted = await mountActions({ showDecide: false, ...props }, { detail })

  harness = mounted.harness
  stub = mounted.stub

  return harness
}

describe('CaseActionLauncher', () => {
  it('draws the same label and tip in both densities', async () => {
    await mount({ launcher: 'note', density: 'tile' })

    const tile = harness!.byTestId('case-decide-tab-note')!
    const label = tile.querySelector('.truncate')!.textContent!.trim()
    const tip = tile.parentElement!.getAttribute('data-tip')

    harness!.unmount()
    stub!.restore()
    await mount({ launcher: 'note', density: 'button' })

    const button = harness!.byTestId('case-launch-note-test')!

    expect(button.textContent).toContain(label)
    expect(button.parentElement!.getAttribute('data-tip')).toBe(tip)
  })

  it('opens the lightbox with the same call from either density', async () => {
    await mount({ launcher: 'research', density: 'button' })

    harness!.byTestId('case-launch-research-test')!.click()
    await settle()

    expect(harness!.byTestId('case-research-dialog')!.hasAttribute('open')).toBe(true)
  })

  it('opens the lightbox from the tile density', async () => {
    await mount({ launcher: 'note', density: 'tile' })

    harness!.byTestId('case-decide-tab-note')!.click()
    await settle()

    expect(harness!.byTestId('case-note-dialog')!.hasAttribute('open')).toBe(true)
  })

  it('is not drawn when the action is not offered', async () => {
    await mount({ launcher: 'diary', density: 'button' })

    expect(harness!.byTestId('case-launch-diary-test')).toBeNull()
  })

  it('is drawn disabled, with the reason, and opens nothing when nothing is offered', async () => {
    await mount({ launcher: 'macro', density: 'tile' })

    const tile = harness!.byTestId('case-decide-tab-macro') as HTMLButtonElement

    expect(tile.disabled).toBe(true)
    expect(tile.hasAttribute('disabled')).toBe(true)
    expect(tile.textContent).toContain('0 available')
    expect(tile.parentElement!.getAttribute('data-tip')).toBe('This workflow offers no macros.')
    expect(tile.querySelector('kbd')).toBeNull()

    tile.click()
    await settle()

    expect(harness!.byTestId('case-macro-dialog')?.hasAttribute('open') ?? false).toBe(false)
  })

  it('is drawn disabled, with the reason, when it cannot be done yet', async () => {
    await mount({ launcher: 'status', density: 'button' }, { lockedUser: 'sam' })

    const button = harness!.byTestId('case-launch-status-test') as HTMLButtonElement

    expect(button.disabled).toBe(true)
    expect(button.parentElement!.getAttribute('data-tip')).toContain('sam')
  })
})
