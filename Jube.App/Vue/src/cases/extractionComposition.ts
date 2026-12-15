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

import type { BuilderGroup, BuilderOperator, Completion, FieldDataType } from '../ruleBuilder/types'
import type { SourceField } from './extractionSourceApi'

export const compositionKinds = [0, 1, 2, 3, 4, 5, 6] as const

export const emptyGuid = '00000000-0000-0000-0000-000000000000'

export const maximumParts = 8

export const kind = {
  single: 0,
  firstPresent: 1,
  join: 2,
  calculate: 3,
  cases: 4,
  count: 5,
  list: 6,
}

export type ValueType = 'text' | 'number' | 'date' | 'boolean'

export type OperandKind = 'none' | 'operand' | 'digits' | 'range' | 'length' | 'replacement'

export interface StepDefinition {
  operator: string
  input: ValueType
  output: ValueType
  operand: OperandKind
}

function step(
  operator: string,
  input: ValueType,
  operand: OperandKind = 'none',
  output: ValueType = input,
): StepDefinition {
  return { operator, input, output, operand }
}

export const steps: readonly StepDefinition[] = [
  step('add', 'number', 'operand'),
  step('subtract', 'number', 'operand'),
  step('multiply', 'number', 'operand'),
  step('divide', 'number', 'operand'),
  step('percent_of', 'number', 'operand'),
  step('absolute', 'number'),
  step('round', 'number', 'digits'),
  step('min_with', 'number', 'operand'),
  step('max_with', 'number', 'operand'),
  step('clamp', 'number', 'range'),
  step('from_minor_units', 'number', 'digits'),
  step('upper', 'text'),
  step('lower', 'text'),
  step('trim', 'text'),
  step('left', 'text', 'length'),
  step('right', 'text', 'length'),
  step('keep_last', 'text', 'length'),
  step('replace', 'text', 'replacement'),
  step('length', 'text', 'none', 'number'),
  step('start_of_day', 'date'),
  step('start_of_month', 'date'),
  step('start_of_year', 'date'),
  step('hour_of_day', 'date', 'none', 'number'),
  step('day_of_week', 'date', 'none', 'number'),
  step('days_between', 'date', 'operand', 'number'),
  step('hours_between', 'date', 'operand', 'number'),
]

export interface CompositionStep {
  operator: string
  value?: unknown
  field?: string
}

export interface CompositionCase {
  when: BuilderGroup
  label: string
}

export interface Composition {
  inputs: { id: string }[]
  steps: CompositionStep[]
  cases: CompositionCase[]
  otherwise: string
  separator: string
}

export function emptyComposition(): Composition {
  return { inputs: [], steps: [], cases: [], otherwise: '', separator: ', ' }
}

export function parseComposition(text: unknown): Composition {
  const empty = emptyComposition()

  if (typeof text !== 'string' || !text) return empty

  try {
    const read = JSON.parse(text) as Partial<Composition>

    return {
      inputs: read.inputs ?? [],
      steps: read.steps ?? [],
      cases: read.cases ?? [],
      otherwise: read.otherwise ?? '',
      separator: read.separator ?? ', ',
    }
  } catch {
    return empty
  }
}

export function takesInputs(kindId: number): boolean {
  return kindId !== kind.single && kindId !== kind.cases
}

export function takesSteps(kindId: number): boolean {
  return kindId === kind.firstPresent || kindId === kind.join || kindId === kind.calculate
}

export function serialiseComposition(kindId: number, composition: Composition): string {
  return JSON.stringify({
    ...(takesInputs(kindId)
      ? { inputs: composition.inputs.slice(0, kindId === kind.calculate ? 1 : maximumParts) }
      : {}),
    ...(takesSteps(kindId) && composition.steps.length ? { steps: composition.steps } : {}),
    ...(kindId === kind.cases
      ? {
          cases: composition.cases,
          ...(composition.otherwise ? { otherwise: composition.otherwise } : {}),
        }
      : {}),
    ...(kindId === kind.join ? { separator: composition.separator } : {}),
  })
}

export type MissingReason = 'inputs' | 'steps' | 'operand' | 'cases'

export interface Missing {
  reason: MissingReason
  number: number
}

export function operandProblem(item: CompositionStep): boolean {
  const definition = steps.find((candidate) => candidate.operator === item.operator)

  if (!definition) return true

  const value = item.value
  const whole = (maximum: number) =>
    typeof value === 'number' && Number.isInteger(value) && value >= 0 && value <= maximum

  switch (definition.operand) {
    case 'none':
      return false
    case 'operand':
      if (item.field) return false
      if (definition.input === 'number') return typeof value !== 'number' || !Number.isFinite(value)

      return typeof value !== 'string' || value === ''
    case 'digits':
      return value !== undefined && !whole(definition.operator === 'from_minor_units' ? 6 : 10)
    case 'length':
      return !whole(1000)
    case 'range':
      return !(
        Array.isArray(value) &&
        typeof value[0] === 'number' &&
        typeof value[1] === 'number' &&
        value[0] <= value[1]
      )
    case 'replacement':
      return !(Array.isArray(value) && typeof value[0] === 'string' && value[0] !== '')
  }
}

export function missing(kindId: number, composition: Composition): Missing | null {
  if (kindId === kind.cases) {
    const at = composition.cases.findIndex((item) => !item.label || item.when.rules.length === 0)

    return composition.cases.length === 0 || at >= 0 ? { reason: 'cases', number: at + 1 } : null
  }

  const inputs = composition.inputs.slice(0, kindId === kind.calculate ? 1 : maximumParts)

  if (!inputs.length || inputs.some((input) => !input.id)) return { reason: 'inputs', number: 0 }

  if (!takesSteps(kindId)) return null

  if (kindId === kind.calculate && composition.steps.length === 0) {
    return { reason: 'steps', number: 0 }
  }

  const at = composition.steps.findIndex(operandProblem)

  return at >= 0 ? { reason: 'operand', number: at + 1 } : null
}

export function isComplete(kindId: number, composition: Composition): boolean {
  return missing(kindId, composition) === null
}

export function valueType(dataTypeId: number): ValueType {
  if ([2, 3, 6, 7].includes(dataTypeId)) return 'number'
  if (dataTypeId === 4) return 'date'

  return dataTypeId === 5 ? 'boolean' : 'text'
}

export function typeBefore(
  kindId: number,
  composition: Composition,
  fields: readonly SourceField[],
  index: number,
): ValueType {
  const types = composition.inputs
    .map((input) => fields.find((field) => field.id === input.id))
    .filter((field): field is SourceField => !!field)
    .map((field) => valueType(field.dataTypeId))

  let type: ValueType = 'text'

  if (kindId === kind.calculate) type = types[0] ?? 'number'
  else if (kindId === kind.firstPresent && new Set(types).size === 1) type = types[0]!

  for (const item of composition.steps.slice(0, index)) {
    type = steps.find((definition) => definition.operator === item.operator)?.output ?? type
  }

  return type
}

export function stepsFor(type: ValueType): StepDefinition[] {
  return steps.filter((definition) => definition.input === type)
}

export interface Reconciled {
  composition: Composition
  removed: number
  type: ValueType
}

export function reconcile(
  kindId: number,
  composition: Composition,
  fields: readonly SourceField[],
): Reconciled {
  const chosen = composition.inputs
    .slice(0, kindId === kind.calculate ? 1 : maximumParts)
    .filter((input) => input.id)
  const known = chosen.every((input) => fields.some((field) => field.id === input.id))
  const settled = known && (kindId !== kind.calculate || chosen.length > 0)

  let type = typeBefore(kindId, composition, fields, 0)

  if (!takesSteps(kindId) || !settled) return { composition, removed: 0, type }

  let kept = 0

  for (const item of composition.steps) {
    const definition = steps.find((candidate) => candidate.operator === item.operator)

    if (!definition || definition.input !== type) break

    type = definition.output
    kept++
  }

  const removed = composition.steps.length - kept

  return {
    composition: removed
      ? { ...composition, steps: composition.steps.slice(0, kept) }
      : composition,
    removed,
    type,
  }
}

export function newStep(definition: StepDefinition): CompositionStep {
  const values: Record<OperandKind, unknown> = {
    none: undefined,
    operand: definition.input === 'date' ? '' : 0,
    digits: definition.operator === 'from_minor_units' ? 2 : 0,
    range: [0, 100],
    length: 4,
    replacement: ['', ''],
  }

  return { operator: definition.operator, value: values[definition.operand] }
}

function conditionType(dataTypeId: number): FieldDataType {
  if (dataTypeId === 2) return 'integer'
  if ([3, 6, 7].includes(dataTypeId)) return 'double'
  if (dataTypeId === 4) return 'datetime'

  return dataTypeId === 5 ? 'boolean' : 'string'
}

const every: FieldDataType[] = ['string', 'integer', 'double', 'datetime', 'boolean']
const ordered: FieldDataType[] = ['integer', 'double', 'datetime']

const conditionOperators: Record<string, FieldDataType[]> = {
  equal: every,
  not_equal: every,
  in: ['string', 'integer', 'double'],
  is_null: every,
  is_not_null: every,
  less: ordered,
  less_or_equal: ordered,
  greater: ordered,
  greater_or_equal: ordered,
  between: ordered,
  contains: ['string'],
  begins_with: ['string'],
  ends_with: ['string'],
}

export function operatorsForConditions(operators: readonly BuilderOperator[]): BuilderOperator[] {
  return operators
    .filter((operator) => operator.type in conditionOperators)
    .map((operator) => ({ ...operator, applyTo: conditionOperators[operator.type]! }))
}

export function conditionCompletions(fields: readonly SourceField[]): Completion[] {
  return fields.map((field) => ({
    name: field.id,
    value: field.id,
    meta: field.group,
    score: 0,
    dataType: conditionType(field.dataTypeId),
    group: field.group,
  }))
}
