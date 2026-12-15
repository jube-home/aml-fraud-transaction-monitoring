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

vi.mock('../FilterBuilderIsland.vue', async () => {
  const { defineComponent, h, onMounted } = await import('vue')

  return {
    default: defineComponent({
      props: {
        initialRules: { type: null, default: undefined },
        filters: { type: null, default: undefined },
        operators: { type: null, default: undefined },
        testId: { type: String, default: 'island' },
      },
      emits: ['ready', 'change', 'restoreFailed', 'loadFailed'],
      setup(props, { emit, expose }) {
        expose({
          getRules: () => props.initialRules ?? { condition: 'AND', rules: [] },
          getSql: () => null,
          hasRules: () =>
            ((props.initialRules as { rules?: unknown[] } | undefined)?.rules ?? []).length > 0,
          validate: () => true,
          validationMessages: () => [],
          focusFirstError: () => undefined,
        })
        onMounted(() => emit('ready'))

        return () =>
          h('button', {
            type: 'button',
            'data-testid': `stub-${props.testId}`,
            'data-initial': JSON.stringify(props.initialRules ?? null),
            onClick: () => emit('change'),
          })
      },
    }),
  }
})

import CaseFilterBuilder from '../CaseFilterBuilder.vue'
import ExhaustiveFilterBuilder from '../ExhaustiveFilterBuilder.vue'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

const amount = {
  name: 'Amount',
  value: 'Amount',
  meta: 'double',
  score: 1,
  dataType: 'double',
  group: 'Payload',
  field: 'Amount',
}

function settled(opened: Harness): Record<string, unknown> {
  return opened.mounted.emitted.settle!.at(-1)![0] as Record<string, unknown>
}

afterEach(() => {
  harness?.unmount()
  api?.restore()
})

const goneFilter = JSON.stringify({
  condition: 'OR',
  rules: [
    { id: 'Gone', field: 'Gone', type: 'double', operator: 'greater', value: 1 },
    { id: 'Amount', field: 'Amount', type: 'double', operator: 'greater', value: 2 },
  ],
})

const failures = [
  ['an unknown field', goneFilter],
  ['malformed JSON', '{"condition":'],
  ['JSON null', 'null'],
  ['a JSON array', '[1,2]'],
] as const

describe('the exhaustive filter fails open (G, decision 8)', () => {
  async function open(filterJson: string): Promise<Harness> {
    api = stubApi([['GET', /Completions/, () => ({ status: 200, body: [amount] })]])
    harness = await mountWith(
      ExhaustiveFilterBuilder,
      { source: { kind: 'model', modelId: 1 }, initialValue: { filterJson } },
      ['change', 'settle'],
    )
    await harness.settle()

    return harness
  }

  it.each(failures)('keeps the stored filter for %s and says so', async (_, stored) => {
    const opened = await open(stored)

    expect(opened.byTestId('filter-builder-warning')).not.toBeNull()
    expect(settled(opened).filterJson).toBe(stored)
  })

  it('replaces the stored filter only once the writer edits it', async () => {
    const opened = await open(goneFilter)

    opened.byTestId('stub-where-builder')!.click()
    await new Promise((resolve) => setTimeout(resolve, 700))

    const changed = opened.mounted.emitted.change!.at(-1)![0] as { filterJson: string }

    expect(changed.filterJson).not.toBe(goneFilter)
    expect(changed.filterJson).not.toContain('Gone')
  })

  it('keeps a clean stored filter as the builder reads it', async () => {
    const clean = JSON.stringify({
      condition: 'AND',
      rules: [{ id: 'Amount', operator: 'greater', value: 2 }],
    })
    const opened = await open(clean)

    expect(opened.byTestId('filter-builder-warning')).toBeNull()
    expect(JSON.parse(settled(opened).filterJson as string)).toEqual(JSON.parse(clean))
  })
})

describe('the case filter fails open (G, decision 8)', () => {
  async function open(
    filterJson: string,
    selectJson = '{"condition":"AND","rules":[]}',
  ): Promise<Harness> {
    api = stubApi([
      ['GET', /Completions/, () => ({ status: 200, body: [amount] })],
      ['GET', /CaseWorkflowStatus/, () => ({ status: 200, body: [] })],
    ])
    harness = await mountWith(
      CaseFilterBuilder,
      { caseWorkflow: { kind: 'id', value: 1 }, initialValue: { filterJson, selectJson } },
      ['change', 'settle'],
    )
    await harness.settle()

    return harness
  }

  it.each(failures)(
    'keeps both stored parts for %s in the where and says so',
    async (_, stored) => {
      const opened = await open(stored)

      expect(opened.byTestId('filter-builder-warning')).not.toBeNull()
      expect(settled(opened).filterJson).toBe(stored)
      expect(settled(opened).selectJson).toBe('{"condition":"AND","rules":[]}')
    },
  )

  it('keeps the stored order for an unknown field in the select', async () => {
    const select = JSON.stringify({
      condition: 'AND',
      rules: [{ id: 'Gone', operator: 'order', value: 'asc' }],
    })
    const opened = await open('{"condition":"AND","rules":[]}', select)

    expect(settled(opened).selectJson).toBe(select)
  })
})
