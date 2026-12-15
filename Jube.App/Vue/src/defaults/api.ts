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

export interface DefaultProvisionState {
  areaId: number
  provisioned: boolean
  provisionedDate: string | null
  provisionedUser: string | null
  resetDate: string | null
  resetUser: string | null
  templateCount: number
  pristineCount: number
  editedCount: number
  missingCount: number
}

export interface DefaultProvisionResult {
  areaId: number
  copied: number
  replaced: number
  kept: number
  renamed: number
  skipped: number
  keptNames: string[]
  renamedNames: string[]
  skippedNames: string[]
}

const base = '/api/DefaultProvision'

export const defaultsApi = {
  state: (areaId: number) => useApi<DefaultProvisionState>(`${base}/${areaId}`),
  provision: (areaId: number) =>
    useApi<DefaultProvisionResult>(`${base}/${areaId}/Provision`, { method: 'POST' }),
  reset: (areaId: number) =>
    useApi<DefaultProvisionResult>(`${base}/${areaId}/Reset`, { method: 'POST' }),
}
