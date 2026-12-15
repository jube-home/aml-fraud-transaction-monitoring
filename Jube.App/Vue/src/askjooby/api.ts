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

import { useApi, useApiStream } from '../api/useApi'
import { readStreamItems } from './stream'
import type { ConversationRow } from './conversationSearchApi'
import type { StartupStats } from './offlineWelcome'
import type {
  ConversationPage,
  ConversationSummary,
  PendingApprovalEntry,
  StreamItem,
  TranscriptEntry,
  UploadedFile,
} from './types'

const base = '/api/AskJoobyConversation'

export const conversationPageSize = 50

export interface StopResult {
  rootRunId: number
  outcome: 'Accepted' | 'Forced' | 'AlreadyFinished'
  state: string
  stopReason: string | null
}

export const joobyApi = {
  list: (search: string, cursor?: string) =>
    useApi<ConversationPage>(base, {
      query: { search, take: conversationPageSize, cursor: cursor || undefined },
    }),
  create: () => useApi<ConversationSummary>(base, { method: 'POST' }),
  remove: (id: number) => useApi(`${base}/${id}`, { method: 'DELETE' }),
  messages: (id: number) => useApi<TranscriptEntry[]>(`${base}/${id}/Messages`),
  summary: (id: number) => useApi<ConversationRow>(`${base}/${id}/Summary`),
  startupStats: () => useApi<StartupStats>(`${base}/StartupStats`),
  stop: (id: number) => useApi<StopResult>(`${base}/${id}/Stop`, { method: 'POST' }),
  guidance: (id: number, guidance: string) =>
    useApi(`${base}/${id}/Guidance`, { method: 'POST', body: { guidance } }),
  feedback: (conversationId: number, messageId: number, isPositive: boolean) =>
    useApi<string>(`${base}/${conversationId}/Messages/${messageId}/Feedback`, {
      method: 'POST',
      body: { isPositive },
    }),
  flag: (conversationId: number, messageId: number) =>
    useApi<string>(`${base}/${conversationId}/Messages/${messageId}/Flag`, { method: 'POST' }),
  approvals: (conversationId: number) =>
    useApi<PendingApprovalEntry[]>(`${base}/${conversationId}/Approvals`),
  decideApproval: (conversationId: number, approvalId: string, approve: boolean) =>
    useApi(`${base}/${conversationId}/Approvals/${approvalId}`, {
      method: 'POST',
      body: { approve },
    }),
  upload: async (conversationId: number, file: File) =>
    useApi<UploadedFile>(`${base}/${conversationId}/Files`, {
      method: 'POST',
      body: {
        fileName: file.name,
        contentType: file.type,
        content: new Uint8Array(await file.arrayBuffer()),
      },
    }),
  removeFile: (fileId: number) => useApi(`${base}/Files/${fileId}`, { method: 'DELETE' }),
  fileText: (fileId: number) => useApi<string>(`${base}/Files/${fileId}`),
  fileUrl: (fileId: number) => `${base}/Files/${fileId}`,
  transcriptUrl: (id: number) => `${base}/${id}/Transcript`,
  auditUrl: (id: number) => `${base}/${id}/Audit`,
  stream(
    path: 'Start' | 'SendMessage',
    conversationId: number,
    body: unknown,
    signal: AbortSignal,
  ): Promise<AsyncGenerator<StreamItem>> {
    return useApiStream(`${base}/${conversationId}/${path}`, { body, signal }).then(readStreamItems)
  },
}

export type JoobyApi = typeof joobyApi
