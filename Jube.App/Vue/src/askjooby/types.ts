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

export interface Attachment {
  id: number
  name: string
  kind?: 'Text' | 'Pdf' | 'Image' | 'Export'
}

export interface PendingAttachment {
  key: string
  id?: number
  name: string
  uploading: boolean
  kind?: 'Text' | 'Pdf' | 'Image'
  previewUrl?: string
}

export interface ConversationSummary {
  id: number
  title: string | null
  createdDate: string
  updatedDate: string | null
}

export interface ConversationPage {
  rows: ConversationSummary[]
  hasMore: boolean
  nextCursor: string | null
}

export type ActivityKind =
  | 'Step'
  | 'Thought'
  | 'Thinking'
  | 'Delegation'
  | 'Handoff'
  | 'Validation'
  | 'Revision'
  | 'Guard'
  | 'Plan'
  | 'Error'

export type PlanStepStatus = 'pending' | 'in_progress' | 'done' | 'blocked' | 'skipped' | 'returned'

export interface PlanView {
  revision: number
  reason: string | null
  current: number | null
  replan: boolean
  auto: boolean
  changes: { number: number; from: PlanStepStatus; to: PlanStepStatus }[]
  steps: PlanStep[]
}

export interface PlanStep {
  number: number
  step: string
  status: PlanStepStatus
  specialist: string | null
  stable: string | null
  check: string | null
}

export interface MessageStats {
  inputTokens: number | null
  outputTokens: number | null
  durationMs: number | null
  cachedInputTokens: number | null
  joobrikCount: number | null
  distinctJoobrikCount: number | null
  totalCost: number | null
}

export type TranscriptEntry =
  | ({
      kind: 'Message'
      id: number
      role: 'User' | 'Assistant'
      text: string
      createdDate: string
      attachments: Attachment[] | null
    } & Partial<MessageStats>)
  | {
      kind: Exclude<ActivityKind, 'Error'>
      text: string
      detail: string | null
      iconId: number | null
      createdDate: string
    }

import type { TurnHealth } from './turnHealth'

export type StreamItem =
  | { kind: 'Title' }
  | {
      kind: 'Text'
      text?: string
      messageId?: number
      attachments?: Attachment[]
      replace?: boolean
    }
  | { kind: 'Thinking'; text?: string; agentLabel?: string }
  | { kind: 'Step'; text: string; detail?: string; iconId?: number; agentLabel?: string }
  | { kind: 'Thought'; text: string; agentLabel?: string }
  | { kind: 'Guard'; text: string; detail?: string }
  | { kind: 'Plan'; text: string; detail?: string }
  | {
      kind: 'Delegation' | 'Handoff' | 'Validation' | 'Revision'
      text: string
      detail?: string
      agentLabel?: string
    }
  | ({ kind: 'Stats' } & Partial<MessageStats>)
  | { kind: 'Suggestions'; suggestions: string[] }
  | { kind: 'Resume'; resumeFromRunId: number }
  | { kind: 'Health'; health: TurnHealth }
  | { kind: 'Clarification'; options: string[]; allowFreeText: boolean; exclusive?: boolean }
  | { kind: 'Approval'; approvalId: string; text: string; agentLabel?: string; detail?: string }
  | { kind: 'Error'; text: string }

export interface PendingApprovalEntry {
  id: string
  toolName: string
  argumentsJson: string
  summary: string
}

export interface PendingApproval {
  id: string
  tool: string
  summary: string
  detail: string
}

export interface UploadedFile {
  id: number
  name?: string
}
