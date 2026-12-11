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
import { mountWith, type Harness } from '../../checklist/__tests__/support'
import CaseFilePreview from '../CaseFilePreview.vue'

let harness: Harness | undefined
const created = vi.fn<(blob: Blob) => string>(() => 'blob:preview')
const revoked = vi.fn()

beforeEach(() => {
  created.mockClear()
  revoked.mockClear()
  URL.createObjectURL = created as typeof URL.createObjectURL
  URL.revokeObjectURL = revoked
})

afterEach(() => harness?.unmount())

const mount = async (content: string, type: string) => {
  harness = await mountWith(CaseFilePreview, {
    blob: new Blob([content], { type }),
    name: 'evidence',
  })
  await harness.settle()

  return harness.root
}

describe('CaseFilePreview', () => {
  it('shows an image in img and revokes its address', async () => {
    const root = await mount('x', 'image/png; q=1')

    expect(root.querySelector('img')!.getAttribute('alt')).toBe('evidence')
    expect(root.querySelector('iframe')).toBeNull()
    expect(created.mock.calls[0]![0].type).toBe('image/png')

    harness!.unmount()
    harness = undefined

    expect(revoked).toHaveBeenCalledWith('blob:preview')
  })

  it('shows markup in a text file as characters', async () => {
    const root = await mount('<script>alert(1)</script>', 'text/plain')

    expect(root.querySelector('pre')!.textContent).toBe('<script>alert(1)</script>')
    expect(root.querySelector('script')).toBeNull()
    expect(created).not.toHaveBeenCalled()
  })

  it('frames a PDF with an empty sandbox', async () => {
    const root = await mount('%PDF', 'application/pdf')

    expect(root.querySelector('iframe')!.getAttribute('sandbox')).toBe('')
  })

  it('draws nothing for any other type', async () => {
    const root = await mount('<svg/>', 'image/svg+xml')

    expect(root.querySelector('img, iframe, pre, svg')).toBeNull()
    expect(created).not.toHaveBeenCalled()
  })
})
