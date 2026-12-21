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
import JoobyLauncher from '../JoobyLauncher.vue'
import JoobyWidget from '../JoobyWidget.vue'
import { useJoobyWidgetStore } from '../widgetState'

vi.mock('../JoobyChat.vue', () => ({ default: { __vapor: true, setup: () => [] } }))
vi.mock('../useJooby', () => ({
  useJooby: () => ({
    controller: {
      state: { conversationId: null },
      newConversation: () => Promise.resolve(),
      openConversation: () => Promise.resolve(),
    },
    offline: false,
    landlord: false,
    guard: (action: () => Promise<unknown>) => action(),
  }),
}))

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

describe('the Ask Jooby panel', () => {
  it('overlays the page rather than taking width from it', async () => {
    harness = await mountWith(JoobyWidget, {})
    const classes = harness.byTestId('widget-panel')!.className.split(/\s+/)

    expect(classes).toContain('absolute')
    expect(classes).toContain('overflow-hidden')
    expect(classes).not.toContain('shrink-0')
  })

  it('offers a new conversation and a close control that closes the panel', async () => {
    harness = await mountWith(JoobyWidget, {})
    const widget = useJoobyWidgetStore(harness.pinia)
    widget.toggle()
    await harness.settle()
    const labels = Array.from(harness.byTestId('widget-panel')!.querySelectorAll('button'), (b) =>
      b.getAttribute('aria-label'),
    )

    expect(labels).toEqual(['New conversation', 'Close chat'])

    harness.byTestId('widget-close')!.click()
    await harness.settle()

    expect(widget.open).toBe(false)
  })
})

describe('the Ask Jooby launcher', () => {
  it('keeps the motif and shows a sign while the panel is open', async () => {
    harness = await mountWith(JoobyLauncher, {})
    const button = harness.byTestId('widget-launcher')!
    const sources = () => Array.from(button.querySelectorAll('img'), (i) => i.getAttribute('src'))

    expect(sources()).toEqual(['/images/askjooby-launcher-closed.png'])
    expect(harness.byTestId('widget-launcher-active')).toBeNull()

    button.click()
    await harness.settle()

    expect(useJoobyWidgetStore(harness.pinia).open).toBe(true)
    expect(sources()).toEqual(['/images/askjooby-launcher-closed.png'])
    expect(harness.byTestId('widget-launcher-active')).not.toBeNull()
    expect(button.getAttribute('aria-expanded')).toBe('true')
  })
})
