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
import { hubStoryKey, type HubStory } from '../../composables/hubStoryKey'
import Host from './StorySpineLeadHost.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

const hubReopened = vi.fn()

const story: HubStory = {
  lead: () => [{ id: 'entry', title: 'Platform', facts: [] }],
  reopen: (index) => hubReopened(index),
  inner: () => undefined,
  write: () => undefined,
}

const beats = [
  { id: 'root', title: 'Tenants', facts: [] },
  { id: 'record', title: 'Tenant', name: 'Acme', facts: [] },
]

describe('StorySpine inside a hub', () => {
  it('draws the hub beat ahead of its own, and only the last as the working beat', async () => {
    harness = await mountWith(Host, { story, beats }, ['reopen'])

    expect(harness.byTestId('receipt-entry')?.textContent).toContain('Platform')
    expect(harness.byTestId('receipt-root')?.textContent).toContain('Tenants')
    expect(harness.byTestId('beat-record')?.getAttribute('data-state')).toBe('working')
    expect(harness.byTestId('slot-index')?.textContent).toBe('1')
  })

  it('sends a click on the hub beat to the hub and any other to its own owner, from its own zero', async () => {
    hubReopened.mockClear()
    harness = await mountWith(Host, { story, beats }, ['reopen'])

    harness.byTestId('receipt-entry')!.click()
    harness.byTestId('receipt-root')!.click()

    expect(hubReopened).toHaveBeenCalledWith(0)
    expect(harness.mounted.emitted.reopen).toEqual([[0]])
  })
})
