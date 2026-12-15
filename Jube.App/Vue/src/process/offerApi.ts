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

export const offerStatusKind = 3
export const offerWorkflowKind = 4
export const offerCasePermission = 82

export interface OfferedProcess {
  definitionKey: string
  definitionName?: string | null
  startFormGuid?: string | null
  startFormId?: number | null
  startFormName?: string | null
  startFormVariables?: string | null
}

export interface Offer extends OfferedProcess {
  id: number
  sortOrder: number
}

const base = '/api/ProcessOffer'

export const offerKey = ['service', 'ProcessOffer'] as const

export const offerApi = {
  forCase: (caseId: number) => useApi<OfferedProcess[]>(`${base}/ForCase/${caseId}`),
  list: (entityKind: number, entityGuid: string) =>
    useApi<Offer[]>(`${base}/ByEntityKindEntityGuid/${entityKind}/${entityGuid}`),
  save: (entityKind: number, entityGuid: string, definitionKeys: string[]) =>
    useApi<Offer[]>(base, { method: 'PUT', body: { entityKind, entityGuid, definitionKeys } }),
}
