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
  decodeProcessAddress,
  encodeProcessAddress,
  type ProcessAddress,
} from '../processStoryPath'

const none: ProcessAddress = {
  definitionId: undefined,
  branch: undefined,
  versionId: undefined,
  instanceId: undefined,
}

describe('encodeProcessAddress', () => {
  it('is empty without a definition', () => {
    expect(encodeProcessAddress({ ...none, branch: 'versions' })).toBe('')
  })

  it('names the definition alone, or with a branch', () => {
    expect(encodeProcessAddress({ ...none, definitionId: 5 })).toBe('definition:5')
    expect(encodeProcessAddress({ ...none, definitionId: 5, branch: 'instances' })).toBe(
      'definition:5,instances',
    )
  })

  it('adds the version only under the versions branch and the instance only under the instances branch', () => {
    expect(
      encodeProcessAddress({ definitionId: 5, branch: 'versions', versionId: 9, instanceId: 3 }),
    ).toBe('definition:5,versions,version:9')
    expect(
      encodeProcessAddress({ definitionId: 5, branch: 'instances', versionId: 9, instanceId: 3 }),
    ).toBe('definition:5,instances,instance:3')
  })
})

describe('decodeProcessAddress', () => {
  it.each([
    undefined,
    '',
    'garbage',
    'definition:',
    'definition:0',
    'definition:abc',
    'definition:12345678901',
    'other:5',
  ])('decodes %j as no address', (text) => {
    expect(decodeProcessAddress(text)).toEqual(none)
  })

  it('reads a definition and its branch and leaf', () => {
    expect(decodeProcessAddress('definition:5,versions,version:9')).toEqual({
      definitionId: 5,
      branch: 'versions',
      versionId: 9,
      instanceId: undefined,
    })
    expect(decodeProcessAddress('definition:5,instances,instance:3')).toEqual({
      definitionId: 5,
      branch: 'instances',
      versionId: undefined,
      instanceId: 3,
    })
  })

  it('ignores an unknown branch and a leaf that does not belong to the branch', () => {
    expect(decodeProcessAddress('definition:5,sideways,version:9')).toEqual({
      ...none,
      definitionId: 5,
    })
    expect(decodeProcessAddress('definition:5,versions,instance:9')).toEqual({
      ...none,
      definitionId: 5,
      branch: 'versions',
    })
  })

  it('round-trips what it encodes', () => {
    const address: ProcessAddress = {
      definitionId: 7,
      branch: 'versions',
      versionId: 2,
      instanceId: undefined,
    }

    expect(decodeProcessAddress(encodeProcessAddress(address))).toEqual(address)
  })

  it('addresses a section of the processes spine and refuses an unknown one', () => {
    expect(encodeProcessAddress({ ...none, section: 'status' })).toBe('section:status')
    expect(decodeProcessAddress('section:map')).toEqual({ ...none, section: 'map' })
    expect(decodeProcessAddress('section:nothing')).toEqual(none)
    expect(encodeProcessAddress(none)).toBe('')
  })
})
