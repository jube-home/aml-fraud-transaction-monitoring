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

import { afterEach, describe, expect, it, vi } from 'vitest'
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import { useConfirmStore } from '../../stores/confirm'

vi.mock('../RuleBuilderIsland.vue', async () =>
  (await import('./editorFieldStubs')).editorStub('stub-island', ['ready', 'change']),
)
vi.mock('../RuleCoder.vue', async () =>
  (await import('./editorFieldStubs')).editorStub('stub-coder', ['update:modelValue']),
)

import BuilderCoder from '../BuilderCoder.vue'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

const storedText = 'If (Payload.Gone > 1) Then\n  Return True\nEnd If'
const amount = {
  name: 'Payload.Amount',
  value: 'Payload.Amount',
  meta: 'double',
  score: 1,
  dataType: 'double',
  group: 'Payload',
}

async function open(initialValue: Record<string, unknown>): Promise<Harness> {
  api = stubApi([
    ['POST', /./, () => ({ status: 200, body: { message: 'Compiled', errorSpans: [] } })],
    ['GET', /Completions|completions/, () => ({ status: 200, body: [amount] })],
  ])
  harness = await mountWith(
    BuilderCoder,
    { parseType: 5, entityAnalysisModelId: 1, initialValue },
    ['change', 'settle'],
  )
  await harness.settle()

  return harness
}

function lastValue(opened: Harness): Record<string, unknown> {
  const all = [...(opened.mounted.emitted.settle ?? []), ...(opened.mounted.emitted.change ?? [])]

  return all.at(-1)![0] as Record<string, unknown>
}

function coderText(opened: Harness): string {
  return JSON.parse(opened.byTestId('stub-coder')!.getAttribute('data-model-value')!) as string
}

afterEach(() => {
  harness?.unmount()
  api?.restore()
})

const gone = JSON.stringify({
  condition: 'AND',
  rules: [
    { id: 'Payload.Gone', operator: 'greater', value: '1' },
    { id: 'Payload.Amount', operator: 'greater', value: '2' },
  ],
})

describe('BuilderCoder fails open on a stored rule it cannot rebuild (D10, decision 8)', () => {
  it('F-17 opens a rule naming a removed field under coder control with its stored text and a notice', async () => {
    const opened = await open({ ruleType: 1, ruleTextBuilder: storedText, ruleJsonBuilder: gone })

    expect(opened.byTestId('builder-locked')).not.toBeNull()
    expect(opened.byTestId('builder-warning')?.textContent).toContain('Payload.Gone')
    expect(coderText(opened)).toBe(storedText)

    const value = lastValue(opened)

    expect(value.ruleTextBuilder).toBe(storedText)
    expect(value.ruleJsonBuilder).toBe(gone)
    expect(value.ruleTextCoder).toBe(storedText)
  })

  it('F-18 keeps the stored rule when every field is unknown', async () => {
    const all = JSON.stringify({
      condition: 'OR',
      rules: [{ id: 'Payload.Gone', operator: 'greater', value: '1' }],
    })
    const opened = await open({ ruleType: 1, ruleTextBuilder: storedText, ruleJsonBuilder: all })

    expect(lastValue(opened).ruleJsonBuilder).toBe(all)
    expect(coderText(opened)).toBe(storedText)
  })

  it('F-19 keeps the stored rule when the unknown field is inside a nested group', async () => {
    const nested = JSON.stringify({
      condition: 'AND',
      rules: [
        { id: 'Payload.Amount', operator: 'greater', value: '2' },
        { condition: 'OR', rules: [{ id: 'Payload.Gone', operator: 'greater', value: '1' }] },
      ],
    })
    const opened = await open({ ruleType: 1, ruleTextBuilder: storedText, ruleJsonBuilder: nested })

    expect(opened.byTestId('builder-warning')?.textContent).toContain('Payload.Gone')
    expect(lastValue(opened).ruleJsonBuilder).toBe(nested)
  })

  it.each([
    ['F-20 malformed JSON', '{"condition":'],
    ['F-21 JSON null', 'null'],
    ['F-22 a JSON array', '[1, 2]'],
  ])('%s keeps the stored text and says so', async (_, json) => {
    const opened = await open({ ruleType: 1, ruleTextBuilder: storedText, ruleJsonBuilder: json })

    expect(opened.byTestId('builder-warning')).not.toBeNull()
    expect(coderText(opened)).toBe(storedText)
    expect(lastValue(opened).ruleTextBuilder).toBe(storedText)
    expect(lastValue(opened).ruleJsonBuilder).toBe(json)
  })
})

describe('Reset asks first (decision 4)', () => {
  it('F-13 leaves the code alone when the writer keeps it, and rebuilds when the writer resets', async () => {
    const opened = await open({ ruleType: 2, ruleTextCoder: 'Return True' })
    const confirm = useConfirmStore(opened.pinia)

    opened.byTestId('builder-reset')!.click()
    await opened.settle()

    expect(confirm.request?.title).toBe('Reset the code?')

    confirm.answer(false)
    await opened.settle()

    expect(opened.byTestId('builder-locked')).not.toBeNull()
    expect(coderText(opened)).toBe('Return True')

    opened.byTestId('builder-reset')!.click()
    await opened.settle()
    confirm.answer(true)
    await opened.settle()

    expect(opened.byTestId('builder-locked')).toBeNull()
    expect(coderText(opened)).not.toBe('Return True')
  })
})

describe('the saved value (D18, F-31..34)', () => {
  it('F-34 stores the empty rule text for an empty builder', async () => {
    const opened = await open({ ruleType: 1, ruleTextCoder: '' })

    expect(lastValue(opened).ruleType).toBe(1)
    expect(typeof lastValue(opened).ruleTextBuilder).toBe('string')
    expect(lastValue(opened).ruleTextBuilder).not.toBe('')
  })

  it('F-32 emits nothing when read only', async () => {
    api = stubApi([['GET', /./, () => ({ status: 200, body: [] })]])
    harness = await mountWith(
      BuilderCoder,
      {
        parseType: 5,
        entityAnalysisModelId: 1,
        readonly: true,
        initialValue: { ruleType: 2, ruleTextCoder: 'Return True' },
      },
      ['change', 'settle'],
    )
    await harness.settle()

    expect(harness.mounted.emitted.change).toBeUndefined()
    expect(harness.mounted.emitted.settle).toBeUndefined()
  })
})
