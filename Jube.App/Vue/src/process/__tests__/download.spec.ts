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
import { definitionFileName, downloadText } from '../download'

describe('definitionFileName', () => {
  it('names a process definition as a bpmn file with its version', () => {
    expect(definitionFileName('onboard', 3, 1)).toBe('onboard-v3.bpmn')
  })

  it('names a decision definition as a dmn file with its version', () => {
    expect(definitionFileName('limits', 12, 2)).toBe('limits-v12.dmn')
  })
})

describe('downloadText', () => {
  beforeEach(() => {
    vi.useFakeTimers()
  })

  afterEach(() => {
    vi.useRealTimers()
    vi.restoreAllMocks()
  })

  it('clicks a temporary anchor carrying the file name and the object url, then removes it', () => {
    const create = vi.fn(() => 'blob:jube-1')
    const revoke = vi.fn()
    vi.stubGlobal('URL', Object.assign(URL, { createObjectURL: create, revokeObjectURL: revoke }))
    const clicked: { href: string; download: string; attached: boolean }[] = []
    vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (
      this: HTMLAnchorElement,
    ) {
      clicked.push({ href: this.href, download: this.download, attached: this.isConnected })
    })

    downloadText('onboard-v1.bpmn', '<xml/>')

    expect(clicked).toEqual([{ href: 'blob:jube-1', download: 'onboard-v1.bpmn', attached: true }])
    expect(document.querySelector('a[download]')).toBeNull()
    expect(create).toHaveBeenCalledTimes(1)
    expect((create.mock.calls[0] as unknown as [Blob])[0].type).toBe('application/xml')
  })

  it('revokes the object url a second later and not before', () => {
    const revoke = vi.fn()
    vi.stubGlobal(
      'URL',
      Object.assign(URL, { createObjectURL: () => 'blob:jube-2', revokeObjectURL: revoke }),
    )
    vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {})

    downloadText('a.txt', 'x', 'text/plain')

    expect(revoke).not.toHaveBeenCalled()
    vi.advanceTimersByTime(1000)
    expect(revoke).toHaveBeenCalledWith('blob:jube-2')
  })
})
