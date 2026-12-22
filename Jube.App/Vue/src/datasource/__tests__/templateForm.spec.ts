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
import { apply, clean, collect, decorate, merge, showErrors } from '../templateForm'

function host(html: string): HTMLElement {
  const parsed = new DOMParser().parseFromString(html, 'text/html')

  clean(parsed.body)

  const root = document.createElement('div')

  root.replaceChildren(...parsed.body.childNodes)

  return root
}

describe('templateForm', () => {
  it('keeps the form vocabulary and drops everything else', () => {
    const root = host(
      '<form><label for="a">A</label><input name="a" onfocus="x()" id="z" style="color:red"><script>1</script><a href="x">y</a></form>',
    )

    expect(root.querySelector('script')).toBeNull()
    expect(root.querySelector('a')).toBeNull()

    const input = root.querySelector('input')!

    expect(input.getAttribute('name')).toBe('a')
    expect(input.hasAttribute('onfocus')).toBe(false)
    expect(input.hasAttribute('id')).toBe(false)
    expect(input.hasAttribute('style')).toBe(false)
  })

  it('renders a form of the template as a group, so its fields belong to the form of the page that hosts it', () => {
    const root = host('<form class="badge"><fieldset><input name="a"></fieldset></form>')

    expect(root.querySelector('form')).toBeNull()

    const group = root.firstElementChild!

    expect(group.localName).toBe('div')
    expect(group.className).toBe('badge flex flex-col gap-3')
    expect(group.querySelector('input[name="a"]')).not.toBeNull()

    const page = document.createElement('form')

    page.append(root)

    expect(page.querySelector('input')!.form).toBe(page)
  })

  it('keeps ordinary classes but drops the ones that lift an author out of the page', () => {
    const root = host(
      '<div class="badge fixed inset-0 z-50 md:absolute hover:sticky top-4 -left-2 !fixed [&>*]:flex w-full">x</div><p class="fixed">y</p>',
    )

    expect(root.querySelector('div')?.getAttribute('class')).toBe('badge w-full')
    expect(root.querySelector('p')?.hasAttribute('class')).toBe(false)
  })

  it('turns an unknown input type into text', () => {
    const root = host('<input name="a" type="password"><input name="b" type="file">')

    expect([...root.querySelectorAll('input')].map((input) => input.type)).toEqual(['text', 'text'])
  })

  it('styles the fields, gives each an id and points labels at them', () => {
    const root = host(
      '<label for="a">A</label><input name="a"><input type="radio" name="r" value="x"><select name="s"><option value="1">1</option></select>',
    )

    decorate(root, 'p')

    expect(root.querySelector('input[name="a"]')?.className).toContain('input')
    expect(root.querySelector('select')?.className).toContain('select')
    expect(root.querySelector('label')?.getAttribute('for')).toBe('p-a')
    expect(root.querySelector('input[type="radio"]')?.id).toBe('p-r-x')
  })

  it('collects what was typed, ticked and chosen, reporting blanks as empty', () => {
    const root = host(
      '<input name="a"><input name="b"><input type="checkbox" name="c"><input type="radio" name="d" value="x"><input type="radio" name="d" value="y"><select name="e"><option value="p">P</option><option value="q">Q</option></select><textarea name="f"></textarea>',
    )

    apply(root, { a: 'one', c: 'true', d: 'y', e: 'q', f: 'long' })

    expect(collect(root)).toEqual({ a: 'one', b: '', c: 'true', d: 'y', e: 'q', f: 'long' })
  })

  it('reports an unticked box as false', () => {
    expect(collect(host('<input type="checkbox" name="c">'))).toEqual({ c: 'false' })
  })

  it('merges what was collected over what is held and drops what was emptied', () => {
    expect(merge({ a: 'one', h: 'kept' }, { a: '', b: 'two' })).toEqual({ h: 'kept', b: 'two' })
  })

  it('shows a message beside a field and clears it again', () => {
    const root = host('<input name="a">')

    decorate(root, 'p')
    showErrors(root, { a: 'Not valid' })

    expect(root.querySelector('[data-field-error="a"]')?.textContent).toBe('Not valid')
    expect(root.querySelector('input')?.getAttribute('aria-invalid')).toBe('true')

    showErrors(root, {})

    expect(root.querySelector('[data-field-error]')).toBeNull()
    expect(root.querySelector('input')?.hasAttribute('aria-invalid')).toBe(false)
  })
})
