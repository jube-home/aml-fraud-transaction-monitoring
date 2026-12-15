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

import { ApiError, type ApiDownload } from '../api/useApi'
import { preservationApi } from './api'
import { operationKind, operationStatus, type Operation, type StoredPackage } from './types'

export const pieceAttempts = 4
export const followWaitSeconds = 20

export interface TransferOptions {
  signal?: AbortSignal
  progress?: (fraction: number) => void
  pause?: (milliseconds: number) => Promise<void>
}

const wait = (milliseconds: number) =>
  new Promise<void>((resolve) => setTimeout(resolve, milliseconds))

export function isFinal(statusId: number): boolean {
  return statusId !== operationStatus.pending && statusId !== operationStatus.running
}

export function worthRetrying(error: unknown): boolean {
  if (!(error instanceof ApiError)) return false

  if (error.kind === 'network' || error.kind === 'platformHold' || error.kind === 'server')
    return error.status !== 413

  const body = error.body as { codes?: unknown } | unknown[] | undefined
  const codes = Array.isArray(body) ? body[2] : body?.codes

  return error.status === 409 && Array.isArray(codes) && codes[0] === 'ChunkHash'
}

async function persist<T>(send: () => Promise<T>, options: TransferOptions): Promise<T> {
  const pause = options.pause ?? wait

  for (let attempt = 1; ; attempt += 1) {
    options.signal?.throwIfAborted()

    try {
      return await send()
    } catch (error) {
      if (attempt >= pieceAttempts || !worthRetrying(error)) throw error

      await pause(1000 * 2 ** (attempt - 1))
    }
  }
}

export async function sha256Of(content: ArrayBuffer): Promise<string> {
  const digest = await crypto.subtle.digest('SHA-256', content)

  return Array.from(new Uint8Array(digest), (value) => value.toString(16).padStart(2, '0')).join('')
}

export async function uploadPackage(
  file: Blob & { name: string },
  options: TransferOptions = {},
  created?: (stored: StoredPackage) => void,
): Promise<string> {
  const stored = await preservationApi.createPackage(file.name, file.size, options.signal)

  created?.(stored)

  for (let sequence = 0; sequence < stored.chunkCount; sequence += 1) {
    const offset = sequence * stored.chunkBytes
    const buffer = await file.slice(offset, offset + stored.chunkBytes).arrayBuffer()
    const sha256 = await sha256Of(buffer)

    const state = await persist(
      () =>
        preservationApi.sendChunk(
          stored.guid,
          sequence,
          new Uint8Array(buffer),
          sha256,
          options.signal,
        ),
      options,
    )

    options.progress?.(state.receivedBytes / stored.sizeBytes)
  }

  await persist(() => preservationApi.completePackage(stored.guid, options.signal), options)

  return stored.guid
}

export async function followOperation(
  started: Operation,
  options: TransferOptions & { changed?: (operation: Operation) => void } = {},
): Promise<Operation> {
  let current = started

  while (!isFinal(current.statusId)) {
    options.changed?.(current)
    current = await persist(
      () => preservationApi.operation(current.guid, followWaitSeconds, options.signal),
      options,
    )
  }

  options.changed?.(current)

  return current
}

export function bytesOf(content: Uint8Array | string): Uint8Array<ArrayBuffer> {
  if (typeof content !== 'string') return new Uint8Array(content)

  const text = atob(content)
  const bytes = new Uint8Array(text.length)

  for (let index = 0; index < text.length; index += 1) bytes[index] = text.charCodeAt(index)

  return bytes
}

export async function downloadPackage(
  guid: string,
  options: TransferOptions = {},
): Promise<ApiDownload> {
  const stored = await persist(() => preservationApi.storedPackage(guid, options.signal), options)
  const parts: Blob[] = []

  for (let sequence = 0; sequence < stored.chunkCount; sequence += 1) {
    const chunk = await persist(
      () => preservationApi.readChunk(guid, sequence, options.signal),
      options,
    )

    parts.push(new Blob([bytesOf(chunk.content)]))
    options.progress?.((sequence + 1) / stored.chunkCount)
  }

  return {
    blob: new Blob(parts, { type: 'application/octet-stream' }),
    disposition: `attachment; filename="${stored.fileName ?? 'export.jemp'}"`,
  }
}

export function resumable(
  operations: Operation[] | undefined,
  userName: string | undefined,
  kinds: number[],
): Operation | undefined {
  return operations?.find(
    (operation) =>
      !isFinal(operation.statusId) &&
      operation.createdUser === userName &&
      kinds.includes(operation.preservationOperationKindId),
  )
}

export const importKinds: number[] = [operationKind.importPreview, operationKind.import]
export const exportKinds: number[] = [operationKind.export]
