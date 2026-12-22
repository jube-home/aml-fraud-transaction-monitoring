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
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import PasswordField from '../PasswordField.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

const props = {
  id: 'new',
  label: 'New password',
  autocomplete: 'new-password',
  modelValue: 'secret',
}

const input = () => harness!.byTestId('password-new') as HTMLInputElement
const reveal = () => harness!.byTestId('password-new-reveal') as HTMLButtonElement

describe('PasswordField', () => {
  it('labels a masked required input with the value and autocomplete it was given', async () => {
    harness = await mountWith(PasswordField, props)

    expect(harness.root.querySelector('label[for="new"]')?.textContent).toBe('New password')
    expect(input().id).toBe('new')
    expect(input().type).toBe('password')
    expect(input().value).toBe('secret')
    expect(input().required).toBe(true)
    expect(input().autocomplete).toBe('new-password')
  })

  it('reveals the password when the eye is pressed and masks it again on a second press', async () => {
    harness = await mountWith(PasswordField, props)

    expect(reveal().getAttribute('aria-pressed')).toBe('false')
    expect(reveal().getAttribute('aria-label')).toBe('Show password')

    reveal().click()
    await harness.settle()

    expect(input().type).toBe('text')
    expect(reveal().getAttribute('aria-pressed')).toBe('true')
    expect(reveal().getAttribute('aria-label')).toBe('Hide password')

    reveal().click()
    await harness.settle()

    expect(input().type).toBe('password')
  })

  it('emits what is typed as the new model value', async () => {
    harness = await mountWith(PasswordField, props, ['update:modelValue'])

    input().value = 'changed'
    input().dispatchEvent(new Event('input', { bubbles: true }))

    expect(harness.mounted.emitted['update:modelValue']).toEqual([['changed']])
  })

  it('does not submit a surrounding form when the eye is pressed', async () => {
    harness = await mountWith(PasswordField, props)

    expect(reveal().type).toBe('button')
  })
})
