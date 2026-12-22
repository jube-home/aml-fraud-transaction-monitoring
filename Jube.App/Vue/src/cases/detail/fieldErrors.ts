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

import { ApiError } from '../../api/useApi'

export interface SplitErrors {
  fields: Record<string, string>
  rest: string[]
}

export function splitFieldErrors(error: unknown, names: readonly string[]): SplitErrors {
  const result: SplitErrors = { fields: {}, rest: [] }

  if (!(error instanceof ApiError)) return result

  for (const [property, messages] of Object.entries(error.fieldErrors)) {
    const name = names.find((candidate) => candidate.toLowerCase() === property.toLowerCase())

    if (name === undefined) result.rest.push(...messages)
    else result.fields[name] = messages.join(' ')
  }

  return result
}
