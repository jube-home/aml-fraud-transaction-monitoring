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
import { EditorView } from '@codemirror/view'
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
  otherOptions: [],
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

describe('SchemaField with a swapped control on a switch', () => {
  const toggle = { ...field, name: 'reportTable', label: 'Archive Key', type: 'boolean' }

  it('keeps the switch and draws the control beneath it, relaying its change', async () => {
    harness = await mountWith(
      SchemaField,
      { field: toggle, values: { reportTable: true } },
      ['change'],
      [providing({ reportTable: swapped })],
    )

    expect((harness.byTestId('field-reportTable') as HTMLInputElement).checked).toBe(true)
    expect(harness.byTestId('swapped')).not.toBeNull()
    expect(harness.root.textContent).toContain('Archive Key')
  })

  it('draws only the switch when no control is swapped in', async () => {
    harness = await mountWith(SchemaField, { field: toggle, values: { reportTable: false } })

    expect((harness.byTestId('field-reportTable') as HTMLInputElement).checked).toBe(false)
    expect(harness.byTestId('swapped')).toBeNull()
  })
})

describe('SchemaField with options and a lookup', () => {
  it('lets the lookup supply the choices, keeping the options for labels elsewhere', async () => {
    harness = await mountWith(SchemaField, {
      field: {
        ...field,
        name: 'decisionKindId',
        type: 'integer',
        widget: 'select',
        options: [
          { key: 'Kind.Start', value: 0, label: 'Start a process' },
          { key: 'Kind.Close', value: 1, label: 'Decide closing a case' },
        ],
        lookup: {
          source: '/api/ProcessBinding/DecisionsByEntityGuid',
          textField: 'name',
          valueField: 'id',
          parentField: 'entityGuid',
          allowEmpty: false,
          upperField: null,
        },
      },
      values: { decisionKindId: 0, entityGuid: '' },
    })

    expect(harness.root.textContent).not.toContain('Decide closing a case')
  })
})

describe('SchemaField with a SQL widget', () => {
  const sql = { ...field, name: 'showSql', label: 'Show SQL', widget: 'sql' }

  it('draws the SQL frame with the bound parameters and the typed value', async () => {
    harness = await mountWith(SchemaField, { field: sql, values: { showSql: 'select true' } }, [
      'change',
    ])

    const box = harness.byTestId('field-showSql')!

    expect(box.querySelector('.cm-content')?.textContent).toBe('select true')
    expect([...box.querySelectorAll('kbd')].map((key) => key.textContent)).toEqual([
      '@Id',
      '@CaseKeyValue',
    ])
    expect(box.querySelector('textarea')).toBeNull()
    expect(harness.byTestId('case-sql-author-access')).not.toBeNull()
  })

  it('emits what is typed in the editor', async () => {
    harness = await mountWith(SchemaField, { field: sql, values: { showSql: '' } }, ['change'])

    const content = harness.byTestId('field-showSql')!.querySelector('.cm-content') as HTMLElement
    const view = EditorView.findFromDOM(content)!

    view.dispatch({ changes: { from: 0, insert: 'select false' } })
    await harness.settle()

    expect(harness.mounted.emitted.change).toEqual([['showSql', 'select false']])
  })
})

describe('SchemaField for a name stored as a token', () => {
  const tokenField = { ...field, name: 'name', label: 'Name', token: true } satisfies FormField

  it('says how a typed name will be saved when escaping changes it', async () => {
    harness = await mountWith(SchemaField, { field: tokenField, values: { name: 'Txn Amount' } })

    expect(harness.byTestId('saved-as-name')?.textContent).toContain('Will be saved as Txn_Amount')
  })

  it('says nothing when the name is already a token', async () => {
    harness = await mountWith(SchemaField, { field: tokenField, values: { name: 'Txn_Amount' } })

    expect(harness.byTestId('saved-as-name')).toBeNull()
  })

  it('says nothing for a field that is not a token, nor for a read-only one', async () => {
    harness = await mountWith(SchemaField, { field, values: { definitionKey: 'Txn Amount' } })

    expect(harness.byTestId('saved-as-definitionKey')).toBeNull()

    harness.unmount()
    harness = await mountWith(SchemaField, {
      field: { ...tokenField, readOnly: true },
      values: { name: 'Txn Amount' },
    })

    expect(harness.byTestId('saved-as-name')).toBeNull()
  })
})

describe('SchemaField with a stored value the field does not offer', () => {
  const kind = {
    ...field,
    name: 'kindId',
    type: 'integer',
    widget: 'select',
    options: [
      { value: 1, label: 'Identity link' },
      { value: 2, label: 'Money flow' },
    ],
    otherOptions: [
      { value: 4, label: 'Resolution' },
      { value: 5, label: 'Case' },
    ],
  } satisfies FormField

  function choices(): HTMLOptionElement[] {
    return [...(harness!.byTestId('field-kindId') as HTMLSelectElement).options]
  }

  it('shows it as one disabled option with its label', async () => {
    harness = await mountWith(SchemaField, { field: kind, values: { kindId: 5 } })

    const select = harness.byTestId('field-kindId') as HTMLSelectElement
    const disabled = choices().filter((option) => option.disabled)

    expect(disabled.map((option) => option.textContent?.trim())).toEqual(['Case'])
    expect(select.value).toBe('5')
  })

  it('adds no option when the stored value is one that is offered', async () => {
    harness = await mountWith(SchemaField, { field: kind, values: { kindId: 2 } })

    expect(choices().map((option) => option.textContent?.trim())).toEqual([
      'Identity link',
      'Money flow',
    ])
  })

  it('emits only the offered value that is chosen', async () => {
    harness = await mountWith(SchemaField, { field: kind, values: { kindId: 5 } }, ['change'])

    const select = harness.byTestId('field-kindId') as HTMLSelectElement
    select.value = '2'
    select.dispatchEvent(new Event('change'))
    await harness.settle()

    expect(harness.mounted.emitted.change).toEqual([['kindId', 2]])
  })
})
