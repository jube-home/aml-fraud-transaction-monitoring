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
import { defineComponent, h } from 'vue'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import ApiAlert from '../ApiAlert.vue'
import BackLink from '../BackLink.vue'
import EmptyState from '../EmptyState.vue'
import LoadingBlock from '../LoadingBlock.vue'

vi.mock('vue-router', () => ({
  RouterLink: defineComponent({
    props: { to: { type: [Object, String], default: '' } },
    setup:
      (props, { slots }) =>
      () =>
        h('a', { 'data-to': JSON.stringify(props.to) }, slots.default?.()),
  }),
}))

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

describe('ApiAlert', () => {
  it('is an error alert by default', async () => {
    harness = await mountWith(ApiAlert, { 'data-testid': 'a' })

    const root = harness.byTestId('a')

    expect(root?.getAttribute('role')).toBe('alert')
    expect(root?.className).toContain('alert-error')
    expect(root?.querySelector('svg')).not.toBeNull()
  })

  it('is an error alert for a denial, a warning for a warning and a polite note for information', async () => {
    harness = await mountWith(ApiAlert, { kind: 'denied', 'data-testid': 'a' })
    expect(harness.byTestId('a')?.className).toContain('alert-error')
    harness.unmount()

    harness = await mountWith(ApiAlert, { kind: 'warning', 'data-testid': 'a' })
    expect(harness.byTestId('a')?.className).toContain('alert-warning')
    expect(harness.byTestId('a')?.getAttribute('role')).toBe('alert')
    harness.unmount()

    harness = await mountWith(ApiAlert, { kind: 'info', 'data-testid': 'a' })
    expect(harness.byTestId('a')?.getAttribute('role')).toBe('note')
    expect(harness.byTestId('a')?.className).toContain('alert-info')
  })
})

describe('LoadingBlock', () => {
  it('announces itself to a screen reader and draws one skeleton per block', async () => {
    harness = await mountWith(LoadingBlock, {
      blocks: ['h-4', 'h-8', 'h-12'],
      label: 'Loading cases',
      'data-testid': 'l',
    })

    const root = harness.byTestId('l')

    expect(root?.getAttribute('role')).toBe('status')
    expect(root?.querySelector('.sr-only')?.textContent).toBe('Loading cases')
    expect(root?.querySelectorAll('.skeleton')).toHaveLength(3)
  })

  it('says the common loading text when no label is given', async () => {
    harness = await mountWith(LoadingBlock, { 'data-testid': 'l' })

    expect(harness.byTestId('l')?.querySelector('.sr-only')?.textContent?.length).toBeGreaterThan(0)
  })
})

describe('EmptyState', () => {
  it('is centred muted text', async () => {
    harness = await mountWith(EmptyState, { 'data-testid': 'e' })

    expect(harness.byTestId('e')?.className).toContain('text-center')
  })
})

describe('BackLink', () => {
  it('is a small button link with a mirrored arrow for right to left languages', async () => {
    harness = await mountWith(BackLink, { to: { name: 'cases' }, 'data-testid': 'b' })

    const root = harness.byTestId('b')

    expect(root?.getAttribute('data-to')).toBe(JSON.stringify({ name: 'cases' }))
    expect(root?.querySelector('svg')?.getAttribute('class')).toContain('rtl:rotate-180')
  })
})
