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
import { describe, expect, it, vi } from 'vitest'
import { gridLink, gridText } from '../gridLink'

function click(anchor: HTMLAnchorElement, init: MouseEventInit = {}): { prevented: boolean } {
  const event = new MouseEvent('click', { bubbles: true, cancelable: true, ...init })
  const seen = { prevented: false }

  anchor.addEventListener('click', (later) => {
    seen.prevented = later.defaultPrevented
    later.preventDefault()
  })
  anchor.dispatchEvent(event)

  return seen
}

describe('gridLink', () => {
  it('builds an anchor with the text, href, class and test id', () => {
    const anchor = gridLink({
      text: 'Open',
      href: '/x/1',
      className: 'link',
      testId: 'row-link',
      open: vi.fn(),
    })

    expect(anchor.textContent).toBe('Open')
    expect(anchor.getAttribute('href')).toBe('/x/1')
    expect(anchor.className).toBe('link')
    expect(anchor.dataset.testid).toBe('row-link')
  })

  it('leaves the test id off when none is given', () => {
    const anchor = gridLink({ text: 'Open', href: '/x/1', className: 'link', open: vi.fn() })

    expect(anchor.dataset.testid).toBeUndefined()
  })

  it('opens in the app and stops the browser following the link on a plain click', () => {
    const open = vi.fn()
    const event = click(gridLink({ text: 'Open', href: '/x/1', className: 'link', open }))

    expect(open).toHaveBeenCalledTimes(1)
    expect(event.prevented).toBe(true)
  })

  it.each([
    ['control', { ctrlKey: true }],
    ['meta', { metaKey: true }],
    ['shift', { shiftKey: true }],
    ['middle button', { button: 1 }],
  ])('leaves the browser to follow the link on a %s click', (_name, init) => {
    const open = vi.fn()
    const event = click(gridLink({ text: 'Open', href: '/x/1', className: 'link', open }), init)

    expect(open).not.toHaveBeenCalled()
    expect(event.prevented).toBe(false)
  })
})

describe('gridText', () => {
  it('builds a span with the text and no title by default', () => {
    const span = gridText('Hello')

    expect(span.tagName).toBe('SPAN')
    expect(span.textContent).toBe('Hello')
    expect(span.hasAttribute('title')).toBe(false)
  })

  it('sets the title when one is given', () => {
    expect(gridText('Hello', 'Longer').title).toBe('Longer')
  })
})
