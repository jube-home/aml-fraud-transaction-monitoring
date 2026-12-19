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
import {
  auxiliaryStyle,
  avatars,
  chatStyle,
  compactMessageStyles,
  inputAreaStyle,
  messageStyles,
} from '../deepChatTheme'

const roleNames = [
  'activity',
  'banner',
  'guard',
  'plan',
  'failure',
  'meta',
  'files',
  'who',
  'thinking',
  'thought',
]

describe('messageStyles', () => {
  it('styles the user and the assistant bubbles in the default view', () => {
    expect(messageStyles.default?.user?.bubble?.backgroundColor).toBe('var(--color-primary)')
    expect(messageStyles.default?.ai?.bubble?.backgroundColor).toBe('var(--color-base-100)')
  })

  it('styles every custom role in both the default and the html view', () => {
    for (const role of roleNames) {
      expect(messageStyles.default?.[role], `default ${role}`).toBeDefined()
      expect(messageStyles.html?.[role], `html ${role}`).toBeDefined()
    }
  })

  it('draws the flat roles without a background, border or shadow', () => {
    const banner = messageStyles.default?.banner?.bubble

    expect(banner?.backgroundColor).toBe('transparent')
    expect(banner?.border).toBe('none')
    expect(banner?.boxShadow).toBe('none')
    expect(banner?.width).toBe('100%')
  })

  it('draws the thinking role with a dashed border and italic text', () => {
    const thinking = messageStyles.default?.thinking?.bubble

    expect(thinking?.fontStyle).toBe('italic')
    expect(String(thinking?.border)).toContain('dashed')
  })

  it('widens the bubbles and narrows the indent for the narrow panel', () => {
    expect(compactMessageStyles.default?.ai?.bubble?.maxWidth).toBe('calc(100% - 2.5rem)')
    expect(compactMessageStyles.html?.plan?.outerContainer?.marginInlineStart).toBe('0.25rem')
    expect(compactMessageStyles.default?.plan?.bubble?.maxWidth).toBe('100%')
    expect(messageStyles.default?.ai?.bubble?.maxWidth).toBe('85%')
  })

  it('leaves the loading style unset', () => {
    expect(messageStyles.loading).toBeUndefined()
  })
})

describe('theme colours', () => {
  it('takes every colour from the design tokens rather than fixed values', () => {
    const serialised = JSON.stringify([chatStyle, inputAreaStyle, messageStyles])

    expect(serialised).not.toMatch(/#[0-9a-fA-F]{3,8}\b/)
    expect(serialised).toContain('var(--color-base-100)')
  })
})

describe('avatars', () => {
  it('shows an avatar only for the assistant and its thinking roles', () => {
    for (const role of ['ai', 'thinking', 'thought'] as const) {
      expect(avatars[role]).toHaveProperty('styles.avatar.width', '28px')
    }
  })

  it('hides the avatar for the user and every flat role', () => {
    for (const role of [
      'user',
      'activity',
      'banner',
      'guard',
      'plan',
      'failure',
      'meta',
      'files',
      'who',
    ] as const) {
      expect(avatars[role].styles.avatar).toEqual({ display: 'none' })
      expect(avatars[role].styles.container).toEqual({ display: 'none' })
    }
  })
})

describe('auxiliaryStyle', () => {
  it('is a stylesheet text that styles the tool icon class', () => {
    expect(typeof auxiliaryStyle).toBe('string')
    expect(auxiliaryStyle).toContain('jooby-tool-icon')
  })
})
