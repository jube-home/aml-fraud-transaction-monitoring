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
  attributeAllowed,
  formAttributeAllowed,
  formTags,
  ordinaryClasses,
  restrictClass,
  templateTags,
} from '../templateVocabulary'

describe('templateTags and formTags', () => {
  it('allow layout and text elements but never script, style, iframe or anchors', () => {
    for (const tag of ['div', 'table', 'strong', 'time']) expect(templateTags.has(tag)).toBe(true)

    for (const tag of ['script', 'style', 'iframe', 'a', 'img', 'input'])
      expect(templateTags.has(tag)).toBe(false)
  })

  it('add the form controls to everything a template may use, and still no script', () => {
    for (const tag of [
      ...templateTags,
      'form',
      'input',
      'select',
      'option',
      'textarea',
      'label',
      'fieldset',
      'legend',
    ]) {
      expect(formTags.has(tag)).toBe(true)
    }

    expect(formTags.has('script')).toBe(false)
  })
})

describe('ordinaryClasses', () => {
  it('keeps ordinary utility classes and collapses the spacing', () => {
    expect(ordinaryClasses('  badge   badge-info text-sm ')).toBe('badge badge-info text-sm')
  })

  it('drops classes that position an element out of its box', () => {
    expect(
      ordinaryClasses(
        'fixed absolute sticky inset-0 inset-x-2 top-4 -left-2 z-50 start-0 end-1 keep',
      ),
    ).toBe('keep')
  })

  it('drops them behind variants and the important marker too', () => {
    expect(ordinaryClasses('md:fixed hover:!absolute dark:md:z-10 md:flex')).toBe('md:flex')
  })

  it('drops arbitrary-value classes', () => {
    expect(ordinaryClasses('w-[100vw] p-2')).toBe('p-2')
  })

  it('is empty for an empty value', () => {
    expect(ordinaryClasses('')).toBe('')
  })
})

describe('restrictClass', () => {
  function div(attributes: Record<string, string>): HTMLElement {
    const element = document.createElement('div')

    for (const [name, value] of Object.entries(attributes)) element.setAttribute(name, value)

    return element
  }

  it('rewrites the class attribute to the ordinary classes', () => {
    const element = div({ class: 'fixed p-2' })

    restrictClass(element)

    expect(element.getAttribute('class')).toBe('p-2')
  })

  it('removes the class attribute when nothing ordinary remains', () => {
    const element = div({ class: 'fixed z-10' })

    restrictClass(element)

    expect(element.hasAttribute('class')).toBe(false)
  })

  it('leaves an element with no class alone', () => {
    const element = div({ title: 'x' })

    restrictClass(element)

    expect(element.hasAttribute('class')).toBe(false)
    expect(element.getAttribute('title')).toBe('x')
  })
})

describe('attributeAllowed', () => {
  it('allows presentation attributes and aria and data attributes', () => {
    for (const name of [
      'class',
      'title',
      'role',
      'colspan',
      'datetime',
      'aria-label',
      'data-testid',
    ]) {
      expect(attributeAllowed(name)).toBe(true)
    }
  })

  it('refuses event handlers, styles, links and malformed aria or data names', () => {
    for (const name of ['onclick', 'style', 'href', 'src', 'aria-', 'data-', 'aria-Label', 'id']) {
      expect(attributeAllowed(name)).toBe(false)
    }
  })
})

describe('formAttributeAllowed', () => {
  it('allows the attributes of each form control and the general ones', () => {
    expect(formAttributeAllowed('input', 'placeholder')).toBe(true)
    expect(formAttributeAllowed('select', 'name')).toBe(true)
    expect(formAttributeAllowed('option', 'selected')).toBe(true)
    expect(formAttributeAllowed('textarea', 'rows')).toBe(true)
    expect(formAttributeAllowed('label', 'for')).toBe(true)
    expect(formAttributeAllowed('div', 'class')).toBe(true)
  })

  it('refuses an attribute that belongs to a different control, and event handlers', () => {
    expect(formAttributeAllowed('select', 'placeholder')).toBe(false)
    expect(formAttributeAllowed('div', 'name')).toBe(false)
    expect(formAttributeAllowed('input', 'onfocus')).toBe(false)
    expect(formAttributeAllowed('input', 'formaction')).toBe(false)
  })
})
