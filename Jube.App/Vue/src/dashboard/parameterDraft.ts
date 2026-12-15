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

import { escapeToken } from '../naming/tokenName'
import { guessType, referencedNames } from './parameters'
import { parameterType } from './types'
import type { ParameterDefinition, TileDefinition } from './types'

export interface ParameterDraft {
  name: string
  dataTypeId: number
  defaultValue: string
  required: boolean
}

export type ParameterTarget = number | 'new'

const integer = /^[+-]?\d+$/
const decimal = /^[+-]?(\d+\.?\d*|\.\d+)([eE][+-]?\d+)?$/

export function typeDefault(dataTypeId: number): string {
  return dataTypeId === parameterType.text ? '' : '0'
}

export function suits(dataTypeId: number, value: string): boolean {
  switch (dataTypeId) {
    case parameterType.integer:
    case parameterType.dateTime:
      return integer.test(value.trim())
    case parameterType.decimal:
      return decimal.test(value.trim())
    case parameterType.flag:
      return value === '0' || value === '1'
    default:
      return true
  }
}

export function newDraft(name = ''): ParameterDraft {
  const dataTypeId = name === '' ? parameterType.text : guessType(name)

  return { name, dataTypeId, defaultValue: typeDefault(dataTypeId), required: false }
}

export function draftOf(definition: ParameterDefinition): ParameterDraft {
  const text = definition.defaultValue ?? ''
  const flag = text === '1' || text.toLowerCase() === 'true' ? '1' : '0'

  return {
    name: definition.name ?? '',
    dataTypeId: definition.dataTypeId,
    defaultValue: definition.dataTypeId === parameterType.flag ? flag : text,
    required: definition.required,
  }
}

export function retype(draft: ParameterDraft, dataTypeId: number): ParameterDraft {
  return {
    ...draft,
    dataTypeId,
    defaultValue: suits(dataTypeId, draft.defaultValue)
      ? draft.defaultValue
      : typeDefault(dataTypeId),
  }
}

function wireDefault(draft: ParameterDraft): string | null {
  if (draft.dataTypeId === parameterType.text)
    return draft.defaultValue === '' ? null : draft.defaultValue

  return draft.defaultValue.trim()
}

export function createBody(registryId: number, draft: ParameterDraft): Record<string, unknown> {
  return {
    id: 0,
    visualisationRegistryId: registryId,
    name: draft.name,
    description: null,
    active: true,
    locked: false,
    dataTypeId: draft.dataTypeId,
    defaultValue: wireDefault(draft),
    required: draft.required,
  }
}

export function updateBody(
  definition: ParameterDefinition,
  draft: ParameterDraft,
): Record<string, unknown> {
  return {
    ...definition,
    name: draft.name,
    dataTypeId: draft.dataTypeId,
    defaultValue: wireDefault(draft),
    required: draft.required,
  }
}

export function sameDraft(left: ParameterDraft, right: ParameterDraft): boolean {
  return (
    left.name === right.name &&
    left.dataTypeId === right.dataTypeId &&
    left.defaultValue === right.defaultValue &&
    left.required === right.required
  )
}

export function isRename(definition: ParameterDefinition, draft: ParameterDraft): boolean {
  return escapeToken(definition.name) !== escapeToken(draft.name)
}

export function lockedTileUsing(
  definition: ParameterDefinition,
  tiles: TileDefinition[],
): TileDefinition | undefined {
  const token = escapeToken(definition.name).toLowerCase()

  return tiles.find(
    (tile) =>
      tile.locked === true &&
      referencedNames(tile.command).some((name) => name.toLowerCase() === token),
  )
}
