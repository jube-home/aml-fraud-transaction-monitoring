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
import { fixedType, previewable, previewByteLimit, previewKind } from '../filePreview'

describe('previewKind', () => {
  it.each([
    ['image/png', 'image'],
    ['image/jpeg', 'image'],
    ['image/gif', 'image'],
    ['image/webp', 'image'],
    ['text/plain', 'text'],
    ['application/pdf', 'pdf'],
    ['TEXT/Plain; charset=utf-8', 'text'],
    ['text/html', 'none'],
    ['image/svg+xml', 'none'],
    ['application/xhtml+xml', 'none'],
    ['application/octet-stream', 'none'],
    ['', 'none'],
  ])('shows %s as %s', (type, kind) => {
    expect(previewKind(type)).toBe(kind)
  })

  it('gives one canonical type and never an unknown one', () => {
    expect(fixedType('Image/PNG; x=1')).toBe('image/png')
    expect(fixedType('text/html')).toBe('application/octet-stream')
  })

  it('does not preview an image or PDF over the cap', () => {
    expect(previewable('image/png', previewByteLimit + 1)).toBe(false)
    expect(previewable('text/plain', previewByteLimit + 1)).toBe(true)
    expect(previewable('text/html', 1)).toBe(false)
  })
})
