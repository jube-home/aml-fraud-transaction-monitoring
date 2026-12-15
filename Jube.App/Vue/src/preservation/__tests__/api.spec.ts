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
import { decode } from '@msgpack/msgpack'
import { beforeEach, describe, expect, it, vi } from 'vitest'

interface Sent {
  method?: string
  query?: unknown
  formData?: unknown
  body: { content: Uint8Array; sha256: string; sequence: number }
}

const useApi = vi.hoisted(() => vi.fn<(url: string, options: Sent) => Promise<unknown>>())

vi.mock('../../api/useApi', async (original) => ({
  ...(await original<typeof import('../../api/useApi')>()),
  useApi,
  useApiDownload: vi.fn<() => void>(),
}))

import { ApiError } from '../../api/useApi'
import { encodeWire, resetWire, setWireSchema } from '../../api/wire'
import {
  downloadPackage,
  followOperation,
  pieceAttempts,
  resumable,
  sha256Of,
  uploadPackage,
} from '../transfer'
import type { Operation, StoredPackage } from '../types'

beforeEach(() => {
  useApi.mockReset()
  useApi.mockResolvedValue({})
  resetWire()
})

const stored = (overrides: Partial<StoredPackage> = {}): StoredPackage => ({
  guid: 'p1',
  statusId: 1,
  fileName: 'abc.jemp',
  sizeBytes: 5,
  receivedBytes: 0,
  chunkBytes: 2,
  chunkCount: 3,
  receivedChunks: 0,
  ...overrides,
})

const operation = (overrides: Partial<Operation> = {}): Operation => ({
  guid: 'o1',
  preservationOperationKindId: 2,
  statusId: 1,
  packageGuid: 'p1',
  createdUser: 'alex',
  errorMessage: null,
  refusal: null,
  preview: null,
  import: null,
  exportWarnings: [],
  cancelRequested: false,
  ...overrides,
})

const source = () => {
  const blob = new Blob([new Uint8Array([1, 2, 3, 4, 250])])
  const whole = vi.fn<() => Promise<ArrayBuffer>>()

  return {
    whole,
    file: Object.assign(blob, { name: 'abc.jemp', arrayBuffer: whole }),
  }
}

const pause = () => Promise.resolve()

const pieces = () => useApi.mock.calls.filter(([url]) => String(url).endsWith('/Chunk'))

describe('uploading a package in pieces', () => {
  it('sends each piece with its hash in a serialised body and never reads the whole file', async () => {
    useApi.mockImplementation((url: string) =>
      Promise.resolve(url === '/api/PreservationPackage' ? stored() : stored({ receivedBytes: 5 })),
    )
    const { file, whole } = source()
    const progress = vi.fn<(fraction: number) => void>()

    expect(await uploadPackage(file, { progress })).toBe('p1')

    expect(whole).not.toHaveBeenCalled()
    expect(useApi.mock.calls[0]![1].body).toEqual({ fileName: 'abc.jemp', sizeBytes: 5 })
    expect(pieces().map(([, options]) => [...options.body.content])).toEqual([
      [1, 2],
      [3, 4],
      [250],
    ])
    expect(pieces()[0]![1].body.sha256).toBe(await sha256Of(new Uint8Array([1, 2]).buffer))
    expect(pieces().every(([, o]) => o.method === 'PUT' && !o.formData && !o.query)).toBe(true)
    expect(useApi.mock.calls.at(-1)![0]).toBe('/api/PreservationPackage/p1/Complete')
    expect(progress).toHaveBeenLastCalledWith(1)
  })

  it('sends the same piece again after a dropped connection or a platform hold', async () => {
    let failures = 2

    useApi.mockImplementation((url: string) => {
      if (url.endsWith('/Chunk') && failures > 0) {
        failures -= 1

        return Promise.reject(new ApiError(failures === 1 ? 0 : 503, undefined, true))
      }

      return Promise.resolve(stored({ chunkCount: 1, sizeBytes: 2 }))
    })

    await uploadPackage(source().file, { pause })

    expect(pieces().map(([, options]) => options.body.sequence)).toEqual([0, 0, 0])
  })

  it('gives up after the last attempt and does not retry a refusal', async () => {
    useApi.mockImplementation((url: string) =>
      url.endsWith('/Chunk')
        ? Promise.reject(new ApiError(0, undefined))
        : Promise.resolve(stored()),
    )

    await expect(uploadPackage(source().file, { pause })).rejects.toThrow('HTTP 0')
    expect(pieces()).toHaveLength(pieceAttempts)

    useApi.mockClear()
    useApi.mockImplementation((url: string) =>
      url.endsWith('/Chunk')
        ? Promise.reject(new ApiError(413, undefined))
        : Promise.resolve(stored()),
    )

    await expect(uploadPackage(source().file, { pause })).rejects.toThrow('HTTP 413')
    expect(pieces()).toHaveLength(1)
  })

  it('stops between pieces when it is cancelled', async () => {
    const controller = new AbortController()

    useApi.mockImplementation((url: string) => {
      if (url.endsWith('/Chunk')) controller.abort()

      return Promise.resolve(stored())
    })

    await expect(uploadPackage(source().file, { signal: controller.signal })).rejects.toMatchObject(
      {
        name: 'AbortError',
      },
    )
    expect(pieces()).toHaveLength(1)
  })
})

describe('following and downloading', () => {
  it('waits on the operation, never longer than twenty seconds, until it has ended', async () => {
    useApi
      .mockResolvedValueOnce(operation({ statusId: 2 }))
      .mockResolvedValueOnce(operation({ statusId: 3 }))
    const seen: number[] = []

    const done = await followOperation(operation(), {
      changed: (current) => seen.push(current.statusId),
    })

    expect(done.statusId).toBe(3)
    expect(seen).toEqual([1, 2, 3])
    expect(useApi.mock.calls[0]![1].query).toEqual({ waitSeconds: 20 })
  })

  it('joins the pieces in order into one file named for the package', async () => {
    useApi.mockImplementation((url: string) =>
      Promise.resolve(
        url.endsWith('/Chunk/0')
          ? { content: new Uint8Array([1, 2]) }
          : url.endsWith('/Chunk/1')
            ? { content: btoa(String.fromCharCode(3)) }
            : stored({ chunkCount: 2 }),
      ),
    )

    const { blob, disposition } = await downloadPackage('p1')

    expect(blob.size).toBe(3)
    expect(disposition).toBe('attachment; filename="abc.jemp"')
  })

  it('finds this user own unfinished operation again', () => {
    const list = [
      operation({ guid: 'done', statusId: 3 }),
      operation({ guid: 'theirs', createdUser: 'sam' }),
      operation({ guid: 'export', preservationOperationKindId: 3 }),
      operation({ guid: 'mine' }),
    ]

    expect(resumable(list, 'alex', [1, 2])?.guid).toBe('mine')
    expect(resumable(list, 'alex', [3])?.guid).toBe('export')
    expect(resumable(undefined, 'alex', [1])).toBeUndefined()
  })
})

describe('a bytes member on the wire', () => {
  it('encodes as a MessagePack binary value that decodes to the same bytes', () => {
    setWireSchema({
      hash: 'b',
      types: {
        'Jube.Package': {
          fields: [
            { index: 0, name: 'password', type: 'string' },
            { index: 1, name: 'package', type: 'bytes' },
          ],
        },
      },
      routes: [],
    })

    const bytes = new Uint8Array([0, 1, 2, 3, 255])
    const packed = encodeWire('Jube.Package', { password: 'p', package: bytes })
    const decoded = decode(packed) as [string, Uint8Array]

    expect(decoded[0]).toBe('p')
    expect(decoded[1]).toBeInstanceOf(Uint8Array)
    expect([...decoded[1]]).toEqual([0, 1, 2, 3, 255])
  })

  it('encodes an absent bytes member as nil', () => {
    setWireSchema({
      hash: 'b',
      types: { 'Jube.Package': { fields: [{ index: 0, name: 'package', type: 'bytes' }] } },
      routes: [],
    })

    expect(decode(encodeWire('Jube.Package', {}))).toEqual([null])
  })
})
