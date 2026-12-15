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
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import type { FormField } from '../../formModel/types'
import GraphIconControl from '../GraphIconControl.vue'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
})

const field = {
  name: 'fromNodeIcon',
  label: 'From node icon',
  lookup: {
    source: '/api/GraphRegistryEdge/Icons',
    textField: 'label',
    valueField: 'name',
    parentField: null,
  },
} as unknown as FormField

async function mountPicker(values: Record<string, unknown>) {
  api = stubApi([
    [
      'GET',
      /^\/api\/GraphRegistryEdge\/Icons/,
      () => ({
        status: 200,
        body: [
          { name: 'mail', label: 'Mail' },
          { name: 'smartphone', label: 'Smartphone' },
        ],
      }),
    ],
  ])
  harness = await mountWith(GraphIconControl, { field, values }, ['change'])
  await harness.settle()
}

const options = () => [...harness!.root.querySelectorAll<HTMLElement>('[data-icon]')]

describe('GraphIconControl', () => {
  it('draws the chosen icon on its button', async () => {
    await mountPicker({ fromNodeIcon: 'mail', fromKey: 'AccountId' })

    const button = harness!.byTestId('field-fromNodeIcon')!

    expect(button.querySelector('svg')).not.toBeNull()
    expect(button.textContent).toContain('Mail')
  })

  it('shows Automatic when none is chosen', async () => {
    await mountPicker({ fromNodeIcon: null, fromKey: 'AccountId' })

    expect(harness!.byTestId('field-fromNodeIcon')!.textContent).toContain('Automatic')
  })

  it('emits the name of the icon chosen and null for Automatic', async () => {
    await mountPicker({ fromNodeIcon: null, fromKey: 'AccountId' })

    options()
      .find((option) => option.dataset.icon === 'smartphone')!
      .click()
    options()
      .find((option) => option.dataset.icon === '')!
      .click()

    expect(harness!.mounted.emitted.change).toEqual([
      ['fromNodeIcon', 'smartphone'],
      ['fromNodeIcon', null],
    ])
  })

  it('narrows the icons by the filter', async () => {
    await mountPicker({ fromNodeIcon: null })

    const filter = harness!.byTestId('icon-filter-fromNodeIcon') as HTMLInputElement
    filter.value = 'smart'
    filter.dispatchEvent(new Event('input'))
    await harness!.settle()

    expect(options().map((option) => option.dataset.icon)).toEqual(['', 'smartphone'])
  })
})
