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

import { afterEach, describe, expect, it } from 'vitest'
import { isSubmitKey, submitTarget } from '../submitKey'

let root: HTMLElement | undefined

afterEach(() => {
  root?.remove()
  root = undefined
})

function build(html: string): HTMLElement {
  root = document.createElement('div')
  root.innerHTML = html
  document.body.append(root)

  return root
}

describe('the submit key of a dialog', () => {
  it('is Enter with Control or Command and nothing else', () => {
    expect(isSubmitKey(new KeyboardEvent('keydown', { key: 'Enter', ctrlKey: true }))).toBe(true)
    expect(isSubmitKey(new KeyboardEvent('keydown', { key: 'Enter', metaKey: true }))).toBe(true)
    expect(isSubmitKey(new KeyboardEvent('keydown', { key: 'Enter' }))).toBe(false)
    expect(
      isSubmitKey(new KeyboardEvent('keydown', { key: 'Enter', ctrlKey: true, shiftKey: true })),
    ).toBe(false)
    expect(isSubmitKey(new KeyboardEvent('keydown', { key: 'k', ctrlKey: true }))).toBe(false)
  })

  it('prefers the submit button of a form over other primary buttons', () => {
    const target = submitTarget(
      build(
        '<button class="btn btn-primary">Other</button><form><button type="submit" id="go">Add</button></form>',
      ),
    )

    expect(target?.id).toBe('go')
  })

  it('falls back to the one primary button where there is no form', () => {
    expect(
      submitTarget(
        build(
          '<button class="btn">Cancel</button><button class="btn btn-primary" id="save">Save</button>',
        ),
      )?.id,
    ).toBe('save')
  })

  it('does nothing where the button is disabled or the choice is not clear', () => {
    expect(submitTarget(build('<button type="submit" disabled>Add</button>'))).toBeNull()
    root?.remove()
    expect(
      submitTarget(
        build(
          '<button class="btn-primary">Approve</button><button class="btn-primary">Send</button>',
        ),
      ),
    ).toBeNull()
    root?.remove()
    expect(submitTarget(build('<button class="btn">Cancel</button>'))).toBeNull()
  })

  it('obeys a button marked as the one to submit', () => {
    const target = submitTarget(
      build(
        '<button class="btn-primary">Approve</button><button class="btn-primary" data-submit-key id="send">Send</button>',
      ),
    )

    expect(target?.id).toBe('send')
  })
})
