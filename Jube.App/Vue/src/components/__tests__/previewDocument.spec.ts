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
import { adoptHostStyles, previewBody, previewDocument } from '../previewDocument'

const hostile = [
  '<p onclick="x()">a</p>',
  '<script>alert(1)</' + 'script>',
  '<iframe src="//e"></iframe>',
  '<a href="javascript:x">l</a>',
  '<img src="https://e/x.png">',
  '<input type="file" name="f">',
].join('')

const look = { theme: 'night', dir: 'rtl', lang: 'ar' }

describe('preview body', () => {
  it('drops everything outside the case page vocabulary', () => {
    const holder = new DOMParser().parseFromString(previewBody(hostile), 'text/html').body

    expect(holder.querySelector('script, iframe, img, a')).toBeNull()
    expect(
      [...holder.querySelectorAll('*')].flatMap((element) =>
        [...element.attributes].filter((attribute) => attribute.name.startsWith('on')),
      ),
    ).toEqual([])
    expect(holder.innerHTML).not.toContain('javascript:')
    expect(holder.querySelector('input')!.getAttribute('type')).toBe('text')
  })

  it('keeps a token as the text it was written as', () => {
    expect(previewBody('<p>[@ Payload.Amount @]</p>')).toContain('[@ Payload.Amount @]')
  })
})

describe('preview document', () => {
  it('carries its own content security policy, the theme and the direction', () => {
    const framed = previewDocument('<p>a</p>', look)

    expect(framed).toContain(
      `<meta http-equiv="Content-Security-Policy" content="default-src 'none'; img-src data:">`,
    )
    expect(framed).toContain('<html data-theme="night" dir="rtl" lang="ar">')
  })

  it('carries no style element and no style attribute, so no inline style is needed', () => {
    const framed = previewDocument('<p style="color:red" class="text-sm">a</p>', look)

    expect(framed).not.toMatch(/<style|\sstyle=|unsafe-inline/)
  })
})

describe('host styles', () => {
  it('adopts the host styles into the frame as a constructed stylesheet', () => {
    const frame = document.createElement('iframe')
    document.body.append(frame)

    adoptHostStyles(frame)

    expect(frame.contentDocument!.adoptedStyleSheets).toHaveLength(1)
    expect(frame.contentDocument!.querySelector('style')).toBeNull()
    frame.remove()
  })
})
