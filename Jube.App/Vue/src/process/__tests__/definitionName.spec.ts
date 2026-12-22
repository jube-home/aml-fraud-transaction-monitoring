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
import { describe, expect, it } from 'vitest'
import { definitionLabel } from '../definitionName'

describe('definitionLabel', () => {
  it('returns the name when it has content', () => {
    expect(definitionLabel('Onboarding', 'onboard')).toBe('Onboarding')
  })

  it('falls back to the key when the name is null, undefined, empty or blank', () => {
    expect(definitionLabel(null, 'onboard')).toBe('onboard')
    expect(definitionLabel(undefined, 'onboard')).toBe('onboard')
    expect(definitionLabel('', 'onboard')).toBe('onboard')
    expect(definitionLabel('   ', 'onboard')).toBe('onboard')
  })

  it('keeps the name untrimmed when it has content', () => {
    expect(definitionLabel(' Onboarding ', 'onboard')).toBe(' Onboarding ')
  })
})
