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
import { joinHubPath, splitHubPath } from '../hubStoryKey'

describe('hub story path', () => {
  it('names a section and no inner address', () => {
    expect(splitHubPath('section:tenants')).toEqual({ section: 'tenants', inner: undefined })
    expect(joinHubPath('tenants', undefined)).toBe('section:tenants')
    expect(joinHubPath('tenants', '')).toBe('section:tenants')
  })

  it('keeps the inner address of the page after the first tilde, whole', () => {
    expect(splitHubPath('section:graphs~resolution')).toEqual({
      section: 'graphs',
      inner: 'resolution',
    })
    expect(splitHubPath('section:security~root:users,record:7~x')).toEqual({
      section: 'security',
      inner: 'root:users,record:7~x',
    })
  })

  it('round trips what it joins', () => {
    const text = joinHubPath('askJoobyConversations', 'conversation:21/run:11')

    expect(splitHubPath(text)).toEqual({
      section: 'askJoobyConversations',
      inner: 'conversation:21/run:11',
    })
  })

  it('reads nothing from an address that is not a section', () => {
    expect(splitHubPath(undefined)).toEqual({ section: undefined, inner: undefined })
    expect(splitHubPath('definition:3')).toEqual({ section: undefined, inner: undefined })
    expect(splitHubPath('section:')).toEqual({ section: undefined, inner: undefined })
  })
})
