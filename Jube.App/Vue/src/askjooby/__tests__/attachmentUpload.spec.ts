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
import { joobyApi } from '../api'
import { useApi } from '../../api/useApi'

vi.mock('../../api/useApi', () => ({ useApi: vi.fn(), useApiStream: vi.fn() }))

describe('joobyApi.upload', () => {
  it('carries the file as bytes in a serialised body and never as a form', async () => {
    await joobyApi.upload(7, new File(['abc'], 'a.txt', { type: 'text/plain' }))

    const [path, options] = vi.mocked(useApi).mock.calls[0]!

    expect(path).toBe('/api/AskJoobyConversation/7/Files')
    expect(options).not.toHaveProperty('formData')
    expect(options?.method).toBe('POST')
    expect(options?.body).toEqual({
      fileName: 'a.txt',
      contentType: 'text/plain',
      content: new Uint8Array([97, 98, 99]),
    })
  })
})
