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

import { Cog } from 'lucide-vue-next'
import { afterEach, describe, expect, it } from 'vitest'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import HubTile from '../HubTile.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

describe('HubTile', () => {
  it('shows the label and meta under a test id built from its id', async () => {
    harness = await mountWith(HubTile, { id: 'rules', label: 'Rules', meta: '3 active' })

    const tile = harness.byTestId('hub-rules')!

    expect(tile.textContent).toContain('Rules')
    expect(tile.textContent).toContain('3 active')
  })

  it('emits open when the tile is clicked', async () => {
    harness = await mountWith(HubTile, { id: 'rules', label: 'Rules' }, ['open'])

    harness.byTestId('hub-open-rules')!.click()

    expect(harness.mounted.emitted.open).toHaveLength(1)
  })

  it('has no open button when it is not openable', async () => {
    harness = await mountWith(HubTile, { id: 'rules', label: 'Rules', openable: false })

    expect(harness.byTestId('hub-open-rules')).toBeNull()
    expect(harness.byTestId('hub-rules')?.textContent).toContain('Rules')
  })

  it('shows a count when one is given, including zero', async () => {
    harness = await mountWith(HubTile, { id: 'rules', label: 'Rules', count: 0 })

    expect(harness.byTestId('hub-total-rules')?.textContent).toBe('0')
  })

  it('shows no count when none is given', async () => {
    harness = await mountWith(HubTile, { id: 'rules', label: 'Rules' })

    expect(harness.byTestId('hub-total-rules')).toBeNull()
  })

  it('shows a loading status instead of the count while pending', async () => {
    harness = await mountWith(HubTile, { id: 'rules', label: 'Rules', count: 5, pending: true })

    expect(harness.root.querySelector('[role="status"]')?.getAttribute('aria-label')).toBe(
      'Loading the form',
    )
    expect(harness.byTestId('hub-total-rules')).toBeNull()
  })

  it('shows the failure text instead of the count when it failed', async () => {
    harness = await mountWith(HubTile, {
      id: 'rules',
      label: 'Rules',
      count: 5,
      failed: 'Could not load',
    })

    expect(harness.byTestId('hub-rules')?.textContent).toContain('Could not load')
    expect(harness.byTestId('hub-total-rules')).toBeNull()
  })

  it('shows a pill coloured for its tone, neutral by default', async () => {
    harness = await mountWith(HubTile, { id: 'rules', label: 'Rules', pill: '2 awaiting' })
    expect(harness.byTestId('hub-pill-rules')?.className).toContain('badge-neutral')
    harness.unmount()

    harness = await mountWith(HubTile, {
      id: 'rules',
      label: 'Rules',
      pill: '2 awaiting',
      tone: 'warning',
    })
    expect(harness.byTestId('hub-pill-rules')?.className).toContain('badge-warning')
    expect(harness.byTestId('hub-pill-rules')?.textContent).toBe('2 awaiting')
  })

  it('offers an add button only when it has an add label, and emits add from it', async () => {
    harness = await mountWith(HubTile, { id: 'rules', label: 'Rules' }, ['add', 'open'])
    expect(harness.byTestId('hub-add-rules')).toBeNull()
    harness.unmount()

    harness = await mountWith(HubTile, { id: 'rules', label: 'Rules', addLabel: 'New rule' }, [
      'add',
      'open',
    ])
    const add = harness.byTestId('hub-add-rules')!

    expect(add.getAttribute('aria-label')).toBe('New rule')

    add.click()

    expect(harness.mounted.emitted.add).toHaveLength(1)
    expect(harness.mounted.emitted.open).toBeUndefined()
  })

  it('draws the icon it is given, hidden from assistive technology', async () => {
    harness = await mountWith(HubTile, { id: 'rules', label: 'Rules', icon: Cog })

    expect(harness.byTestId('hub-rules')?.querySelector('svg[aria-hidden="true"]')).not.toBeNull()
  })

  it('orders itself in a grid when given an order', async () => {
    harness = await mountWith(HubTile, { id: 'rules', label: 'Rules', order: 3 })

    expect((harness.byTestId('hub-rules') as HTMLElement).style.order).toBe('3')
  })
})
