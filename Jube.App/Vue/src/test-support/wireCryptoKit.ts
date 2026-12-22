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

import { vi } from 'vitest'
import {
  encryptedType,
  openBytes,
  requestAssociatedData,
  responseAssociatedData,
  sealBytes,
  wireInnerHeader,
  wireKeyHeader,
  wireTimeHeader,
} from '../api/wireCrypto'

export function decryptIntoThisRealm(): () => void {
  const decrypt = crypto.subtle.decrypt.bind(crypto.subtle)
  const spy = vi
    .spyOn(crypto.subtle, 'decrypt')
    .mockImplementation(
      async (...parameters) => new Uint8Array(await decrypt(...parameters)).slice().buffer,
    )

  return () => spy.mockRestore()
}

export function fromBase64(text: string): Uint8Array<ArrayBuffer> {
  return Uint8Array.from(atob(text), (character) => character.charCodeAt(0))
}

export function toBase64(buffer: ArrayBuffer): string {
  return btoa(String.fromCharCode(...new Uint8Array(buffer)))
}

export async function serverKeys() {
  const pair = await crypto.subtle.generateKey(
    {
      name: 'RSA-OAEP',
      modulusLength: 2048,
      publicExponent: new Uint8Array([1, 0, 1]),
      hash: 'SHA-256',
    },
    true,
    ['encrypt', 'decrypt'],
  )

  return {
    privateKey: pair.privateKey,
    publicKey: toBase64(await crypto.subtle.exportKey('spki', pair.publicKey)),
  }
}

export async function unwrap(privateKey: CryptoKey, wrapped: string): Promise<CryptoKey> {
  const raw = await crypto.subtle.decrypt({ name: 'RSA-OAEP' }, privateKey, fromBase64(wrapped))

  return crypto.subtle.importKey('raw', raw, 'AES-GCM', false, ['encrypt', 'decrypt'])
}

export async function openRequest(
  privateKey: CryptoKey,
  method: string,
  target: string,
  init: RequestInit | undefined,
) {
  const headers = init?.headers as Record<string, string>
  const key = await unwrap(privateKey, headers[wireKeyHeader]!)
  const time = headers[wireTimeHeader]!
  const plain =
    init?.body === undefined
      ? undefined
      : await openBytes(
          key,
          new Uint8Array(init.body as ArrayBuffer),
          requestAssociatedData(method, target, time, headers[wireInnerHeader]!),
        )

  return { key, time, plain }
}

export async function sealReply(
  key: CryptoKey,
  time: string,
  plaintext: Uint8Array<ArrayBuffer>,
  inner: string,
  status = 200,
): Promise<ArrayBuffer> {
  return sealBytes(
    key,
    crypto.getRandomValues(new Uint8Array(12)),
    plaintext,
    responseAssociatedData(time, status, inner),
  )
}

export function sealedResponse(
  body: ArrayBuffer,
  inner: string,
  status = 200,
  headers: Record<string, string> = {},
): Response {
  return new Response(body, {
    status,
    headers: { ...headers, 'Content-Type': encryptedType, [wireInnerHeader]: inner },
  })
}
