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
import { useUiStore } from '../../stores/ui'
import ThemeSwitcher from '../ThemeSwitcher.vue'

let harness: Harness | undefined

beforeEach(() => {
  localStorage.clear()
  vi.stubGlobal(
    'matchMedia',
    vi.fn(() => ({ matches: false, addEventListener: vi.fn(), removeEventListener: vi.fn() })),
  )
})

afterEach(() => {
  harness?.unmount()
  vi.unstubAllGlobals()
})

const pressed = (id: string) => harness!.byTestId(id)?.getAttribute('aria-pressed')

describe('ThemeSwitcher', () => {
  it('is a labelled group of three theme buttons with the system one pressed first', async () => {
    harness = await mountWith(ThemeSwitcher, {})

    expect(harness.root.querySelector('[role="group"]')?.getAttribute('aria-label')).toBe('Theme')
    expect(pressed('theme-system')).toBe('true')
    expect(pressed('theme-light')).toBe('false')
    expect(pressed('theme-dark')).toBe('false')
  })

  it('names each button for assistive technology', async () => {
    harness = await mountWith(ThemeSwitcher, {})

    expect(harness.byTestId('theme-light')?.querySelector('.sr-only')?.textContent).toBe('Light')
    expect(harness.byTestId('theme-dark')?.querySelector('.sr-only')?.textContent).toBe('Dark')
    expect(harness.byTestId('theme-system')?.querySelector('.sr-only')?.textContent).toBe('System')
  })

  it('chooses the dark theme when its button is clicked and shows it pressed', async () => {
    harness = await mountWith(ThemeSwitcher, {})

    harness.byTestId('theme-dark')!.click()
    await harness.settle()

    expect(useUiStore(harness.pinia).theme).toBe('dark')
    expect(pressed('theme-dark')).toBe('true')
    expect(pressed('theme-system')).toBe('false')
  })

  it('chooses the light theme when its button is clicked', async () => {
    harness = await mountWith(ThemeSwitcher, {})

    harness.byTestId('theme-light')!.click()
    await harness.settle()

    expect(useUiStore(harness.pinia).theme).toBe('light')
    expect(pressed('theme-light')).toBe('true')
  })
})
