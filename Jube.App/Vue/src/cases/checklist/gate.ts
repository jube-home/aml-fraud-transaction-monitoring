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

import {
  itemState,
  type ChecklistGate,
  type ChecklistGateContext,
  type ChecklistView,
  type OpenStep,
} from './types'

const emptyGate: ChecklistGate = {
  names: [],
  steps: [],
  blocked: false,
  override: null,
  own: false,
  canOverride: false,
}

export function openItemNames(view: ChecklistView | undefined): string[] {
  if (!view) return []

  return view.checklists
    .flatMap((group) => group.items)
    .filter((item) => item.stateId === itemState.shown)
    .map((item) => item.name ?? '')
}

export function openSteps(view: ChecklistView | undefined): OpenStep[] {
  return view?.openSteps ?? []
}

export function deriveGate(
  view: ChecklistView | undefined,
  context: ChecklistGateContext,
): ChecklistGate {
  if (!view || !context.open) return emptyGate

  const names = openItemNames(view)
  const steps = openSteps(view)
  const holding = names.length + steps.length
  const override = view.override ?? null
  const unresolved = holding > 0 && override === null
  const own = override !== null && override.grantedUser === context.userName

  return {
    names,
    steps,
    blocked: unresolved || (holding > 0 && own),
    override,
    own,
    canOverride: unresolved && context.permitted && !context.mine,
  }
}

export function progressOf(view: ChecklistView | undefined): { done: number; required: number } {
  return { done: view?.done ?? 0, required: view?.required ?? 0 }
}
