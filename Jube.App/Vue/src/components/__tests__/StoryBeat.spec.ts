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
import StoryBeatHost from './StoryBeatHost.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

const base = { id: 'models', title: 'Models', run: () => undefined }

describe('StoryBeat', () => {
  it('shows a working beat as the current step with its title, name and body', async () => {
    harness = await mountWith(StoryBeatHost, { ...base, working: true, name: 'Fraud v2' })

    const beat = harness.byTestId('beat-models')!

    expect(beat.getAttribute('aria-current')).toBe('step')
    expect(beat.getAttribute('data-state')).toBe('working')
    expect(beat.querySelector('h2')?.textContent?.trim()).toBe('Models')
    expect(beat.textContent).toContain('Fraud v2')
    expect(harness.byTestId('beat-body')).not.toBeNull()
    expect(harness.byTestId('receipt-models')).toBeNull()
  })

  it('shows a finished beat as a receipt button that hides the body', async () => {
    harness = await mountWith(StoryBeatHost, { ...base, working: false, name: 'Fraud v2' })

    const beat = harness.byTestId('beat-models')!

    expect(beat.getAttribute('aria-current')).toBeNull()
    expect(beat.getAttribute('data-state')).toBe('receipt')
    expect(harness.byTestId('receipt-models')?.textContent).toContain('Models')
    expect(harness.byTestId('receipt-models')?.textContent).toContain('Fraud v2')
    expect(harness.byTestId('beat-body')).toBeNull()
  })

  it('emits reopen when the receipt is clicked', async () => {
    harness = await mountWith(StoryBeatHost, { ...base, working: false }, ['reopen'])

    harness.byTestId('receipt-models')!.click()

    expect(harness.mounted.emitted.reopen).toHaveLength(1)
  })

  it('shows each fact with a badge tone, neutral when none is given', async () => {
    harness = await mountWith(StoryBeatHost, {
      ...base,
      working: true,
      facts: [{ text: '3 rules', tone: 'success' }, { text: 'draft' }],
    })

    const badges = [...harness.byTestId('beat-models')!.querySelectorAll('header .badge')]

    expect(badges.map((badge) => badge.textContent)).toEqual(['3 rules', 'draft'])
    expect(badges[0]!.className).toContain('badge-success')
    expect(badges[1]!.className).toContain('badge-neutral')
  })

  it('shows facts on the receipt too', async () => {
    harness = await mountWith(StoryBeatHost, {
      ...base,
      working: false,
      facts: [{ text: '3 rules', tone: 'warning' }],
    })

    expect(harness.byTestId('receipt-models')?.querySelector('.badge-warning')?.textContent).toBe(
      '3 rules',
    )
  })

  it('says it has changed on both the working beat and the receipt', async () => {
    harness = await mountWith(StoryBeatHost, { ...base, working: true, changed: true })
    expect(harness.byTestId('beat-models')?.textContent).toContain('Changed')
    harness.unmount()

    harness = await mountWith(StoryBeatHost, { ...base, working: false, changed: true })
    expect(harness.byTestId('receipt-models')?.textContent).toContain('Changed')
  })

  it('flags unsaved work on the working beat only when there is some', async () => {
    harness = await mountWith(StoryBeatHost, { ...base, working: true })
    expect(harness.byTestId('unsaved-models')).toBeNull()
    harness.unmount()

    harness = await mountWith(StoryBeatHost, { ...base, working: true, unsaved: true })
    expect(harness.byTestId('unsaved-models')?.textContent).toContain('Unsaved')
  })

  it('shows a back button registered by the beat body and runs it when clicked', async () => {
    const run = vi.fn()

    harness = await mountWith(StoryBeatHost, { ...base, working: true, run })

    const back = harness.byTestId('back-models')!

    expect(back.getAttribute('aria-label')).toBe('Back to Models')

    back.click()

    expect(run).toHaveBeenCalledTimes(1)
  })
})
