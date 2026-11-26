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

import { describe, expect, it } from 'vitest'
import {
  availableActions,
  canRetire,
  maximumRequiredPermissions,
  parsePermissionIds,
  processApi,
  statusApproved,
  statusClass,
  statusDraft,
  statusPending,
  type ProcessDefinition,
  type ProcessVersion,
} from '../processApi'

function version(patch: Partial<ProcessVersion> = {}): ProcessVersion {
  return {
    id: 1,
    processDefinitionId: 1,
    definitionKey: 'review',
    kind: 1,
    versionNumber: 1,
    status: statusDraft,
    contentHash: 'abc',
    guardVersion: 2,
    historyTimeToLiveDays: 7,
    topics: [],
    calledDefinitionKeys: [],
    decisionKeys: [],
    runAsUser: null,
    requiredPermissions: [],
    submittedUser: null,
    submittedDate: null,
    decidedUser: null,
    decidedDate: null,
    decisionReason: null,
    deploymentId: null,
    engineDefinitionId: null,
    deployedDate: null,
    createdUser: 'alice',
    createdDate: null,
    content: null,
    ...patch,
  }
}

const author = { userName: 'alice', permissions: [81] }
const approver = { userName: 'bob', permissions: [44] }

describe('permission ids', () => {
  it('reads a comma or space separated list, sorted and without duplicates', () => {
    expect(parsePermissionIds('82, 81 82\n44')).toEqual({ ids: [44, 81, 82], valid: true })
  })

  it('accepts nothing at all as an empty, valid list', () => {
    expect(parsePermissionIds('  ')).toEqual({ ids: [], valid: true })
  })

  it('refuses anything that is not a whole positive number', () => {
    expect(parsePermissionIds('81, x').valid).toBe(false)
    expect(parsePermissionIds('-3').valid).toBe(false)
    expect(parsePermissionIds('0').valid).toBe(false)
    expect(parsePermissionIds('1.5').valid).toBe(false)
  })

  it('refuses more ids than a definition can require', () => {
    const many = Array.from({ length: maximumRequiredPermissions + 1 }, (_, i) => i + 1).join(',')

    expect(parsePermissionIds(many).valid).toBe(false)
  })
})

describe('which actions a person is offered', () => {
  it('offers an author submitting a draft and nothing to an approver', () => {
    expect(availableActions(version(), author)).toEqual(['submit'])
    expect(availableActions(version(), approver)).toEqual([])
  })

  it('offers the submitter retract but never approve or reject their own work', () => {
    const pending = version({ status: statusPending, createdUser: 'alice', submittedUser: 'alice' })
    const both = { userName: 'alice', permissions: [81, 44] }

    expect(availableActions(pending, both)).toEqual(['retract'])
  })

  it('offers a different approver approve and reject', () => {
    const pending = version({ status: statusPending, createdUser: 'alice', submittedUser: 'alice' })

    expect(availableActions(pending, approver)).toEqual(['approve', 'reject'])
  })

  it('hides approval from someone who only uploaded or only submitted it', () => {
    const pending = version({ status: statusPending, createdUser: 'carol', submittedUser: 'bob' })

    expect(availableActions(pending, approver)).toEqual([])
    expect(
      availableActions(version({ status: statusPending, createdUser: 'bob' }), approver),
    ).toEqual([])
  })

  it('compares names without regard to case', () => {
    const pending = version({ status: statusPending, createdUser: 'ALICE', submittedUser: 'ALICE' })

    expect(availableActions(pending, { userName: 'alice', permissions: [44] })).toEqual([])
  })

  it('offers nothing for a version that is already decided', () => {
    expect(
      availableActions(version({ status: statusApproved }), {
        userName: 'x',
        permissions: [44, 81],
      }),
    ).toEqual([])
  })
})

describe('retiring', () => {
  const definition = (patch: Partial<ProcessDefinition> = {}): ProcessDefinition => ({
    id: 1,
    definitionKey: 'review',
    kind: 1,
    name: 'Review',
    latestVersionNumber: 2,
    latestStatus: statusApproved,
    approvedVersionNumber: 2,
    createdUser: 'alice',
    createdDate: null,
    ...patch,
  })

  it('needs the approval permission and an approved process', () => {
    expect(canRetire(definition(), approver)).toBe(true)
    expect(canRetire(definition(), author)).toBe(false)
    expect(canRetire(definition({ approvedVersionNumber: null }), approver)).toBe(false)
  })

  it('is never offered for a decision table, which the engine cannot suspend', () => {
    expect(canRetire(definition({ kind: 2 }), approver)).toBe(false)
  })
})

describe('presentation', () => {
  it('colours the states apart', () => {
    expect(new Set([1, 2, 3, 4].map(statusClass)).size).toBe(4)
    expect(statusClass(99)).toBe('badge-ghost')
  })

  it('links the element templates straight to the endpoint', () => {
    expect(processApi.templatesUrl()).toBe('/api/ProcessDefinition/ElementTemplates')
  })
})
