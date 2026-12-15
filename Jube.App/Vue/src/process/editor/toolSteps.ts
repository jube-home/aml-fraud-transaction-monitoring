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

import { safeVariable } from './conditions'
import type { ProcessTool } from '../toolApi'
import type { NameValue } from './moddleAccess'

export const toolPrefix = 'jube.tool.'
export const agentGroup = 'Agent step'
export const caseVariable = 'caseId'

export type ParameterSource = 'value' | 'variable' | 'case' | 'choice'

export interface ParameterBinding {
  source: ParameterSource
  value: string
}

export interface ToolGroup {
  name: string
  tools: ProcessTool[]
}

export function toolTopic(name: string): string {
  return `${toolPrefix}${name}`
}

export function toolNameOf(topic: string | null | undefined): string | null {
  const value = (topic ?? '').trim()

  return value.startsWith(toolPrefix) && value.length > toolPrefix.length
    ? value.slice(toolPrefix.length)
    : null
}

export { safeVariable }

export function outcomeVariable(stepId: string): string {
  return `${safeVariable(stepId)}_outcome`
}

export function resultVariable(activityId: string): string {
  return `${safeVariable(activityId)}_result`
}

export function groupTools(tools: ProcessTool[], query: string): ToolGroup[] {
  const words = query
    .toLocaleLowerCase()
    .split(/\s+/)
    .filter((word) => word !== '')

  const groups = new Map<string, ProcessTool[]>()

  for (const tool of tools) {
    const haystack =
      `${tool.title} ${tool.name} ${tool.description} ${tool.group}`.toLocaleLowerCase()

    if (!words.every((word) => haystack.includes(word))) continue

    const list = groups.get(tool.group) ?? []

    list.push(tool)
    groups.set(tool.group, list)
  }

  return [...groups.entries()].map(([name, list]) => ({ name, tools: list }))
}

const outcomeSuffix = '_outcome'

export function bindingOf(input: NameValue | undefined): ParameterBinding {
  const variable = input?.variable ?? ''

  if (variable === caseVariable) return { source: 'case', value: '' }

  if (variable.endsWith(outcomeSuffix) && variable.length > outcomeSuffix.length)
    return { source: 'choice', value: variable.slice(0, -outcomeSuffix.length) }

  if (variable !== '') return { source: 'variable', value: variable }

  return { source: 'value', value: input?.value ?? '' }
}

function bound(name: string, variable: string): NameValue {
  return variable === '' ? { name, value: '' } : { name, value: '', variable }
}

export function inputOf(name: string, binding: ParameterBinding): NameValue {
  const chosen = binding.value.trim()

  switch (binding.source) {
    case 'case':
      return bound(name, caseVariable)
    case 'choice':
      return bound(name, chosen === '' ? '' : outcomeVariable(chosen))
    case 'variable':
      return bound(name, chosen)
    default:
      return { name, value: binding.value }
  }
}

export function isBlank(input: NameValue): boolean {
  return input.value.trim() === '' && (input.variable ?? '') === ''
}

export const variablePattern = /^[A-Za-z_][A-Za-z0-9_]{0,63}$/

export function inputsFor(
  tool: ProcessTool,
  bindings: Record<string, ParameterBinding>,
): NameValue[] {
  return tool.parameters.flatMap((parameter) => {
    const binding = bindings[parameter.name]

    if (binding === undefined) return []

    const input = inputOf(parameter.name, binding)

    return isBlank(input) && !parameter.required ? [] : [input]
  })
}

export function bindingsFrom(
  tool: ProcessTool,
  inputs: NameValue[],
): Record<string, ParameterBinding> {
  return Object.fromEntries(
    tool.parameters.map((parameter) => [
      parameter.name,
      bindingOf(inputs.find((input) => input.name === parameter.name)),
    ]),
  )
}

export function firstSentence(text: string): string {
  const trimmed = text.trim()
  const match = /^(.+?[.!?])(\s|$)/.exec(trimmed)

  return match === null ? trimmed : match[1]!
}

export function toolSentence(tool: ProcessTool, inputs: NameValue[], output: string): string {
  const given = inputs.filter((input) => input.name.trim() !== '').map((input) => input.name)
  const parts = [firstSentence(tool.description)]

  if (given.length > 0) parts.push(`It is given ${given.join(', ')}.`)

  if (output !== '') parts.push(`The result is saved as ${output}.`)

  return parts.join(' ')
}

export function permissionNote(tool: ProcessTool): number[] {
  return tool.requiredPermissions
}
