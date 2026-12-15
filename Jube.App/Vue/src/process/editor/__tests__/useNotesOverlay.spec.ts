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

import { describe, expect, it, vi } from 'vitest'
import { notesOverlayType, noteElement, refreshNotes } from '../useNotesOverlay'
import { writeDocumentation } from '../moddleAccess'
import { load } from './support'

function overlays() {
  return { add: vi.fn(() => 'id'), remove: vi.fn() }
}

describe('useNotesOverlay', () => {
  it('draws each documented shape as a display-only note and clears the old ones first', async () => {
    const loaded = await load()
    const route = loaded.element('route')
    const close = loaded.element('close')

    writeDocumentation(loaded.services, route, 'Decides if approved.')
    writeDocumentation(loaded.services, close, 'Closes the case.')

    const fake = overlays()
    const added = refreshNotes(fake, [route, close, loaded.element('end')], true)

    expect(added).toBe(2)
    expect(fake.remove).toHaveBeenCalledWith({ type: notesOverlayType })
    expect(fake.add).toHaveBeenCalledTimes(2)
  })

  it('removes the notes and adds none when the toggle is off', async () => {
    const loaded = await load()
    const route = loaded.element('route')

    writeDocumentation(loaded.services, route, 'Decides if approved.')

    const fake = overlays()

    expect(refreshNotes(fake, [route], false)).toBe(0)
    expect(fake.remove).toHaveBeenCalled()
    expect(fake.add).not.toHaveBeenCalled()
  })

  it('shows the text as text, never as markup', () => {
    const note = noteElement('<img src=x onerror=alert(1)>')

    expect(note.querySelector('img')).toBeNull()
    expect(note.textContent).toBe('<img src=x onerror=alert(1)>')
  })
})
