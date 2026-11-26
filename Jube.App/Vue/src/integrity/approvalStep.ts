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

export const approvalPermissions = [44, 45] as const

export function approvalBusinessKey(kind: number, entityId: number, version: number): string {
  return `approval:${kind}:${entityId}:${version}`
}

export function startApproval(kind: number, entityId: number, version: number) {
  return useApi<{ instanceId: number; alreadyStarted: boolean }>(
    '/api/EntityApprovalProcess/Start',
    {
      method: 'POST',
      body: { kind, entityId, version, note: null },
    },
  )
}
