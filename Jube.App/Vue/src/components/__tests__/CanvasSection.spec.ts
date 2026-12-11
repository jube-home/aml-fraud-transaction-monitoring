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
import CanvasSectionHost from './CanvasSectionHost.vue'

let harness: Harness | undefined
let observed:
  { callback: IntersectionObserverCallback; disconnect: ReturnType<typeof vi.fn> } | undefined

beforeEach(() => {
  observed = undefined
})

afterEach(() => {
  harness?.unmount()
  vi.unstubAllGlobals()
})

function stubObserver(): void {
  class FakeObserver {
    disconnect = vi.fn()

    constructor(callback: IntersectionObserverCallback) {
      observed = { callback, disconnect: this.disconnect }
    }

    observe = vi.fn()
  }

  vi.stubGlobal('IntersectionObserver', FakeObserver)
}

describe('CanvasSection', () => {
  it('is a labelled section with the title, hint and body when open', async () => {
    harness = await mountWith(CanvasSectionHost, {
      id: 'limits',
      title: 'Limits',
      hint: 'Per hour',
    })

    const section = harness.byTestId('canvas-limits')!

    expect(section.id).toBe('limits')
    expect(section.getAttribute('aria-labelledby')).toBe('limits-title')
    expect(section.querySelector('#limits-title')?.textContent).toBe('Limits')
    expect(section.textContent).toContain('Per hour')
    expect(harness.byTestId('section-body')).not.toBeNull()
  })

  it('keeps the hint clear of the help button only when there is help', async () => {
    harness = await mountWith(CanvasSectionHost, { id: 'limits', title: 'Limits' })

    expect(harness.byTestId('canvas-limits')?.querySelector('summary.pe-20')).toBeNull()

    harness.unmount()
    harness = await mountWith(CanvasSectionHost, { id: 'limits', title: 'Limits', help: 'Why' })

    expect(harness.byTestId('canvas-limits')?.querySelector('summary.pe-20')).not.toBeNull()
  })

  it('shows a placeholder instead of the body while closed', async () => {
    harness = await mountWith(CanvasSectionHost, { id: 'limits', title: 'Limits', open: false })

    expect(harness.byTestId('section-body')).toBeNull()
    expect(harness.byTestId('canvas-limits')?.querySelector('.skeleton')).not.toBeNull()
    expect(harness.byTestId('canvas-limits')?.querySelector('details')?.hasAttribute('open')).toBe(
      false,
    )
  })

  it('reflects the open prop on its details element', async () => {
    harness = await mountWith(CanvasSectionHost, { id: 'limits', title: 'Limits', open: true })

    expect(harness.byTestId('canvas-limits')?.querySelector('details')?.hasAttribute('open')).toBe(
      true,
    )
  })

  it('emits update:open when the user opens a closed section', async () => {
    harness = await mountWith(CanvasSectionHost, { id: 'limits', title: 'Limits', open: false }, [
      'update:open',
    ])

    const details = harness.byTestId('canvas-limits')!.querySelector('details')!

    details.open = true
    details.dispatchEvent(new Event('toggle'))

    expect(harness.mounted.emitted['update:open']).toEqual([[true]])
  })

  it('does not emit when the toggle matches what the parent already says', async () => {
    harness = await mountWith(CanvasSectionHost, { id: 'limits', title: 'Limits', open: true }, [
      'update:open',
    ])

    harness.byTestId('canvas-limits')!.querySelector('details')!.dispatchEvent(new Event('toggle'))

    expect(harness.mounted.emitted['update:open']).toBeUndefined()
  })

  it('offers help only when help text is given', async () => {
    harness = await mountWith(CanvasSectionHost, { id: 'limits', title: 'Limits' })
    expect(harness.byTestId('field-help')).toBeNull()
    harness.unmount()

    harness = await mountWith(CanvasSectionHost, {
      id: 'limits',
      title: 'Limits',
      help: 'How limits work',
    })
    expect(harness.byTestId('field-help-text')?.textContent).toContain('How limits work')
  })

  it('holds back the body until the section is near the viewport', async () => {
    stubObserver()

    harness = await mountWith(CanvasSectionHost, { id: 'limits', title: 'Limits' })

    expect(harness.byTestId('section-body')).toBeNull()

    observed!.callback(
      [{ isIntersecting: false }] as IntersectionObserverEntry[],
      {} as IntersectionObserver,
    )
    await harness.settle()
    expect(harness.byTestId('section-body')).toBeNull()

    observed!.callback(
      [{ isIntersecting: true }] as IntersectionObserverEntry[],
      {} as IntersectionObserver,
    )
    await harness.settle()

    expect(harness.byTestId('section-body')).not.toBeNull()
    expect(observed!.disconnect).toHaveBeenCalled()
  })

  it('stops observing when it is removed', async () => {
    stubObserver()

    harness = await mountWith(CanvasSectionHost, { id: 'limits', title: 'Limits' })
    harness.unmount()
    harness = undefined

    expect(observed!.disconnect).toHaveBeenCalled()
  })
})
