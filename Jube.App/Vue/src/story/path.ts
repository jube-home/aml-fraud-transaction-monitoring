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

export type Operate =
  | 'sample'
  | 'test-request'
  | 'integrity'
  | 'analytics'
  | 'holds'
  | 'governance'
  | 'approvals'
  | 'archive-keys'

export interface StoryStep {
  area: string
  id?: number
  startNew?: boolean
}

export interface StoryAddress {
  modelId: number | undefined
  operate: Operate | undefined
  steps: StoryStep[]
  view?: RecordView
  keyField?: string
}

export type RecordView = 'processes'

const processesPart = '~processes'

const operates: Operate[] = [
  'sample',
  'test-request',
  'integrity',
  'analytics',
  'holds',
  'governance',
  'approvals',
  'archive-keys',
]
const keyFieldPart = /^ArchiveKey:([0-9a-fA-F]{8}(?:-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12})$/
const identifier = /^[1-9]\d{0,9}$/
const listPart = /^[A-Za-z]+$/

function identifierOf(text: string | undefined): number | undefined {
  return text !== undefined && identifier.test(text) ? Number(text) : undefined
}

export const modelArea = 'EntityAnalysisModel'

export function encodeAddress(address: StoryAddress): string {
  if (address.modelId === undefined) return ''

  return [
    `${modelArea}:${address.modelId}`,
    ...(address.operate ? [`~${address.operate}`] : []),
    ...(address.operate === 'archive-keys' && address.keyField
      ? [`ArchiveKey:${address.keyField}`]
      : []),
    ...address.steps.map((step) => (step.id === undefined ? step.area : `${step.area}:${step.id}`)),
    ...(address.view === 'processes' && address.steps.length > 0 ? [processesPart] : []),
  ].join(',')
}

export function decodeAddress(text: string | undefined): StoryAddress {
  const empty: StoryAddress = { modelId: undefined, operate: undefined, steps: [] }

  if (!text) return empty

  const parts = text.split(',')
  const [area, id] = (parts[0] ?? '').split(':')
  const modelId = identifierOf(id)

  if (area !== modelArea || modelId === undefined) return empty

  const operate = operates.find((candidate) => `~${candidate}` === parts[1])
  const rest = parts.slice(operate ? 2 : 1)

  const view = parts.length > 2 && parts.at(-1) === processesPart ? 'processes' : undefined

  const keyField = operate === 'archive-keys' ? keyFieldPart.exec(parts[2] ?? '')?.[1] : undefined

  return {
    modelId,
    operate,
    ...(keyField ? { keyField } : {}),
    ...(view ? { view } : {}),
    steps: rest.flatMap((part): StoryStep[] => {
      if (listPart.test(part)) return [{ area: part }]

      const [stepArea, stepId] = part.split(':')
      const number = identifierOf(stepId)

      return stepArea && number !== undefined ? [{ area: stepArea, id: number }] : []
    }),
  }
}
