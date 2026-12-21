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

export type DecisionSay = (
  key: string,
  fallback: string,
  params?: Record<string, unknown>,
) => string

export interface ProposalField {
  name: string
  value: string
}

export interface Proposal {
  memory: boolean
  body: string
  kind: string | null
  scope: string | null
  fields: ProposalField[]
}

export interface Decision {
  approved: boolean
  tool: string
  detail: string
}

const marker = '\u0001'

const isRecord = (value: unknown): value is Record<string, unknown> =>
  typeof value === 'object' && value !== null && !Array.isArray(value)

export function words(name: string): string {
  const spaced = name
    .replace(/([a-z0-9])([A-Z])/g, '$1 $2')
    .replace(/([A-Z]+)([A-Z][a-z])/g, '$1 $2')
    .toLowerCase()

  return spaced.charAt(0).toUpperCase() + spaced.slice(1)
}

export const toolWords = (tool: string): string => words(tool.replace(/^AskJooby/, ''))

function textOf(say: DecisionSay, value: unknown): string {
  if (typeof value === 'boolean') return value ? say('yes', 'Yes') : say('no', 'No')

  if (typeof value === 'string') return value

  if (Array.isArray(value)) return value.map((item) => textOf(say, item)).join(', ')

  return JSON.stringify(value)
}

function fieldsOf(say: DecisionSay, record: Record<string, unknown>, prefix = ''): ProposalField[] {
  return Object.entries(record).flatMap(([name, value]) => {
    const label = prefix === '' ? name : `${prefix} ${name}`

    return isRecord(value)
      ? fieldsOf(say, value, label)
      : [{ name: label, value: textOf(say, value) }]
  })
}

export function readProposal(say: DecisionSay, tool: string, detail: string): Proposal {
  const plain: Proposal = { memory: false, body: detail, kind: null, scope: null, fields: [] }
  let parsed: unknown

  try {
    parsed = JSON.parse(detail)
  } catch {
    return plain
  }

  if (!isRecord(parsed)) return plain

  if (tool === 'Remember' && typeof parsed.content === 'string') {
    return {
      memory: true,
      body: parsed.content,
      kind: typeof parsed.kind === 'string' ? parsed.kind : null,
      scope: typeof parsed.scope === 'string' ? parsed.scope : null,
      fields: [],
    }
  }

  const values = Object.values(parsed)
  const [only] = values
  const record = values.length === 1 && isRecord(only) ? only : parsed

  return { ...plain, body: '', fields: fieldsOf(say, record) }
}

export function codeSegments(text: string): { code: boolean; text: string }[] {
  return text.split('`').map((part, index) => ({ code: index % 2 === 1, text: part }))
}

export function proposalTags(say: DecisionSay, proposal: Proposal): string[] {
  const kinds: Record<string, string> = {
    Fact: say('kindFact', 'Fact'),
    Reflection: say('kindReflection', 'Reflection'),
  }
  const scopes: Record<string, string> = {
    User: say('scopeUser', 'Only you'),
    System: say('scopeSystem', 'Everyone here'),
    Conversation: say('scopeConversation', 'This conversation'),
  }

  return [
    ...(proposal.kind ? [kinds[proposal.kind] ?? proposal.kind] : []),
    ...(proposal.scope ? [scopes[proposal.scope] ?? proposal.scope] : []),
  ]
}

function toolIn(line: string, template: string): string | null {
  const [before, after] = template.split(marker)

  if (before === undefined || after === undefined) return null

  if (!line.startsWith(before) || !line.endsWith(after)) return null

  const tool = line.slice(before.length, line.length - after.length)

  return /^\w+$/.test(tool) ? tool : null
}

export function readDecision(say: DecisionSay, text: string): Decision | null {
  const [line = '', ...rest] = text.split('\n')
  const detail = rest.join('\n')
  const approved = `I approve that change (${marker}). Please go ahead.`
  const declined = `I decline that change (${marker}). Do not make it.`

  const approvedTool =
    toolIn(line, say('approvedMessage', approved, { tool: marker })) ?? toolIn(line, approved)

  if (approvedTool && (detail === '' || detail.startsWith('{'))) {
    return { approved: true, tool: approvedTool, detail }
  }

  const declinedTool =
    toolIn(line, say('declinedMessage', declined, { tool: marker })) ?? toolIn(line, declined)

  return declinedTool && detail === '' ? { approved: false, tool: declinedTool, detail } : null
}

export function decisionLabel(say: DecisionSay, decision: Decision): string {
  const { approved, tool } = decision

  if (tool === 'Remember') {
    return approved
      ? say('remembered', 'Remembered, with your approval')
      : say('notRemembered', 'Not remembered')
  }

  return approved
    ? say('approvedNotice', `Approved: ${tool}`, { tool })
    : say('declinedNotice', `Declined: ${tool}`, { tool })
}

export function decisionDetail(say: DecisionSay, decision: Decision): string | null {
  if (decision.detail === '') return null

  const proposal = readProposal(say, decision.tool, decision.detail)

  if (proposal.memory) {
    return `${proposal.body}\n\n${proposalTags(say, proposal).join(' \u00b7 ')}`
  }

  if (proposal.fields.length === 0) return proposal.body

  return proposal.fields.map((field) => `${words(field.name)}: ${field.value}`).join('\n')
}
