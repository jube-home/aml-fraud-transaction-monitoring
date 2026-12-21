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

const fetchFile = vi.hoisted(() => vi.fn())

vi.mock('../fileApi', () => ({ fileApi: { fetch: fetchFile } }))

import { mountWith, type Harness } from '../../checklist/__tests__/support'
import CaseNoteFiles from '../CaseNoteFiles.vue'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  fetchFile.mockReset()
})

const mount = async (contentType: string) => {
  harness = await mountWith(CaseNoteFiles, {
    files: [
      {
        id: 70,
        name: 'evidence',
        size: 10,
        contentType,
        createdUser: 'sam',
        createdDate: '2026-11-01T00:00:00Z',
      },
    ],
  })
}

const view = async () => {
  harness!.byTestId('case-note-file-view')!.click()
  await harness!.settle()
}

describe('CaseNoteFiles', () => {
  it('fetches once, shows the file and closes on a second click', async () => {
    fetchFile.mockResolvedValue({
      blob: new Blob(['hello'], { type: 'text/plain' }),
      disposition: null,
    })
    await mount('text/plain')
    await view()

    expect(harness!.byTestId('case-file-preview')!.textContent).toContain('hello')

    await view()

    expect(harness!.byTestId('case-file-preview')).toBeNull()
    expect(fetchFile).toHaveBeenCalledTimes(1)
  })

  it('trusts the response type, not the listed one', async () => {
    fetchFile.mockResolvedValue({
      blob: new Blob(['<html>'], { type: 'application/octet-stream' }),
      disposition: null,
    })
    await mount('image/png')
    await view()

    expect(harness!.byTestId('case-note-file-refused')).not.toBeNull()
    expect(harness!.root.querySelector('img, iframe')).toBeNull()
    expect(harness!.byTestId('case-note-file-download')).not.toBeNull()
  })

  it('offers no view of a type it would not show', async () => {
    await mount('text/html')

    expect(harness!.byTestId('case-note-file-view')).toBeNull()
    expect(harness!.byTestId('case-note-file-download')).not.toBeNull()
  })
})
