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

import type {
  ArgumentKind,
  BuilderGroup,
  BuilderOperator,
  BuilderRule,
  OperatorArgument,
  RuleContext,
} from './types'

export const emptyRuleText = 'Return False'
export const maximumDepth = 8
export const maximumRules = 200
const maximumNumber = 1e15
const minimumNumber = 1e-15
const int64Minimum = -(2n ** 63n)
const int64Maximum = 2n ** 63n - 1n
const isoPattern =
  /^(\d{4})-(\d{2})-(\d{2})(?:[T ](\d{2}):(\d{2})(?::(\d{2})(?:\.(\d+))?)?)?(Z|z|[+-]\d{2}:?\d{2})?$/
const refusedQuotes = /[\u201C\u201D\uFF02]/

const decimalNumber = /^[+-]?(\d+\.?\d*|\.\d+)([eE][+-]?\d+)?$/

export function operatorOf(context: RuleContext, type: string): BuilderOperator | undefined {
  return context.operators.find((operator) => operator.type === type)
}

export function argumentKind(
  argument: OperatorArgument,
  dataType: string | undefined,
): ArgumentKind {
  if (argument.kind !== 'value') return argument.kind

  switch (dataType) {
    case 'integer':
      return 'integer'
    case 'double':
      return 'number'
    case 'datetime':
      return 'date'
    case 'string':
      return 'text'
    case 'boolean':
      return 'boolean'
    default:
      return 'field'
  }
}

export function referableTypes(kind: ArgumentKind, dataType: string | undefined): string[] {
  switch (kind) {
    case 'list':
      return ['list']
    case 'field':
      return dataType === 'list' ? ['string'] : dataType ? [dataType] : []
    case 'number':
      return ['double', 'integer']
    case 'integer':
      return ['integer']
    case 'date':
      return ['datetime']
    default:
      return []
  }
}

export function fieldsOfTypes(context: RuleContext, types: string[]): string[] {
  return Object.keys(context.fieldTypes)
    .filter((id) => types.includes(context.fieldTypes[id]!))
    .sort()
}

export function operatorsFor(operators: BuilderOperator[], dataType: string): string[] {
  return operators.filter((operator) => operator.applyTo.includes(dataType)).map((o) => o.type)
}

export function argumentItems(argument: OperatorArgument, value: unknown): string[] {
  if (!argument.many) return [value as string]

  const raw = Array.isArray(value) ? value : String(value ?? '').split(',')

  return raw.map((item) => String(item).trim()).filter((item) => item.length > 0)
}

function daysInMonth(year: number, month: number): number {
  const date = new Date(Date.UTC(2000, month, 0))

  date.setUTCFullYear(year, month, 0)

  return date.getUTCDate()
}

function pad(value: number, width: number): string {
  return String(value).padStart(width, '0')
}

export function isoDate(text: string): string | null {
  const match = isoPattern.exec(String(text).trim())

  if (!match) return null

  const part = (index: number): number => (match[index] ? Number.parseInt(match[index]!, 10) : 0)
  const [year, month, day, hour, minute, second] = [1, 2, 3, 4, 5, 6].map(part) as [
    number,
    number,
    number,
    number,
    number,
    number,
  ]
  const milliseconds = match[7] ? Number.parseInt(match[7].padEnd(3, '0').slice(0, 3), 10) : 0

  if (year < 1 || month < 1 || month > 12 || day < 1 || day > daysInMonth(year, month)) return null
  if (hour > 23 || minute > 59 || second > 59) return null

  let offsetMinutes = 0
  const zone = match[8] ?? ''

  if (zone.length > 1) {
    const digits = zone.replace(':', '')
    const hours = Number.parseInt(digits.slice(1, 3), 10)
    const minutes = Number.parseInt(digits.slice(3, 5), 10)

    if (hours > 14 || minutes > 59) return null

    offsetMinutes = (hours * 60 + minutes) * (digits[0] === '-' ? -1 : 1)
  }

  const date = new Date(Date.UTC(2000, 0, 1, hour, minute, second, milliseconds))

  date.setUTCFullYear(year, month - 1, day)
  date.setTime(date.getTime() - offsetMinutes * 60000)

  const utcYear = date.getUTCFullYear()

  if (utcYear < 1 || utcYear > 9999) return null

  const fraction = date.getUTCMilliseconds()
  const fractionText = fraction === 0 ? '' : '.' + pad(fraction, 3).replace(/0+$/, '')

  return (
    `${pad(utcYear, 4)}-${pad(date.getUTCMonth() + 1, 2)}-${pad(date.getUTCDate(), 2)}` +
    `T${pad(date.getUTCHours(), 2)}:${pad(date.getUTCMinutes(), 2)}:${pad(date.getUTCSeconds(), 2)}` +
    `${fractionText}Z`
  )
}

export function plainNumber(value: number): string {
  if (value === 0) return '0'

  const shortest = String(value)
  const exponentAt = shortest.search(/[eE]/)

  if (exponentAt < 0) return shortest

  const negative = shortest.startsWith('-')
  const mantissa = shortest.slice(negative ? 1 : 0, exponentAt)
  const exponent = Number.parseInt(shortest.slice(exponentAt + 1), 10)
  const point = mantissa.indexOf('.')
  const digits = mantissa.replace('.', '')
  const position = (point < 0 ? mantissa.length : point) + exponent
  let plain: string

  if (position <= 0) plain = '0.' + '0'.repeat(-position) + digits
  else if (position >= digits.length) plain = digits + '0'.repeat(position - digits.length)
  else plain = digits.slice(0, position) + '.' + digits.slice(position)

  return (negative ? '-' : '') + plain
}

function withinNumberRange(value: number): boolean {
  const magnitude = Math.abs(value)

  return (
    Number.isFinite(value) &&
    (magnitude === 0 || (magnitude <= maximumNumber && magnitude >= minimumNumber))
  )
}

function withinInt64(text: string): boolean {
  const value = BigInt(text)

  return value >= int64Minimum && value <= int64Maximum
}

function hasControlCharacter(text: string): boolean {
  return [...text].some((character) => {
    const code = character.charCodeAt(0)

    return code <= 0x1f || (code >= 0x7f && code <= 0x9f)
  })
}

export type ItemErrorCode =
  | 'needed'
  | 'integer'
  | 'number'
  | 'date'
  | 'list'
  | 'field'
  | 'controlCharacters'
  | 'quotes'
  | 'boolean'
  | 'tooMany'
  | 'mixed'
  | 'extra'

export function itemError(
  context: RuleContext,
  kind: ArgumentKind,
  dataType: string | undefined,
  item: unknown,
): ItemErrorCode | null {
  const text = String(item ?? '').trim()

  if (text.length === 0) return 'needed'

  if (fieldsOfTypes(context, referableTypes(kind, dataType)).includes(text)) return null

  switch (kind) {
    case 'integer':
      return /^[+-]?\d+$/.test(text) && withinInt64(text) ? null : 'integer'
    case 'number':
      return decimalNumber.test(text) && withinNumberRange(Number(text)) ? null : 'number'
    case 'date':
      return isoDate(text) ? null : 'date'
    case 'list':
      return 'list'
    case 'field':
      return 'field'
    case 'text':
      if (hasControlCharacter(text)) return 'controlCharacters'

      return refusedQuotes.test(text) ? 'quotes' : null
    case 'boolean':
      return text === 'True' || text === 'False' ? null : 'boolean'
    default:
      return null
  }
}

export interface ArgumentFailure {
  argument: string
  code: ItemErrorCode
}

export function validateRuleValue(
  context: RuleContext,
  operator: BuilderOperator,
  fieldId: string,
  value: unknown,
): ArgumentFailure | null {
  const dataType = context.fieldTypes[fieldId]

  if (operator.arguments.length === 0) {
    const blank =
      value === undefined ||
      value === null ||
      value === '' ||
      (Array.isArray(value) && value.length === 0)

    return blank ? null : { argument: operator.label, code: 'extra' }
  }

  const inputs = operator.arguments.length === 1 ? [value] : ((value as unknown[]) ?? [])

  for (const [index, argument] of operator.arguments.entries()) {
    const kind = argumentKind(argument, dataType)
    const items = argumentItems(argument, inputs[index])

    if (items.length === 0) return { argument: argument.name, code: 'needed' }
    if (items.length > maximumRules) return { argument: argument.name, code: 'tooMany' }

    for (const item of items) {
      const code = itemError(context, kind, dataType, item)

      if (code) return { argument: argument.name, code }
    }

    const referable = fieldsOfTypes(context, referableTypes(kind, dataType))
    const references = items.filter((item) => referable.includes(String(item).trim())).length

    if (references > 0 && references < items.length)
      return { argument: argument.name, code: 'mixed' }
  }

  return null
}

export type StructureErrorCode =
  | 'tooDeep'
  | 'tooManyRules'
  | 'emptyGroup'
  | 'unknownField'
  | 'unknownOperator'
  | 'operatorNotForType'

export interface StructureFailure {
  code: StructureErrorCode | ItemErrorCode
  field?: string
  argument?: string
}

export function validateRules(context: RuleContext, group: BuilderGroup): StructureFailure | null {
  let count = 0

  function walk(node: BuilderGroup, depth: number): StructureFailure | null {
    if (depth > maximumDepth) return { code: 'tooDeep' }
    if (!Array.isArray(node.rules) || node.rules.length === 0) return { code: 'emptyGroup' }

    for (const child of node.rules) {
      if (isGroup(child)) {
        const failure = walk(child, depth + 1)

        if (failure) return failure

        continue
      }

      count++

      if (count > maximumRules) return { code: 'tooManyRules' }

      const dataType = context.fieldTypes[child.id]

      if (!dataType) return { code: 'unknownField', field: child.id }

      const operator = operatorOf(context, child.operator)

      if (!operator) return { code: 'unknownOperator', field: child.id }
      if (!operator.applyTo.includes(dataType))
        return { code: 'operatorNotForType', field: child.id }

      const failure = validateRuleValue(context, operator, child.id, child.value)

      if (failure) return { code: failure.code, field: child.id, argument: failure.argument }
    }

    return null
  }

  return walk(group, 1)
}

export function quote(text: string): string {
  return '"' + String(text).split('"').join('""') + '"'
}

export function literal(
  context: RuleContext,
  kind: ArgumentKind,
  dataType: string | undefined,
  item: unknown,
): string {
  const text = String(item).trim()

  if (fieldsOfTypes(context, referableTypes(kind, dataType)).includes(text)) return text

  switch (kind) {
    case 'integer':
      return /^[+-]?\d+$/.test(text) ? String(BigInt(text)) : String(Number.parseInt(text, 10))
    case 'number':
      return plainNumber(Number(text))
    case 'date':
      return quote(isoDate(text) ?? text) + '.ToIsoDateTime()'
    case 'boolean':
      return text === 'True' ? 'True' : 'False'
    case 'list':
    case 'field':
      return text
    default:
      return quote(String(item))
  }
}

function isGroup(node: BuilderRule | BuilderGroup): node is BuilderGroup {
  return 'rules' in node && Array.isArray(node.rules)
}

function isBlank(value: unknown): boolean {
  return value === undefined || value === null || value === ''
}

function renderedArguments(
  context: RuleContext,
  operator: BuilderOperator,
  dataType: string | undefined,
  value: unknown,
  lenient: boolean,
): string {
  const inputs = operator.arguments.length === 1 ? [value] : ((value as unknown[]) ?? [])

  return operator.arguments
    .map((argument, index) => {
      const kind = argumentKind(argument, dataType)
      const given = inputs[index]
      const items = lenient && isBlank(given) ? [] : argumentItems(argument, given)

      return items.map((item) => literal(context, kind, dataType, item)).join(', ')
    })
    .join(', ')
}

export function ruleExpression(
  context: RuleContext,
  rule: BuilderRule,
  lenient = false,
): string | null {
  const operator = operatorOf(context, rule.operator)

  if (!operator) {
    if (lenient) return null

    throw new Error(`Unknown operator ${rule.operator}`)
  }

  if (lenient && !rule.id) return null

  const rendered = renderedArguments(
    context,
    operator,
    context.fieldTypes[rule.id],
    rule.value,
    lenient,
  )

  return rule.id + operator.template.split('?').join(rendered)
}

export function groupExpression(
  context: RuleContext,
  group: BuilderGroup,
  lenient = false,
): string {
  const parts = group.rules
    .map((node) => {
      if (!isGroup(node)) return ruleExpression(context, node, lenient)

      const inner = groupExpression(context, node, lenient)

      if (inner === '' && !lenient) throw new Error('Empty group')

      return inner === '' ? null : '( ' + inner + ' ) '
    })
    .filter((part): part is string => part !== null)

  const expression = parts.join(' ' + group.condition + ' ')

  return group.not && expression !== '' ? 'NOT ( ' + expression + ' )' : expression
}

export function ruleText(context: RuleContext, rules: BuilderGroup, lenient = false): string {
  const expression = groupExpression(context, rules, lenient)

  if (lenient && expression === '') return ''

  return 'If (' + expression + ') Then\n  Return True\nEnd If'
}

export function dropUnknownFields(
  group: BuilderGroup,
  known: (id: string) => boolean,
): { group: BuilderGroup; dropped: string[] } {
  const dropped: string[] = []

  function strip(node: BuilderGroup): BuilderGroup {
    return {
      ...node,
      rules: node.rules
        .filter((child) => {
          if (isGroup(child)) return true
          if (known(child.id)) return true

          dropped.push(child.id)

          return false
        })
        .map((child) => (isGroup(child) ? strip(child) : child)),
    }
  }

  return { group: strip(group), dropped }
}
