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
import { defineComponent, h, type Plugin } from 'vue'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import { fieldControlsKey, type FieldControls } from '../../formModel/fieldControlsKey'
import type { FormField } from '../../formModel/types'
import SchemaField from '../SchemaField.vue'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

const field = {
  name: 'definitionKey',
  label: 'Process',
  description: 'The process to start.',
  type: 'string',
  nullable: false,
  required: true,
  minLength: null,
  maxLength: null,
  min: null,
  max: null,
  exclusiveMin: false,
  exclusiveMax: false,
  patterns: [],
  options: [],
  group: 'Process',
  order: 20,
  widget: 'default',
  span: 1,
  readOnly: false,
  placeholder: null,
  help: null,
  editor: null,
  lookup: null,
  newDefault: null,
  visibleWhen: [],
  requiredWhen: [],
  enabledWhen: [],
} satisfies FormField

const swapped = defineComponent({
  props: {
    field: { type: Object, required: true },
    values: { type: Object, required: true },
    disabled: Boolean,
  },
  emits: ['change'],
  setup:
    (props, { emit }) =>
    () =>
      h(
        'button',
        {
          type: 'button',
          'data-testid': 'swapped',
          'data-disabled': String(props.disabled),
          onClick: () => emit('change', 'definitionKey', 'picked'),
        },
        String(props.values.definitionKey),
      ),
})

function providing(controls: FieldControls): Plugin {
  return { install: (app) => app.provide(fieldControlsKey, controls) }
}

describe('SchemaField with a swapped control', () => {
  it('draws its own label, help and required badge around the control the page swapped in', async () => {
    harness = await mountWith(
      SchemaField,
      { field, values: { definitionKey: 'review' } },
      ['change'],
      [providing({ definitionKey: swapped })],
    )

    expect(harness.byTestId('swapped')?.textContent).toBe('review')
    expect(harness.byTestId('field-definitionKey')).toBeNull()
    expect(harness.root.textContent).toContain('Process')
    expect(harness.root.textContent).toContain('Required')
  })

  it('passes the control the field, the values and whether the form is locked, and relays its change', async () => {
    harness = await mountWith(
      SchemaField,
      { field, values: { definitionKey: 'review' }, locked: true },
      ['change'],
      [providing({ definitionKey: swapped })],
    )

    expect(harness.byTestId('swapped')?.getAttribute('data-disabled')).toBe('true')

    harness.byTestId('swapped')!.click()
    await harness.settle()

    expect(harness.mounted.emitted.change).toEqual([['definitionKey', 'picked']])
  })

  it('draws the ordinary input for a field the page did not swap', async () => {
    harness = await mountWith(
      SchemaField,
      { field, values: { definitionKey: 'review' } },
      ['change'],
      [providing({ somethingElse: swapped })],
    )

    expect(harness.byTestId('swapped')).toBeNull()
    expect((harness.byTestId('field-definitionKey') as HTMLInputElement).value).toBe('review')
  })

  it('draws the ordinary input when nothing is provided at all', async () => {
    harness = await mountWith(SchemaField, { field, values: { definitionKey: 'review' } })

    expect((harness.byTestId('field-definitionKey') as HTMLInputElement).value).toBe('review')
  })
})
