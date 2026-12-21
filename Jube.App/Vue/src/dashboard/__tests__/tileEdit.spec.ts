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
import { editedTile } from '../tileEdit'

const source = {
  id: 7,
  guid: 'g',
  version: 3,
  name: 'Old',
  command: 'select 1',
  displayKindId: 0,
  includeGrid: true,
  mapping: [],
  templateText: null,
  columnStart: 3,
  rowStart: 2,
  locked: false,
}

describe('editedTile', () => {
  it('overlays only what the builder owns and keeps the identity, version and placement', () => {
    const edited = editedTile(source, '  New  ', {
      command: 'select 2',
      displayKindId: 4,
      includeGrid: false,
      mapping: [{ roleId: 1, columns: ['a'] }],
      gridHidden: ['b'],
      templateText: '',
      valid: true,
    })

    expect(edited).toMatchObject({
      id: 7,
      guid: 'g',
      version: 3,
      name: 'New',
      command: 'select 2',
      displayKindId: 4,
      includeGrid: false,
      mapping: [{ roleId: 1, columns: ['a'] }],
      gridHidden: ['b'],
      templateText: null,
      columnStart: 3,
      rowStart: 2,
    })
    expect(edited).not.toHaveProperty('valid')
  })

  it('does not change the source it was given', () => {
    editedTile(source, 'x', {
      command: 'q',
      displayKindId: 1,
      includeGrid: true,
      mapping: [],
      gridHidden: [],
      templateText: 't',
      valid: true,
    })

    expect(source.name).toBe('Old')
  })
})
