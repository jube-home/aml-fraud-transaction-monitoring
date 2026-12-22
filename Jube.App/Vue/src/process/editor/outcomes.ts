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

export interface Outcome {
  key: string
  label: string
  needsReason: boolean
}

export interface FormVariable {
  variable: string
  field: string
}

export const maximumOutcomes = 12
export const maximumLabel = 100
export const maximumFormVariables = 20
export const maximumFieldName = 100

export const outcomeKeyPattern = /^[a-z][a-z0-9-]{0,31}$/
export const variableNamePattern = /^[A-Za-z][A-Za-z0-9_]{0,63}$/

const expressionStart = /[$#]\{/

export function parseOutcomes(
  outcomes: string | null | undefined,
  needsReason: string | null | undefined,
): Outcome[] {
  const reasons = new Set(
    (needsReason ?? '')
      .split(',')
      .map((part) => part.trim())
      .filter((part) => part !== ''),
  )

  return (outcomes ?? '')
    .split('|')
    .map((part) => part.trim())
    .filter((part) => part !== '')
    .flatMap((part) => {
      const colon = part.indexOf(':')

      if (colon <= 0) return []

      const key = part.slice(0, colon).trim()

      return [{ key, label: part.slice(colon + 1).trim(), needsReason: reasons.has(key) }]
    })
}

export function serialiseOutcomes(list: Outcome[]): {
  outcomes: string | null
  needsReason: string | null
} {
  const usable = list.filter((outcome) => outcome.key.trim() !== '' && outcome.label.trim() !== '')

  if (usable.length === 0) return { outcomes: null, needsReason: null }

  const reasons = usable
    .filter((outcome) => outcome.needsReason)
    .map((outcome) => outcome.key.trim())

  return {
    outcomes: usable.map((outcome) => `${outcome.key.trim()}:${outcome.label.trim()}`).join('|'),
    needsReason: reasons.length === 0 ? null : reasons.join(','),
  }
}

export type OutcomeIssue = 'key' | 'label' | 'duplicate'

export function outcomeIssue(list: Outcome[], index: number): OutcomeIssue | null {
  const outcome = list[index]

  if (outcome === undefined) return null

  const key = outcome.key.trim()
  const label = outcome.label.trim()

  if (!outcomeKeyPattern.test(key)) return 'key'

  if (list.findIndex((other) => other.key.trim() === key) !== index) return 'duplicate'

  if (
    label === '' ||
    label.length > maximumLabel ||
    label.includes('|') ||
    expressionStart.test(label)
  ) {
    return 'label'
  }

  return null
}

export function suggestKey(label: string): string {
  const slug = label
    .toLowerCase()
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '')
    .replace(/^[0-9-]+/, '')
    .slice(0, 32)
    .replace(/-+$/, '')

  return slug
}

export function parseFormVariables(declared: string | null | undefined): FormVariable[] {
  return (declared ?? '')
    .split('|')
    .map((part) => part.trim())
    .filter((part) => part !== '')
    .flatMap((part) => {
      const equals = part.indexOf('=')

      return equals <= 0
        ? []
        : [{ variable: part.slice(0, equals).trim(), field: part.slice(equals + 1).trim() }]
    })
}

export function serialiseFormVariables(list: FormVariable[]): string | null {
  const usable = list.filter((row) => row.variable.trim() !== '' && row.field.trim() !== '')

  return usable.length === 0
    ? null
    : usable.map((row) => `${row.variable.trim()}=${row.field.trim()}`).join('|')
}

export type FormVariableIssue = 'variable' | 'duplicate' | 'field'

export function formVariableIssue(list: FormVariable[], index: number): FormVariableIssue | null {
  const row = list[index]

  if (row === undefined) return null

  const variable = row.variable.trim()
  const field = row.field.trim()

  if (!variableNamePattern.test(variable) || variable.toLowerCase().startsWith('jube'))
    return 'variable'

  if (list.findIndex((other) => other.variable.trim() === variable) !== index) return 'duplicate'

  if (
    field === '' ||
    field.length > maximumFieldName ||
    field.includes('|') ||
    expressionStart.test(field)
  ) {
    return 'field'
  }

  return null
}

export const formGuidPattern =
  /^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$/
export const formKeyPrefix = 'jube-case-form:'

export function formGuidOf(formKey: string | null | undefined): string {
  return formKey?.startsWith(formKeyPrefix) ? formKey.slice(formKeyPrefix.length) : ''
}

export function formKeyOf(guid: string): string | null {
  const trimmed = guid.trim()

  return trimmed === '' ? null : `${formKeyPrefix}${trimmed}`
}
