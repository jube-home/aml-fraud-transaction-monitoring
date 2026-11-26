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
import { scrollToSection } from '../scroll'

let target: HTMLElement
let scrollIntoView: ReturnType<typeof vi.fn>

function reduceMotion(reduced: boolean): void {
  vi.stubGlobal(
    'matchMedia',
    vi.fn(() => ({ matches: reduced })),
  )
}

beforeEach(() => {
  vi.useFakeTimers()
  scrollIntoView = vi.fn()
  target = document.createElement('section')
  target.id = 'target'
  target.scrollIntoView = scrollIntoView as never
  document.body.append(target)
  reduceMotion(false)
})

afterEach(() => {
  target.remove()
  vi.useRealTimers()
  vi.unstubAllGlobals()
})

describe('scrollToSection', () => {
  it('scrolls smoothly to the top of the section straight away', () => {
    scrollToSection('target')

    expect(scrollIntoView).toHaveBeenCalledTimes(1)
    expect(scrollIntoView).toHaveBeenCalledWith({ behavior: 'smooth', block: 'start' })
  })

  it('jumps instead of animating when the viewer prefers reduced motion', () => {
    reduceMotion(true)

    scrollToSection('target')

    expect(scrollIntoView).toHaveBeenCalledWith({ behavior: 'auto', block: 'start' })
  })

  it('realigns three more times as the page settles', () => {
    scrollToSection('target')
    vi.advanceTimersByTime(2000)

    expect(scrollIntoView).toHaveBeenCalledTimes(4)
    expect(scrollIntoView).toHaveBeenLastCalledWith({ behavior: 'auto', block: 'start' })
  })

  it.each(['wheel', 'touchstart', 'keydown', 'pointerdown'])(
    'stops realigning once the viewer interrupts with %s',
    (name) => {
      scrollToSection('target')
      window.dispatchEvent(new Event(name))
      vi.advanceTimersByTime(2000)

      expect(scrollIntoView).toHaveBeenCalledTimes(1)
    },
  )

  it('does nothing and does not throw when the section is absent', () => {
    expect(() => {
      scrollToSection('missing')
      vi.advanceTimersByTime(2000)
    }).not.toThrow()
    expect(scrollIntoView).not.toHaveBeenCalled()
  })

  it('removes its listeners after the last realignment', () => {
    const remove = vi.spyOn(window, 'removeEventListener')

    scrollToSection('target')
    vi.advanceTimersByTime(2000)

    expect(remove.mock.calls.map((call) => call[0])).toEqual(
      expect.arrayContaining(['wheel', 'touchstart', 'keydown', 'pointerdown']),
    )
  })
})
