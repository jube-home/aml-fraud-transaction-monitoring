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

const limit = 8

export function parseRecents(json: string | null | undefined): string[] {
  if (!json) return []

  try {
    const parsed: unknown = JSON.parse(json)
    const ids =
      typeof parsed === 'object' && parsed !== null ? (parsed as Record<string, unknown>).ids : null

    return Array.isArray(ids)
      ? ids.filter((id): id is string => typeof id === 'string').slice(0, limit)
      : []
  } catch {
    return []
  }
}

export function serialiseRecents(ids: string[]): string {
  return JSON.stringify({ version: 1, ids: ids.slice(0, limit) })
}

export function pushRecent(ids: string[], id: string): string[] {
  return [id, ...ids.filter((other) => other !== id)].slice(0, limit)
}
