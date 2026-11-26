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

export interface SignInMethods {
  negotiate: boolean
  oauth: boolean
  totp: boolean
  passwordPublicKey: string | null
}

export const noSignInMethods: SignInMethods = {
  negotiate: false,
  oauth: false,
  totp: false,
  passwordPublicKey: null,
}

export async function readSignInMethods(): Promise<SignInMethods> {
  try {
    const methods = await useApi<Partial<SignInMethods>>('/api/Authentication/Methods', {
      anonymous: true,
    })

    return {
      negotiate: methods.negotiate === true,
      oauth: methods.oauth === true,
      totp: methods.totp === true,
      passwordPublicKey:
        typeof methods.passwordPublicKey === 'string' && methods.passwordPublicKey !== ''
          ? methods.passwordPublicKey
          : null,
    }
  } catch {
    return noSignInMethods
  }
}

export function oauthAddress(returnAddress: string): string {
  return `/api/Authentication/OAuth?redirectUrl=${encodeURIComponent(returnAddress)}`
}
