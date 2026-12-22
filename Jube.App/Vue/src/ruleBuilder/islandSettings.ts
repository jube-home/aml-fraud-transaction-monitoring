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

import { groupLabel, operatorLabel, type Translate } from './labels'
import type { BuilderOperator } from './types'

export interface IslandOperator {
  type: string
  nb_inputs: number
  multiple: boolean
  apply_to: string[]
  optgroup: string
}

export interface IslandOperators {
  operators: IslandOperator[]
  operatorLabels: Record<string, string>
  groupLabels: Record<string, string>
}

export function islandOperators(
  translate: Translate,
  catalogue: BuilderOperator[],
): IslandOperators {
  const operatorLabels: Record<string, string> = {}
  const groupLabels: Record<string, string> = {}

  const operators = catalogue.map((operator) => {
    operatorLabels[operator.type] = operatorLabel(translate, operator.type, operator.label)
    groupLabels[operator.group] = groupLabel(translate, operator.group)

    return {
      type: operator.type,
      nb_inputs: operator.arguments.length,
      multiple: false,
      apply_to: ['string', 'number', 'datetime', 'boolean'],
      optgroup: operator.group,
    }
  })

  return { operators, operatorLabels, groupLabels }
}
