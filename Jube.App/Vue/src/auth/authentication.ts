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

import { ApiError, resetAntiforgeryToken, useApi, useApiResult } from '../api/useApi'
import { encryptPassword } from './passwordEncryption'

export interface Credentials {
  userName: string
  password: string
  newPassword?: string
  repeatNewPassword?: string
  mfa?: string
}

export type SignInOutcome =
  | { kind: 'signedIn' }
  | { kind: 'mfaRequired' }
  | { kind: 'passwordChangeRequired' }
  | { kind: 'invalid' }
  | { kind: 'rejected'; messages: string[] }
  | { kind: 'failed'; error: ApiError }

const basePath = '/api/Authentication'

export async function sha256Hex(input: string): Promise<string> {
  const bytes = new TextEncoder().encode(input)
  const digest = await crypto.subtle.digest('SHA-256', bytes)

  return Array.from(new Uint8Array(digest), (byte) => byte.toString(16).padStart(2, '0')).join('')
}

export async function readWirePasswordHash(userName: string): Promise<boolean> {
  const scheme = await useApi<{ wirePasswordHash: boolean }>(`${basePath}/WirePasswordHash`, {
    method: 'POST',
    body: { userName },
    anonymous: true,
  })

  return scheme.wirePasswordHash
}

export function serverMessages(body: unknown): { general: string[]; fields: Set<string> } {
  const general: string[] = []
  const fields = new Set<string>()
  const errors = (body as { errors?: unknown } | undefined)?.errors

  if (Array.isArray(errors)) {
    for (const entry of errors) {
      if (typeof entry !== 'object' || entry === null) continue

      const { errorMessage, propertyName } = entry as Record<string, unknown>

      if (typeof errorMessage === 'string') general.push(errorMessage)
      if (typeof propertyName === 'string') fields.add(propertyName.toLowerCase())
    }
  }

  return { general, fields }
}

export type ChangePasswordOutcome =
  | { kind: 'changed' }
  | { kind: 'invalid' }
  | { kind: 'rejected'; messages: string[] }
  | { kind: 'failed' }

export async function changePassword(
  credentials: { userName: string; password: string; newPassword: string },
  wirePasswordHash: boolean,
  publicKey: string | null,
): Promise<ChangePasswordOutcome> {
  const protect = async (value: string): Promise<string> =>
    encryptPassword(
      wirePasswordHash ? await sha256Hex(value + credentials.userName) : value,
      publicKey,
    )

  const [password, newPassword] = await Promise.all([
    protect(credentials.password),
    protect(credentials.newPassword),
  ])

  try {
    await useApiResult(`${basePath}/ChangePassword`, {
      method: 'POST',
      unauthorizedIsAnswer: true,
      body: { password, newPassword },
    })

    resetAntiforgeryToken()

    return { kind: 'changed' }
  } catch (error) {
    if (!(error instanceof ApiError)) return { kind: 'failed' }
    if (error.status === 401) return { kind: 'invalid' }

    if (error.status === 400) {
      return { kind: 'rejected', messages: serverMessages(error.body).general }
    }

    return { kind: 'failed' }
  }
}

export async function signIn(
  credentials: Credentials,
  wirePasswordHash: boolean,
  passwordChange: boolean,
  publicKey: string | null = null,
): Promise<SignInOutcome> {
  const protect = (value: string | undefined): Promise<string | null> =>
    value === undefined || value === ''
      ? Promise.resolve(null)
      : (wirePasswordHash ? sha256Hex(value + credentials.userName) : Promise.resolve(value)).then(
          (protectedValue) => encryptPassword(protectedValue, publicKey),
        )

  const [password, newPassword, repeatNewPassword] = await Promise.all([
    protect(credentials.password),
    passwordChange ? protect(credentials.newPassword) : Promise.resolve(null),
    passwordChange ? protect(credentials.repeatNewPassword) : Promise.resolve(null),
  ])

  try {
    const result = await useApiResult(`${basePath}/ByUserNamePassword`, {
      method: 'POST',
      anonymous: true,
      body: {
        userName: credentials.userName,
        password,
        newPassword,
        repeatNewPassword,
        passwordChangeState: passwordChange,
        mfa: credentials.mfa || null,
      },
    })

    return result.status === 202 ? { kind: 'mfaRequired' } : { kind: 'signedIn' }
  } catch (error) {
    if (!(error instanceof ApiError)) throw error

    if (error.status === 401) return { kind: 'invalid' }
    if (error.status === 403) return { kind: 'passwordChangeRequired' }

    if (error.status === 400) {
      const { general, fields } = serverMessages(error.body)

      if (fields.has('mfa') && !passwordChange) return { kind: 'mfaRequired' }

      return { kind: 'rejected', messages: general }
    }

    return { kind: 'failed', error }
  }
}

export interface TotpEnrolment {
  provisioningUri: string
  secret: string
}

export type EnrolOutcome =
  | { kind: 'ready'; enrolment: TotpEnrolment }
  | { kind: 'invalid' }
  | { kind: 'already' }
  | { kind: 'codeRefused' }
  | { kind: 'failed' }

export async function enrolTotp(
  credentials: Pick<Credentials, 'userName' | 'password'> & { enrolmentCode: string },
  wirePasswordHash: boolean,
  publicKey: string | null = null,
): Promise<EnrolOutcome> {
  const password = await encryptPassword(
    wirePasswordHash && credentials.password
      ? await sha256Hex(credentials.password + credentials.userName)
      : credentials.password,
    publicKey,
  )

  try {
    const enrolment = await useApi<TotpEnrolment>(`${basePath}/TotpEnrolment`, {
      method: 'POST',
      anonymous: true,
      body: { userName: credentials.userName, password, enrolmentCode: credentials.enrolmentCode },
    })

    return { kind: 'ready', enrolment }
  } catch (error) {
    if (!(error instanceof ApiError)) return { kind: 'failed' }

    if (error.status === 401) return { kind: 'invalid' }
    if (error.status === 403) return { kind: 'codeRefused' }
    if (error.status === 400) return { kind: 'already' }

    return { kind: 'failed' }
  }
}

export type ConfirmOutcome =
  | { kind: 'signedIn' }
  | { kind: 'invalid' }
  | { kind: 'already' }
  | { kind: 'rejected'; messages: string[] }
  | { kind: 'failed' }

export async function confirmTotp(
  credentials: Pick<Credentials, 'userName' | 'password' | 'mfa'>,
  wirePasswordHash: boolean,
  publicKey: string | null = null,
): Promise<ConfirmOutcome> {
  const password = await encryptPassword(
    wirePasswordHash && credentials.password
      ? await sha256Hex(credentials.password + credentials.userName)
      : credentials.password,
    publicKey,
  )

  try {
    await useApiResult(`${basePath}/TotpEnrolmentConfirm`, {
      method: 'POST',
      anonymous: true,
      body: { userName: credentials.userName, password, mfa: credentials.mfa || null },
    })

    return { kind: 'signedIn' }
  } catch (error) {
    if (!(error instanceof ApiError)) return { kind: 'failed' }

    if (error.status === 401 || error.status === 403) return { kind: 'invalid' }

    if (error.status === 400) {
      const { general } = serverMessages(error.body)

      return general.length > 0 ? { kind: 'rejected', messages: general } : { kind: 'already' }
    }

    return { kind: 'failed' }
  }
}

export type NegotiateOutcome = 'signedIn' | 'mfaRequired' | 'unavailable'

export async function signInByNegotiate(): Promise<NegotiateOutcome> {
  try {
    const result = await useApiResult(`${basePath}/ByNegotiate`, { anonymous: true })

    return result.status === 202 ? 'mfaRequired' : 'signedIn'
  } catch {
    return 'unavailable'
  }
}

export async function submitNegotiateMfa(mfa: string): Promise<'signedIn' | 'invalid' | 'failed'> {
  try {
    await useApiResult(`${basePath}/ByNegotiateMfa`, {
      method: 'POST',
      anonymous: true,
      body: { mfa },
    })

    return 'signedIn'
  } catch (error) {
    if (error instanceof ApiError && (error.status === 400 || error.status === 401)) {
      return 'invalid'
    }

    return 'failed'
  }
}
