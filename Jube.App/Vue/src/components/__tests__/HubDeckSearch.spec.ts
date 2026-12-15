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
import HubDeckHost from './HubDeckHost.vue'

let harness: Harness | undefined

beforeEach(() => {
  vi.spyOn(HTMLElement.prototype, 'offsetParent', 'get').mockImplementation(function (
    this: HTMLElement,
  ) {
    for (let node: HTMLElement | null = this; node; node = node.parentElement) {
      if (node.style.display === 'none') return null
    }

    return document.body
  })
})

afterEach(() => {
  harness?.unmount()
  vi.restoreAllMocks()
})

async function type(text: string): Promise<void> {
  const search = harness!.byTestId('hub-search') as HTMLInputElement

  search.value = text
  search.dispatchEvent(new Event('input', { bubbles: true }))
  await harness!.settle()
}

const visible = (id: string) =>
  (harness!.byTestId(`hub-${id}`) as HTMLElement).style.display !== 'none'

describe('HubDeck', () => {
  it('shows a search box over all of its tiles', async () => {
    harness = await mountWith(HubDeckHost, {})

    const search = harness.byTestId('hub-search') as HTMLInputElement

    expect(search.getAttribute('aria-label')).toBe('Find a card')
    expect(visible('alpha')).toBe(true)
    expect(visible('beta')).toBe(true)
  })

  it('hides tiles that do not match what is typed', async () => {
    harness = await mountWith(HubDeckHost, {})

    await type('model')

    expect(visible('alpha')).toBe(false)
    expect(visible('beta')).toBe(true)
  })

  it('matches on the meta text as well as the label', async () => {
    harness = await mountWith(HubDeckHost, {})

    await type('first')

    expect(visible('alpha')).toBe(true)
    expect(visible('beta')).toBe(false)
  })

  it('says nothing matches when every tile is hidden', async () => {
    harness = await mountWith(HubDeckHost, {})

    expect(harness.byTestId('hub-no-match')).toBeNull()

    await type('zzz')

    expect(harness.byTestId('hub-no-match')?.textContent?.trim()).toBe('Nothing matches')
  })

  it('clears the search with escape', async () => {
    harness = await mountWith(HubDeckHost, {})

    await type('zzz')
    harness
      .byTestId('hub-search')!
      .dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }))
    await harness.settle()

    expect(visible('alpha')).toBe(true)
    expect(harness.byTestId('hub-no-match')).toBeNull()
  })

  it('opens the first visible tile on enter', async () => {
    harness = await mountWith(HubDeckHost, {}, ['open'])

    await type('model')
    harness
      .byTestId('hub-search')!
      .dispatchEvent(
        new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true }),
      )

    expect(harness.mounted.emitted.open).toEqual([['beta']])
  })

  it('draws only its tiles, with no search box, when bare', async () => {
    harness = await mountWith(HubDeckHost, { bare: true })

    expect(harness.byTestId('hub-search')).toBeNull()
    expect(harness.byTestId('hub-alpha')).not.toBeNull()
    expect(harness.byTestId('hub-beta')).not.toBeNull()
  })
})
