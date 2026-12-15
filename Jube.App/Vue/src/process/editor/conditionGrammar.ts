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

export type ConditionKind =
  | 'or'
  | 'and'
  | 'not'
  | 'empty'
  | 'eq'
  | 'ne'
  | 'lt'
  | 'le'
  | 'gt'
  | 'ge'
  | 'variable'
  | 'text'
  | 'number'
  | 'true'
  | 'false'
  | 'null'

export interface ConditionNode {
  kind: ConditionKind
  value: string
  children: ConditionNode[]
}

export type ConditionCode = 'ConditionNotAllowed' | 'ConditionNotBoolean' | 'VariableReserved'

export class ConditionRefused extends Error {
  constructor(public readonly code: ConditionCode) {
    super(code)
  }
}

export const maximumConditionCharacters = 500
const maximumTokens = 60
const maximumDepth = 8
const maximumNameCharacters = 64
const maximumTextCharacters = 200

const keywords = new Set([
  'and',
  'or',
  'not',
  'empty',
  'eq',
  'ne',
  'lt',
  'le',
  'gt',
  'ge',
  'true',
  'false',
  'null',
  'div',
  'mod',
  'instanceof',
])

const reservedNames = new Set(
  [
    'execution',
    'task',
    'authenticatedUserId',
    'processInstance',
    'processEngine',
    'runtimeService',
    'taskService',
    'repositoryService',
    'historyService',
    'managementService',
    'identityService',
    'formService',
    'caseService',
    'decisionService',
    'T',
    'new',
    'class',
    'instanceof',
    'java',
    'javax',
    'org',
    'com',
    'this',
    'script',
    'env',
    'System',
  ].map((name) => name.toLowerCase()),
)

const platformJubeNames = new Set([
  'jubeInitiator',
  'jubeRunAs',
  'jubeDefinitionVersion',
  'jubeProcessInstance',
])

const namePattern = /^[A-Za-z_][A-Za-z0-9_]*$/
const numberPattern = /^-?[0-9]{1,15}(\.[0-9]{1,6})?$/
const textCharacter = /^[\p{L}\p{Nd} _.:/@+,-]$/u

type TokenKind = 'word' | 'number' | 'text' | 'open' | 'close'

interface Token {
  kind: TokenKind
  value: string
}

function refuse(code: ConditionCode = 'ConditionNotAllowed'): never {
  throw new ConditionRefused(code)
}

function isReserved(name: string): boolean {
  const lower = name.toLowerCase()

  return reservedNames.has(lower) || (lower.startsWith('jube') && !platformJubeNames.has(name))
}

export function isVariableName(name: string): boolean {
  return (
    name.length <= maximumNameCharacters &&
    namePattern.test(name) &&
    !keywords.has(name) &&
    !isReserved(name)
  )
}

function trimmed(text: string): string {
  const space = ' \t\r\n'
  let start = 0
  let end = text.length

  while (start < end && space.includes(text[start]!)) start++
  while (end > start && space.includes(text[end - 1]!)) end--

  return text.slice(start, end)
}

function tokenise(text: string): Token[] {
  if (text.length > maximumConditionCharacters) refuse()

  const tokens: Token[] = []
  let position = 0

  const delimited = (): void => {
    if (position < text.length && !' ()'.includes(text[position]!)) refuse()
  }

  const take = (pattern: RegExp): string => {
    const start = position

    while (position < text.length && pattern.test(text[position]!)) position++

    return text.slice(start, position)
  }

  while (position < text.length) {
    const current = text[position]!

    if (current === ' ') {
      position++
      continue
    }

    if (tokens.length === maximumTokens) refuse()

    if (current === '(' || current === ')') {
      tokens.push({ kind: current === '(' ? 'open' : 'close', value: current })
      position++
    } else if (current === "'") {
      const end = text.indexOf("'", position + 1)

      if (end < 0) refuse()

      const value = text.slice(position + 1, end)

      if (value.length > maximumTextCharacters) refuse()

      for (let index = 0; index < value.length; index++)
        if (!textCharacter.test(value[index]!)) refuse()

      tokens.push({ kind: 'text', value })
      position = end + 1
      delimited()
    } else if (current === '-' || /[0-9]/.test(current)) {
      position++

      const value = current + take(/[0-9.]/)

      if (!numberPattern.test(value)) refuse()

      tokens.push({ kind: 'number', value })
      delimited()
    } else {
      const value = take(/[A-Za-z0-9_]/)

      if (value === '' || value.length > maximumNameCharacters) refuse()

      tokens.push({ kind: 'word', value })
      delimited()
    }
  }

  return tokens
}

function node(kind: ConditionKind, value: string, ...children: ConditionNode[]): ConditionNode {
  return { kind, value, children }
}

function variable(name: string): ConditionNode {
  return isReserved(name) ? refuse('VariableReserved') : node('variable', name)
}

const comparators = new Set(['eq', 'ne', 'lt', 'le', 'gt', 'ge'])

export function parseCondition(source: string): ConditionNode {
  const tokens = tokenise(trimmed(source))
  let position = 0

  if (tokens.length === 0) refuse()

  const at = (word: string): boolean =>
    tokens[position]?.kind === 'word' && tokens[position]?.value === word

  function or(depth: number): ConditionNode {
    let left = and(depth)

    while (at('or')) {
      position++
      left = node('or', 'or', left, and(depth))
    }

    return left
  }

  function and(depth: number): ConditionNode {
    let left = unary(depth)

    while (at('and')) {
      position++
      left = node('and', 'and', left, unary(depth))
    }

    return left
  }

  function unary(depth: number): ConditionNode {
    if (at('not')) {
      position++

      return node('not', 'not', unary(depth))
    }

    if (!at('empty')) return comparison(depth)

    position++

    const next = tokens[position]

    if (next === undefined || next.kind !== 'word' || keywords.has(next.value)) refuse()

    position++

    return node('empty', 'empty', variable(next.value))
  }

  function comparison(depth: number): ConditionNode {
    const left = operand(depth)
    const next = tokens[position]

    if (next === undefined || next.kind !== 'word' || !comparators.has(next.value)) return left

    position++

    return node(next.value as ConditionKind, next.value, left, operand(depth))
  }

  function operand(depth: number): ConditionNode {
    const token = tokens[position++]

    if (token === undefined || token.kind === 'close') refuse()

    if (token.kind === 'text') return node('text', token.value)

    if (token.kind === 'number') return node('number', token.value)

    if (token.kind === 'open') {
      if (depth === maximumDepth) refuse()

      const inner = or(depth + 1)

      if (tokens[position]?.kind !== 'close') refuse()

      position++

      return inner
    }

    if (token.value === 'true' || token.value === 'false' || token.value === 'null')
      return node(token.value, token.value)

    return keywords.has(token.value) ? refuse() : variable(token.value)
  }

  const result = or(0)

  if (position !== tokens.length) refuse()

  if (result.kind === 'text' || result.kind === 'number' || result.kind === 'null')
    refuse('ConditionNotBoolean')

  return result
}

export function conditionProblem(source: string): ConditionCode | null {
  try {
    parseCondition(source)

    return null
  } catch (error) {
    if (error instanceof ConditionRefused) return error.code

    throw error
  }
}

export function comparisonOf(source: string): { variable: string; value: string } | null {
  let tree: ConditionNode

  try {
    tree = parseCondition(source)
  } catch (error) {
    if (error instanceof ConditionRefused) return null

    throw error
  }

  const queue = [tree]

  while (queue.length > 0) {
    const current = queue.shift()!
    const [left, right] = current.children

    if (current.kind === 'eq' && left?.kind === 'variable' && right?.kind === 'text')
      return { variable: left.value, value: right.value }

    queue.push(...current.children)
  }

  return null
}
