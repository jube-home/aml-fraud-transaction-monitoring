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
import { filtersFromCompletions } from '../filters'
import { ruleText, validateRules } from '../ruleText'
import type { BuilderGroup, BuilderOperator, Completion, FieldDataType } from '../types'
import catalogue from './operatorCatalogue.snapshot.json'
import fixture from './builderParityFixture.json'

interface ParityCase {
  id: string
  rules: BuilderGroup
  text: string | null
  valid: boolean
}

function context() {
  const completions: Completion[] = Object.entries(fixture.fields).map(([name, dataType]) => ({
    name,
    value: name,
    meta: dataType,
    score: 1,
    dataType: dataType as FieldDataType,
    group: name.split('.')[0]!,
  }))

  return filtersFromCompletions(completions, catalogue as BuilderOperator[]).context
}

function render(group: BuilderGroup): string | null {
  const built = context()

  if (validateRules(built, group)) return null

  try {
    return ruleText(built, group)
  } catch {
    return null
  }
}

const cases = fixture.cases as unknown as ParityCase[]

describe('builder parity fixture', () => {
  it('holds the rows both runners share', () => {
    expect(cases.length).toBeGreaterThanOrEqual(96)
    expect(new Set(cases.map((c) => c.id)).size).toBe(cases.length)
  })

  it.each(cases.map((c) => [c.id, c] as const))('%s renders as the server translates', (_, row) => {
    expect(render(row.rules)).toBe(row.valid ? row.text : null)
  })

  it('accepts two hundred rules and refuses two hundred and one', () => {
    const rule = { id: 'Payload.Amount', operator: 'greater', value: '1' }
    const many = (count: number): BuilderGroup => ({
      condition: 'AND',
      rules: Array.from({ length: count }, () => rule),
    })

    expect(render(many(200))).not.toBeNull()
    expect(render(many(201))).toBeNull()
  })
})
