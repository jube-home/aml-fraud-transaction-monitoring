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

import { useApi } from '../api/useApi'

export const authorPermission = 81
export const approvePermission = 44
export const maximumReason = 1000
export const maximumRequiredPermissions = 10

export const statusDraft = 1
export const statusPending = 2
export const statusApproved = 3
export const statusRejected = 4
export const statusRetired = 5
export const statusSuperseded = 6

export interface GuardFinding {
  code: string
  message: string
  line: number | null
  column: number | null
  isWarning?: boolean
}

export interface ProcessDefinition {
  id: number
  definitionKey: string
  kind: number
  name: string
  latestVersionNumber: number
  latestStatus: number
  approvedVersionNumber: number | null
  createdUser: string | null
  createdDate: string | null
  processTypeId?: number | null
}

export interface ProcessVersion {
  id: number
  processDefinitionId: number
  definitionKey: string
  kind: number
  versionNumber: number
  status: number
  contentHash: string
  guardVersion: number
  historyTimeToLiveDays: number | null
  topics: string[]
  calledDefinitionKeys: string[]
  decisionKeys: string[]
  runAsUser: string | null
  requiredPermissions: number[]
  submittedUser: string | null
  submittedDate: string | null
  decidedUser: string | null
  decidedDate: string | null
  decisionReason: string | null
  deploymentId: string | null
  engineDefinitionId: string | null
  deployedDate: string | null
  createdUser: string | null
  createdDate: string | null
  content: string | null
}

export interface UploadResult {
  accepted: boolean
  version: ProcessVersion | null
  findings: GuardFinding[]
}

export interface SubmitRequest {
  runAsUser: string | null
  requiredPermissions: number[]
}

export type VersionAction = 'submit' | 'retract' | 'approve' | 'reject'

export interface Caller {
  userName: string
  permissions: number[]
}

const base = '/api/ProcessDefinition'

export interface ProcessCaseForm {
  formGuid: string
  name: string
  workflowName: string
  fields: string[]
}

export const processKey = ['service', 'ProcessDefinition'] as const
export const processCaseFormsKey = [...processKey, 'caseForms'] as const
export const processListKey = [...processKey, 'list'] as const
export const processVersionsKey = (definitionId: number) =>
  [...processKey, 'versions', definitionId] as const
export const processVersionKey = (versionId: number) =>
  [...processKey, 'version', versionId] as const

export const processApi = {
  list: () => useApi<ProcessDefinition[]>(base),
  versions: (definitionId: number) => useApi<ProcessVersion[]>(`${base}/${definitionId}/Versions`),
  version: (versionId: number) => useApi<ProcessVersion>(`${base}/Version/${versionId}`),
  upload: (kind: number, name: string, content: string, processTypeId?: number | null) =>
    useApi<UploadResult>(`${base}/Upload`, {
      method: 'POST',
      body: { kind, name, content, processTypeId: processTypeId ?? null },
    }),
  submit: (versionId: number, request: SubmitRequest) =>
    useApi<ProcessVersion>(`${base}/Version/${versionId}/Submit`, {
      method: 'POST',
      body: request,
    }),
  retract: (versionId: number) =>
    useApi<ProcessVersion>(`${base}/Version/${versionId}/Retract`, { method: 'POST' }),
  approve: (versionId: number) =>
    useApi<ProcessVersion>(`${base}/Version/${versionId}/Approve`, { method: 'POST' }),
  reject: (versionId: number, reason: string) =>
    useApi<ProcessVersion>(`${base}/Version/${versionId}/Reject`, {
      method: 'POST',
      body: { reason },
    }),
  retire: (definitionId: number) =>
    useApi<ProcessDefinition>(`${base}/${definitionId}/Retire`, { method: 'POST' }),
  caseForms: () => useApi<ProcessCaseForm[]>(`${base}/CaseForms`),
  templatesUrl: () => `${base}/ElementTemplates`,
}

export function parsePermissionIds(text: string): { ids: number[]; valid: boolean } {
  const parts = text
    .split(/[\s,]+/)
    .map((part) => part.trim())
    .filter((part) => part.length > 0)

  const ids = parts.map((part) => (/^\d{1,6}$/.test(part) ? Number(part) : Number.NaN))
  const unique = [...new Set(ids)]

  return {
    ids: unique.filter((id) => !Number.isNaN(id)).sort((a, b) => a - b),
    valid:
      unique.every((id) => !Number.isNaN(id) && id > 0) &&
      unique.length <= maximumRequiredPermissions,
  }
}

export function statusClass(status: number): string {
  switch (status) {
    case statusApproved:
      return 'badge-success'
    case statusPending:
      return 'badge-warning'
    case statusRejected:
      return 'badge-error'
    case statusDraft:
      return 'badge-info'
    default:
      return 'badge-ghost'
  }
}

export function availableActions(version: ProcessVersion, caller: Caller): VersionAction[] {
  const author = caller.permissions.includes(authorPermission)
  const approver = caller.permissions.includes(approvePermission)
  const actions: VersionAction[] = []
  const sameName = (name: string | null) =>
    name !== null && name.toLowerCase() === caller.userName.toLowerCase()

  if (version.status === statusDraft && author) actions.push('submit')

  if (version.status === statusPending) {
    if (author && sameName(version.submittedUser)) actions.push('retract')

    if (approver && !sameName(version.createdUser) && !sameName(version.submittedUser)) {
      actions.push('approve', 'reject')
    }
  }

  return actions
}

export function canRetire(definition: ProcessDefinition, caller: Caller): boolean {
  return (
    definition.kind === 1 &&
    definition.approvedVersionNumber !== null &&
    caller.permissions.includes(approvePermission)
  )
}
