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

import { existsSync, readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { describe, expect, it } from 'vitest'
import { filtersFromCompletions } from '../filters'
import { islandOperators } from '../islandSettings'
import { groupKeys } from '../labels'
import { argumentKind, ruleExpression, ruleText } from '../ruleText'
import type { BuilderGroup, BuilderOperator, Completion, FieldDataType } from '../types'
import catalogue from './operatorCatalogue.snapshot.json'

const operators = catalogue as BuilderOperator[]
const identity = { t: (key: string) => key, te: () => false }

const samples: Record<string, Record<string, string>> = {
  integer: { integer: '3', number: '0.5', date: '2026-01-01T00:00:00Z', text: 'GB' },
  double: { integer: '3', number: '0.5', date: '2026-01-01T00:00:00Z', text: 'GB' },
  string: { integer: '3', number: '0.5', date: '2026-01-01T00:00:00Z', text: 'GB' },
  datetime: { integer: '3', number: '0.5', date: '2026-01-01T00:00:00Z', text: 'GB' },
  boolean: {
    integer: '3',
    number: '0.5',
    date: '2026-01-01T00:00:00Z',
    text: 'GB',
    boolean: 'True',
  },
}

const fieldOf: Record<string, string> = {
  string: 'Payload.Country',
  integer: 'Payload.Count',
  double: 'Payload.Amount',
  datetime: 'Payload.TxnDate',
  boolean: 'Payload.Flag',
  list: 'List.HighRisk',
}

const otherOf: Record<string, string> = {
  string: 'Payload.Email',
  integer: 'Payload.Other',
  double: 'Payload.Limit',
  datetime: 'Payload.Closed',
  boolean: 'Payload.Shadow',
  list: 'Payload.Country',
}

function completion(name: string, dataType: string): Completion {
  return {
    name,
    value: name,
    meta: dataType,
    score: 1,
    dataType: dataType as FieldDataType,
    group: name.split('.')[0]!,
  }
}

const context = filtersFromCompletions(
  [...Object.entries(fieldOf), ...Object.entries(otherOf)].map(([type, name]) =>
    completion(name, type === 'list' && name.startsWith('Payload') ? 'string' : type),
  ),
  operators,
).context

describe('operator catalogue (C-02)', () => {
  it('has a label, a known group and a template with one placeholder when it takes values', () => {
    for (const operator of operators) {
      expect(operator.label.length, operator.type).toBeGreaterThan(0)
      expect(groupKeys[operator.group], operator.group).toBeDefined()

      const holes = operator.template.split('?').length - 1

      expect(holes, operator.type).toBe(operator.arguments.length > 0 ? 1 : 0)
    }
  })

  it('covers every group the server sends and no group it does not', () => {
    expect(new Set(operators.map((operator) => operator.group))).toEqual(
      new Set(Object.keys(groupKeys)),
    )
  })
})

describe('operator catalogue renders (C-03)', () => {
  const rows = operators.flatMap((operator) =>
    operator.applyTo.map((type) => [operator.type, type, operator] as const),
  )

  it.each(rows)('%s on %s renders without undefined or NaN', (_, type, operator) => {
    const values = operator.arguments.map((argument) => {
      const kind = argumentKind(argument, type)

      if (kind === 'list') return 'List.HighRisk'
      if (kind === 'field') return otherOf[type]!

      return samples[type]?.[kind] ?? samples.string![kind] ?? 'True'
    })
    const value = operator.arguments.length === 1 ? values[0] : values
    const text = ruleExpression(context, { id: fieldOf[type]!, operator: operator.type, value })

    expect(text).not.toMatch(/undefined|\bNaN\b|\[object/)
  })
})

describe('island operator mapping (C-05)', () => {
  it('maps each operator to a QueryBuilder operator in its server group with its argument count', () => {
    const mapped = islandOperators(identity, operators)

    expect(mapped.operators).toHaveLength(operators.length)

    operators.forEach((operator, index) => {
      expect(mapped.operators[index]).toMatchObject({
        type: operator.type,
        optgroup: operator.group,
        nb_inputs: operator.arguments.length,
        multiple: false,
      })
      expect(mapped.operatorLabels[operator.type]).toBe(operator.label)
    })
  })
})

const generatedPath = resolve(__dirname, 'operatorAgreement.generated.json')

describe.runIf(existsSync(generatedPath))(
  'every operator renders as the server translates (C-04)',
  () => {
    const generated = existsSync(generatedPath)
      ? (JSON.parse(readFileSync(generatedPath, 'utf8')) as {
          fields: Record<string, string>
          generated: { operator: string; type: string; rules: BuilderGroup; text: string }[]
        })
      : { fields: {}, generated: [] }
    const generatedContext = filtersFromCompletions(
      Object.entries(generated.fields).map(([name, type]) => completion(name, type)),
      operators,
    ).context

    it('covers every operator and type', () => {
      expect(generated.generated.length).toBeGreaterThan(350)
    })

    it.each(generated.generated.map((row) => [row.operator, row.type, row] as const))(
      '%s on %s',
      (_, __, row) => {
        expect(ruleText(generatedContext, row.rules)).toBe(row.text)
      },
    )
  },
)
