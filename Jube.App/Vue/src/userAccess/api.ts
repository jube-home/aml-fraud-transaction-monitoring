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
import type { EnrolmentCode, TemporaryPassword, TemporaryPasswordRequest } from './model'

const base = '/api/UserRegistry'

export const userAccessApi = {
  temporaryPassword: (body: TemporaryPasswordRequest) =>
    useApi<TemporaryPassword>(`${base}/SetPassword`, { method: 'POST', body }),
  revokeSessions: (id: number) => useApi(`${base}/RevokeTokens/${id}`, { method: 'POST' }),
  resetAuthenticator: (id: number) =>
    useApi<EnrolmentCode>(`${base}/ResetTotp/${id}`, { method: 'POST' }),
}
