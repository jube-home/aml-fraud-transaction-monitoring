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
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import PanelCardHost from './PanelCardHost.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

describe('PanelCard', () => {
  it('shows the title as a level three heading with the body beneath', async () => {
    harness = await mountWith(PanelCardHost, { title: 'Details' })

    const heading = harness.root.querySelector('h3')

    expect(heading?.textContent?.trim()).toBe('Details')
    expect(harness.root.querySelector('h2')).toBeNull()
    expect(harness.byTestId('panel-body')?.textContent).toBe('Body')
  })

  it('shows a level two heading when asked', async () => {
    harness = await mountWith(PanelCardHost, { title: 'Details', level: 2 })

    expect(harness.root.querySelector('h2')?.textContent?.trim()).toBe('Details')
    expect(harness.root.querySelector('h3')).toBeNull()
  })

  it('shows no heading when the title is empty', async () => {
    harness = await mountWith(PanelCardHost, { title: '' })

    expect(harness.root.querySelector('h2, h3')).toBeNull()
  })

  it('numbers the panel with the step, hidden from assistive technology', async () => {
    harness = await mountWith(PanelCardHost, { title: 'x', step: 2 })

    const badge = harness.root.querySelector('header [aria-hidden="true"]')

    expect(badge?.textContent?.trim()).toBe('2')
  })

  it('shows the step zero rather than treating it as absent', async () => {
    harness = await mountWith(PanelCardHost, { title: 'x', step: 0 })

    expect(harness.root.querySelector('header [aria-hidden="true"]')?.textContent?.trim()).toBe('0')
  })

  it('prefers the step over the icon slot', async () => {
    harness = await mountWith(PanelCardHost, { title: 'x', step: 1, icon: true })

    expect(harness.byTestId('panel-icon')).toBeNull()
  })

  it('shows the icon slot when there is no step', async () => {
    harness = await mountWith(PanelCardHost, { title: 'x', icon: true })

    expect(harness.byTestId('panel-icon')).not.toBeNull()
  })

  it('shows the actions slot in the header', async () => {
    harness = await mountWith(PanelCardHost, { title: 'x', actions: true })

    expect(harness.root.querySelector('header [data-testid="panel-action"]')).not.toBeNull()
  })

  it('offers help from the hint', async () => {
    harness = await mountWith(PanelCardHost, { title: 'Details', hint: 'What this panel is for' })

    expect(harness.byTestId('field-help-text')?.textContent).toContain('What this panel is for')
  })

  it('leaves out the body when it is bodyless', async () => {
    harness = await mountWith(PanelCardHost, { title: 'x', bodyless: true })

    expect(harness.byTestId('panel-body')).toBeNull()
  })
})
