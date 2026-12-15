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
import SearchCardHost from './SearchCardHost.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

function submit(): void {
  harness!
    .byTestId('finder')!
    .dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }))
}

describe('SearchCard', () => {
  it('puts the one primary action last, after the secondary actions', async () => {
    harness = await mountWith(SearchCardHost, {})

    const buttons = [...harness.root.querySelectorAll('[data-testid="search-actions"] button')]

    expect(buttons.map((button) => button.getAttribute('data-testid'))).toEqual(['clear', 'go'])
    expect(harness.root.querySelectorAll('.btn-primary')).toHaveLength(1)
    expect(harness.byTestId('finder')!.querySelector('[data-testid="term"]')).not.toBeNull()
  })

  it('searches when the form is submitted', async () => {
    harness = await mountWith(SearchCardHost, {}, ['search'])

    submit()
    await harness.settle()

    expect(harness.mounted.emitted.search).toHaveLength(1)
  })

  it('stays disabled with the reason in a tooltip and does not search', async () => {
    harness = await mountWith(SearchCardHost, { disabled: true }, ['search'])

    const button = harness.byTestId('go') as HTMLButtonElement

    submit()
    await harness.settle()

    expect(button.disabled).toBe(true)
    expect(button.parentElement!.getAttribute('title')).toBe('Type something first.')
    expect(harness.mounted.emitted.search ?? []).toHaveLength(0)
  })

  it('cannot be submitted again while busy', async () => {
    harness = await mountWith(SearchCardHost, { busy: true }, ['search'])

    submit()
    await harness.settle()

    expect((harness.byTestId('go') as HTMLButtonElement).disabled).toBe(true)
    expect(harness.mounted.emitted.search ?? []).toHaveLength(0)
  })
})
