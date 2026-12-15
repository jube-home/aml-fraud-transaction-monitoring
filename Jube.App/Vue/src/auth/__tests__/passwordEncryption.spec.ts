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
import { encryptPassword } from '../passwordEncryption'
import { decrypt, keyPair } from './passwordKeys'

describe('encryptPassword', () => {
  it('returns the password unchanged when there is no public key', async () => {
    expect(await encryptPassword('secret', null)).toBe('secret')
    expect(await encryptPassword('secret', '')).toBe('secret')
  })

  it('encrypts with RSA-OAEP and SHA-256 so the matching private key recovers the password', async () => {
    const { publicKey, privateKey } = await keyPair()

    const encrypted = await encryptPassword('p@ss wörd', publicKey)

    expect(encrypted).not.toContain('p@ss')
    expect(await decrypt(privateKey, encrypted)).toBe('p@ss wörd')
  })

  it('is randomised, so the same password never produces the same ciphertext twice', async () => {
    const { publicKey } = await keyPair()

    expect(await encryptPassword('same', publicKey)).not.toBe(
      await encryptPassword('same', publicKey),
    )
  })
})
