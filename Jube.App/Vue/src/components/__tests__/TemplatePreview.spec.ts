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
import { nextTick } from 'vue'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import TemplatePreview from '../TemplatePreview.vue'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  vi.useRealTimers()
})

const frame = () => harness!.byTestId('template-preview') as HTMLIFrameElement

describe('TemplatePreview', () => {
  it('draws the template in a frame that may not run script and has no address', async () => {
    harness = await mountWith(TemplatePreview, { html: '<p>first</p>', label: 'Preview' })

    expect(frame().getAttribute('sandbox')).toBe('allow-same-origin')
    expect(frame().getAttribute('srcdoc')).toContain('first')
    expect(frame().hasAttribute('src')).toBe(false)
    expect(frame().getAttribute('title')).toBe('Preview')
  })

  it('redraws once typing has paused', async () => {
    harness = await mountWith(TemplatePreview, { html: '<p>first</p>', label: 'Preview' })
    vi.useFakeTimers()
    harness.mounted.setProps({ html: '<p>second</p>' })
    await nextTick()

    expect(frame().getAttribute('srcdoc')).toContain('first')

    await vi.advanceTimersByTimeAsync(300)
    await nextTick()

    expect(frame().getAttribute('srcdoc')).toContain('second')
  })
})
