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

import type { RecordValues } from '../formModel/types'

export interface ApprovalRequirement {
  entityApprovalKindId: number
  requiredApprovals: number
}

export const requirementField = 'approvalRequirements'
export const requirementMinimum = 0
export const requirementMaximum = 10
export const requirementStart = 1

export const requirementKinds: readonly number[] = Array.from(
  { length: 25 },
  (_, index) => index + 1,
)

export type RequirementEntries = Map<number, string>

const wholeNumber = /^\d{1,2}$/

export function requirementValid(text: string): boolean {
  if (!wholeNumber.test(text)) return false

  const number = Number(text)

  return number >= requirementMinimum && number <= requirementMaximum
}

export function entriesOf(record: RecordValues | undefined): RequirementEntries {
  const entries: RequirementEntries = new Map()
  const list = record?.[requirementField]

  if (!Array.isArray(list)) return entries

  for (const item of list as Partial<ApprovalRequirement>[]) {
    const kind = item?.entityApprovalKindId
    const required = item?.requiredApprovals

    if (typeof kind === 'number' && typeof required === 'number' && requirementKinds.includes(kind))
      entries.set(kind, String(required))
  }

  return entries
}

export function requirementsOf(entries: RequirementEntries): ApprovalRequirement[] {
  return requirementKinds
    .filter((kind) => entries.has(kind))
    .map((kind) => ({
      entityApprovalKindId: kind,
      requiredApprovals: Number(entries.get(kind)),
    }))
}

export function entriesKey(entries: RequirementEntries): string {
  return requirementKinds
    .filter((kind) => entries.has(kind))
    .map((kind) => `${kind}:${entries.get(kind)}`)
    .join(',')
}
