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

import { useApi, useApiDownload } from '../api/useApi'
import type {
  Diff,
  ImportPreview,
  Operation,
  OperationRequest,
  PackageChunk,
  Snapshot,
  SnapshotRequest,
  StoredPackage,
  Summary,
} from './types'

export const snapshotApi = {
  list: () => useApi<Snapshot[]>('/api/PreservationSnapshot', { query: { limit: 200 } }),

  take: (request: SnapshotRequest) =>
    useApi<Snapshot>('/api/PreservationSnapshot', { method: 'POST', body: request }),

  remove: (id: number) => useApi(`/api/PreservationSnapshot/${id}`, { method: 'DELETE' }),

  restore: (id: number) =>
    useApi<Snapshot>(`/api/PreservationSnapshot/${id}/Import`, { method: 'POST' }),

  previewRestore: (id: number) =>
    useApi<ImportPreview>(`/api/PreservationSnapshot/${id}/ImportPreview`, { method: 'POST' }),

  diff: (leftSnapshotId: number | null, rightSnapshotId: number | null) =>
    useApi<Diff>('/api/PreservationSnapshot/Diff', {
      method: 'POST',
      body: { leftSnapshotId, rightSnapshotId },
    }),

  body: (id: number) => useApiDownload(`/api/PreservationSnapshot/${id}/Body`, { method: 'GET' }),
}

export const preservationApi = {
  summary: () => useApi<Summary>('/api/Preservation/Summary'),

  createPackage: (fileName: string, sizeBytes: number, signal?: AbortSignal) =>
    useApi<StoredPackage>('/api/PreservationPackage', {
      method: 'POST',
      body: { fileName, sizeBytes },
      signal,
    }),

  sendChunk: (
    guid: string,
    sequence: number,
    content: Uint8Array,
    sha256: string,
    signal?: AbortSignal,
  ) =>
    useApi<StoredPackage>(`/api/PreservationPackage/${guid}/Chunk`, {
      method: 'PUT',
      body: { sequence, content, sha256 },
      signal,
    }),

  completePackage: (guid: string, signal?: AbortSignal) =>
    useApi<StoredPackage>(`/api/PreservationPackage/${guid}/Complete`, { method: 'POST', signal }),

  storedPackage: (guid: string, signal?: AbortSignal) =>
    useApi<StoredPackage>(`/api/PreservationPackage/${guid}`, { signal }),

  readChunk: (guid: string, sequence: number, signal?: AbortSignal) =>
    useApi<PackageChunk>(`/api/PreservationPackage/${guid}/Chunk/${sequence}`, { signal }),

  deletePackage: (guid: string) => useApi(`/api/PreservationPackage/${guid}`, { method: 'DELETE' }),

  startOperation: (request: OperationRequest) =>
    useApi<Operation>('/api/PreservationOperation', { method: 'POST', body: request }),

  operation: (guid: string, waitSeconds: number, signal?: AbortSignal) =>
    useApi<Operation>(`/api/PreservationOperation/${guid}`, { query: { waitSeconds }, signal }),

  operations: () => useApi<Operation[]>('/api/PreservationOperation'),

  cancelOperation: (guid: string) =>
    useApi<Operation>(`/api/PreservationOperation/${guid}/Cancel`, { method: 'POST' }),
}
