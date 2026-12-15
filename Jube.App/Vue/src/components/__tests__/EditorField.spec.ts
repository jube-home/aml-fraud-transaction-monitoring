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

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import { editorSettleKey } from '../../formModel/editorValidityKey'
import type { FormEditor, FormModel } from '../../formModel/types'
import { sent } from './editorFieldStubs'

vi.mock('../BuilderCoder.vue', async () =>
  (await import('./editorFieldStubs')).editorStub('stub-rule', ['change', 'settle']),
)
vi.mock('../CaseFilterBuilder.vue', async () =>
  (await import('./editorFieldStubs')).editorStub('stub-case-filter', ['change', 'settle']),
)
vi.mock('../CaseSqlEditor.vue', async () =>
  (await import('./editorFieldStubs')).editorStub('stub-case-sql', ['update:modelValue']),
)
vi.mock('../CaseTemplateEditor.vue', async () =>
  (await import('./editorFieldStubs')).editorStub('stub-case-template', ['update:modelValue']),
)
vi.mock('../AggregationParameters.vue', async () =>
  (await import('./editorFieldStubs')).editorStub('stub-parameters', ['update:modelValue']),
)
vi.mock('../ExhaustiveFilterBuilder.vue', async () =>
  (await import('./editorFieldStubs')).editorStub('stub-exhaustive-filter', ['change', 'settle']),
)
vi.mock('../../dataset/DatasetUpload.vue', async () =>
  (await import('./editorFieldStubs')).editorStub('stub-dataset', ['update:modelValue']),
)
vi.mock('../../datasource/DatasourceBuilder.vue', async () =>
  (await import('./editorFieldStubs')).editorStub('stub-datasource', ['change']),
)

import EditorField from '../EditorField.vue'

let harness: Harness | undefined

const model = {
  area: 'Rule',
  endpoint: '/api/Rule',
  keys: { id: 'id', naturalKey: 'name', parent: 'modelId' },
  editors: [],
  fields: [],
} as unknown as FormModel

function editor(
  kind: FormEditor['kind'],
  roles: Record<string, string> = {},
  patch: Partial<FormEditor> = {},
): FormEditor {
  return { kind, parseType: null, roles, reads: {}, ...patch }
}

const props = (
  e: FormEditor,
  values: Record<string, unknown> = {},
  extra: Record<string, unknown> = {},
) => ({
  model,
  editor: e,
  values: { id: 5, modelId: 3, ...values },
  ...extra,
})

beforeEach(() => {
  sent.value = undefined
  sent.only = undefined
})

afterEach(() => harness?.unmount())

describe('EditorField', () => {
  it('draws a wrapper named for the editor kind', async () => {
    harness = await mountWith(EditorField, props(editor('caseSql', { sql: 'sql' })))

    expect(harness.byTestId('editor-caseSql')).not.toBeNull()
    expect(harness.byTestId('stub-case-sql')).not.toBeNull()
  })

  it('shows a rule builder with the parse type and the model it belongs to', async () => {
    harness = await mountWith(
      EditorField,
      props(editor('ruleBuilder', { coder: 'coder' }, { parseType: 7 }), { coder: 'x > 1' }),
    )

    const stub = harness.byTestId('stub-rule')!

    expect(stub.getAttribute('data-parse-type')).toBe('7')
    expect(stub.getAttribute('data-model-id')).toBe('3')
    expect(JSON.parse(stub.getAttribute('data-initial')!)).toMatchObject({ ruleTextCoder: 'x > 1' })
  })

  it('shows no rule builder when the editor has no parse type', async () => {
    harness = await mountWith(EditorField, props(editor('ruleBuilder', { coder: 'coder' })))

    expect(harness.byTestId('stub-rule')).toBeNull()
  })

  it('writes a changed rule back as the coder field and leaves unchanged fields alone', async () => {
    sent.value = { ruleTextCoder: 'x > 2' }
    harness = await mountWith(
      EditorField,
      props(editor('ruleBuilder', { coder: 'coder' }, { parseType: 7 }), { coder: 'x > 1' }),
      ['change'],
    )

    harness.byTestId('stub-rule')!.click()

    expect(harness.mounted.emitted.change).toEqual([
      ['coder', 'x > 2'],
      ['coder', 'x > 2'],
    ])
  })

  it('does not write a rule that equals what is stored', async () => {
    sent.value = { ruleTextCoder: 'x > 1' }
    harness = await mountWith(
      EditorField,
      props(editor('ruleBuilder', { coder: 'coder' }, { parseType: 7 }), { coder: 'x > 1' }),
      ['change'],
    )

    harness.byTestId('stub-rule')!.click()

    expect(harness.mounted.emitted.change).toBeUndefined()
  })

  it('writes the sql from the case sql editor to the sql role', async () => {
    sent.value = 'select 2'
    harness = await mountWith(
      EditorField,
      props(editor('caseSql', { sql: 'sql' }), { sql: 'select 1' }),
      ['change'],
    )

    expect(JSON.parse(harness.byTestId('stub-case-sql')!.getAttribute('data-model-value')!)).toBe(
      'select 1',
    )

    harness.byTestId('stub-case-sql')!.click()

    expect(harness.mounted.emitted.change).toEqual([['sql', 'select 2']])
  })

  it('writes the template from the case template editor to the html role', async () => {
    sent.value = '<p>b</p>'
    harness = await mountWith(
      EditorField,
      props(editor('caseTemplate', { html: 'html' }), { html: '<p>a</p>' }),
      ['change'],
    )

    expect(
      JSON.parse(harness.byTestId('stub-case-template')!.getAttribute('data-model-value')!),
    ).toBe('<p>a</p>')

    harness.byTestId('stub-case-template')!.click()

    expect(harness.mounted.emitted.change).toEqual([['html', '<p>b</p>']])
  })

  it('hands the template editor the example of the field it writes', async () => {
    harness = await mountWith(EditorField, {
      ...props(editor('caseTemplate', { html: 'html' })),
      model: { ...model, fields: [{ name: 'html', placeholder: '<p>example</p>' }] },
    })

    expect(harness.byTestId('stub-case-template')!.getAttribute('data-placeholder')).toBe(
      '<p>example</p>',
    )
  })

  it('writes the select and filter of the case filter builder to their roles', async () => {
    sent.value = { selectJson: '{"s":1}', filterJson: '{"f":1}' }
    sent.only = 'change'
    harness = await mountWith(
      EditorField,
      props(editor('caseFilter', { select: 'sel', filter: 'fil' })),
      ['change'],
    )

    expect(
      JSON.parse(harness.byTestId('stub-case-filter')!.getAttribute('data-workflow')!),
    ).toEqual({ kind: 'id', value: 3 })

    harness.byTestId('stub-case-filter')!.click()

    expect(harness.mounted.emitted.change).toEqual([
      ['sel', '{"s":1}'],
      ['fil', '{"f":1}'],
    ])
  })

  it('settles the normalised case filter without marking the record changed', async () => {
    const settled = vi.fn()

    sent.value = { selectJson: '{"s":1}', filterJson: '{"f":1}' }
    sent.only = 'settle'
    harness = await mountWith(
      EditorField,
      props(editor('caseFilter', { select: 'sel', filter: 'fil' }), {
        sel: '{ "s": 1 }',
        fil: '{"f":1}',
      }),
      ['change'],
      [{ install: (app) => app.provide(editorSettleKey, settled) }],
    )

    harness.byTestId('stub-case-filter')!.click()

    expect(settled).toHaveBeenCalledWith([['sel', '{"s":1}']])
    expect(harness.mounted.emitted.change).toBeUndefined()
  })

  it('shows the dataset upload only when the source is an uploaded dataset', async () => {
    const dataset = editor(
      'exhaustiveDataset',
      { csv: 'csv', json: 'json' },
      { reads: { source: 'source', status: 'status' } },
    )

    harness = await mountWith(EditorField, props(dataset, { source: 1 }))
    expect(harness.byTestId('editor-exhaustiveDataset')).toBeNull()
    harness.unmount()

    harness = await mountWith(EditorField, props(dataset, { source: 2, csv: 4 }))
    expect(harness.byTestId('stub-dataset')).not.toBeNull()
    expect(
      JSON.parse(harness.byTestId('stub-dataset')!.getAttribute('data-model-value')!),
    ).not.toBe('')
  })

  it('locks the dataset upload once the status is past the editable ones', async () => {
    const dataset = editor(
      'exhaustiveDataset',
      { csv: 'csv', json: 'json' },
      { reads: { source: 'source', status: 'status' } },
    )

    harness = await mountWith(EditorField, props(dataset, { source: 2, status: 40 }))

    expect(harness.byTestId('stub-dataset')?.getAttribute('data-locked')).toBe('true')
  })

  it('shows the datasource builder only for a saved parent and writes its changes', async () => {
    const roles = {
      command: 'cmd',
      displayKind: 'kind',
      grid: 'grid',
      mapping: 'map',
      template: 'tpl',
    }
    const datasource = editor('datasource', roles)

    harness = await mountWith(EditorField, props(datasource, { modelId: 0 }))
    expect(harness.byTestId('stub-datasource')).toBeNull()
    harness.unmount()

    sent.value = {
      command: 'select 1',
      displayKindId: 2,
      includeGrid: true,
      mapping: [],
      templateText: 't',
      valid: true,
    }
    harness = await mountWith(
      EditorField,
      props(datasource, { cmd: 'old', kind: 1, grid: false, tpl: '', map: [] }),
      ['change'],
    )

    expect(harness.byTestId('stub-datasource')?.getAttribute('data-registry')).toBe('3')

    harness.byTestId('stub-datasource')!.click()

    const names = (harness.mounted.emitted.change ?? []).map((call) => call[0])

    expect(names).toEqual(expect.arrayContaining(['cmd', 'kind', 'grid', 'tpl']))
    expect(names).not.toContain('map')
  })

  it('shows the aggregation parameters of the selected function and not when none is selected', async () => {
    const set = { value: 2, name: 'Sum', description: '', orderSensitive: false, parameters: [] }
    const parameters = editor(
      'aggregationParameters',
      { parameters: 'params' },
      { reads: { function: 'fn' }, parameterSets: [set] },
    )

    harness = await mountWith(EditorField, props(parameters, { fn: 9 }))
    expect(harness.byTestId('editor-aggregationParameters')).toBeNull()
    harness.unmount()

    harness = await mountWith(EditorField, props(parameters, { fn: 2, params: { alpha: 1 } }))
    expect(
      JSON.parse(harness.byTestId('stub-parameters')!.getAttribute('data-set')!),
    ).toMatchObject({ value: 2 })
    expect(
      JSON.parse(harness.byTestId('stub-parameters')!.getAttribute('data-model-value')!),
    ).toEqual({ alpha: 1 })
  })

  it('writes changed aggregation parameters and stores none as null', async () => {
    const set = { value: 2, name: 'Sum', description: '', orderSensitive: false, parameters: [] }
    const parameters = editor(
      'aggregationParameters',
      { parameters: 'params' },
      { reads: { function: 'fn' }, parameterSets: [set] },
    )

    sent.value = { alpha: 2 }
    harness = await mountWith(EditorField, props(parameters, { fn: 2, params: { alpha: 1 } }), [
      'change',
    ])
    harness.byTestId('stub-parameters')!.click()
    expect(harness.mounted.emitted.change).toEqual([['params', { alpha: 2 }]])
    harness.unmount()

    sent.value = { alpha: 1 }
    harness = await mountWith(EditorField, props(parameters, { fn: 2, params: { alpha: 1 } }), [
      'change',
    ])
    harness.byTestId('stub-parameters')!.click()
    expect(harness.mounted.emitted.change).toBeUndefined()
  })

  const exhaustive = editor(
    'exhaustiveFilter',
    { filterJson: 'filterJson' },
    { reads: { source: 'src', csv: 'csv', json: 'jsn' } },
  )

  it('shows the exhaustive filter builder for the model and writes the filter rules alone', async () => {
    sent.value = { filterJson: '{"a":1}', valid: true }
    harness = await mountWith(EditorField, props(exhaustive), ['change'])

    expect(
      JSON.parse(harness.byTestId('stub-exhaustive-filter')!.getAttribute('data-source')!),
    ).toEqual({ kind: 'model', modelId: 3 })

    harness.byTestId('stub-exhaustive-filter')!.click()

    expect(harness.mounted.emitted.change).toContainEqual(['filterJson', '{"a":1}'])
    expect(
      harness.mounted.emitted.change!.every((call) => (call as unknown[])[0] === 'filterJson'),
    ).toBe(true)
  })

  it('settles the normalised filter rules without marking the record changed', async () => {
    const settled = vi.fn()

    sent.value = { filterJson: '{"normalised":true}', valid: true }
    harness = await mountWith(
      EditorField,
      props(exhaustive, { filterJson: '{ "stored": true }' }),
      ['change'],
      [{ install: (app) => app.provide(editorSettleKey, settled) }],
    )
    const stub = harness.byTestId('stub-exhaustive-filter')!

    sent.only = 'settle'
    stub.click()

    expect(settled).toHaveBeenCalledWith([['filterJson', '{"normalised":true}']])
    expect(harness.mounted.emitted.change).toBeUndefined()
  })

  it('lists the errors of a claimed field under the editor and carries its id for focus', async () => {
    const withField = {
      ...model,
      fields: [{ name: 'filterJson' }],
    } as unknown as FormModel

    harness = await mountWith(EditorField, {
      ...props(exhaustive),
      model: withField,
      errors: { filterJson: ['Rebuild the filter.'], name: ['Not claimed.'] },
    })

    const root = harness.byTestId('editor-exhaustiveFilter')!

    expect(root.id).toBe('filterJson')
    expect(root.getAttribute('tabindex')).toBe('-1')
    expect(harness.byTestId('editor-errors')?.textContent).toContain('Rebuild the filter.')
    expect(root.textContent).not.toContain('Not claimed.')
  })

  it('locks the child of a code editor without making it inert, so its text can still be selected and copied', async () => {
    const kinds: [FormEditor, string][] = [
      [editor('caseSql', { sql: 'sql' }), 'stub-case-sql'],
      [editor('caseTemplate', { html: 'html' }), 'stub-case-template'],
      [editor('datasource', {}), 'stub-datasource'],
      [editor('ruleBuilder', {}, { parseType: 5 }), 'stub-rule'],
    ]

    for (const [subject, stub] of kinds) {
      for (const extra of [{ locked: true }, { disabled: true }]) {
        harness = await mountWith(EditorField, props(subject, {}, extra))
        expect(harness.byTestId(`editor-${subject.kind}`)?.hasAttribute('inert')).toBe(false)
        expect(harness.byTestId(stub)?.getAttribute('data-locked')).toBe('true')
        harness.unmount()
      }

      harness = await mountWith(EditorField, props(subject))
      expect(harness.byTestId(stub)?.getAttribute('data-locked')).toBe('false')
      harness.unmount()
    }

    harness = undefined
  })

  it('makes an editor with no text to copy inert when it is locked or disabled', async () => {
    harness = await mountWith(
      EditorField,
      props(
        editor('caseFilter', { select: 'selectJson', filter: 'filterJson' }),
        {},
        { locked: true },
      ),
    )
    expect(harness.byTestId('editor-caseFilter')?.hasAttribute('inert')).toBe(true)
    harness.unmount()

    harness = await mountWith(
      EditorField,
      props(editor('caseFilter', { select: 'selectJson', filter: 'filterJson' })),
    )
    expect(harness.byTestId('editor-caseFilter')?.hasAttribute('inert')).toBe(false)
  })

  const outcome = (values: Record<string, unknown>, extra: Record<string, unknown> = {}) =>
    mountWith(
      EditorField,
      props(editor('outcome', { decline: 'decline', hold: 'hold' }), values, extra),
      ['change'],
    )

  const choice = (name: string) => harness!.byTestId(`outcome-${name}`) as HTMLInputElement

  it.each([
    [false, false, 'none'],
    [true, false, 'decline'],
    [false, true, 'hold'],
    [true, true, 'decline'],
  ])('shows decline %s and hold %s as the one outcome %s', async (decline, hold, chosen) => {
    harness = await outcome({ decline, hold })

    const checked = ['none', 'decline', 'hold'].filter((name) => choice(name).checked)

    expect(checked).toEqual([chosen])
  })

  it('turns decline off when hold is chosen', async () => {
    harness = await outcome({ decline: true, hold: false })

    choice('hold').click()

    expect(harness.mounted.emitted.change).toEqual([
      ['decline', false],
      ['hold', true],
    ])
  })

  it('turns both off when none is chosen', async () => {
    harness = await outcome({ decline: false, hold: true })

    choice('none').click()

    expect(harness.mounted.emitted.change).toEqual([['hold', false]])
  })

  it('offers no choice on a locked record', async () => {
    harness = await outcome({ decline: false, hold: false }, { locked: true })

    expect(choice('decline').disabled).toBe(true)
  })
})
