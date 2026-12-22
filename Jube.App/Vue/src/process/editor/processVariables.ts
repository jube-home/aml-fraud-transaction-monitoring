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

export const variablesProperty = 'jube.variables'

export function parseVariables(text: string | undefined): string[] {
  return [...new Set((text ?? '').split(/[|,\s]+/).filter((name) => name !== ''))]
}

export function serialiseVariables(names: string[]): string | null {
  return names.length === 0 ? null : names.join('|')
}

export function undeclaredVariableIn(message: string): string | null {
  return /^The variable '([A-Za-z_][A-Za-z0-9_]*)'/.exec(message)?.[1] ?? null
}
