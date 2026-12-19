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

import { ref, shallowReactive } from 'vue'

export interface Command {
  id: string
  title: string
  group: string
  keywords?: string
  run: () => void
  enabled?: () => boolean
  hotkey?: string
  searchOnly?: boolean
}

const entries = shallowReactive(new Map<string, Command>())

export const paletteRequests = ref(0)
export const paletteUsed = ref(false)

export function openPalette(): void {
  paletteRequests.value++
}

export function registerCommand(command: Command): () => void {
  entries.set(command.id, command)

  return () => {
    if (entries.get(command.id) === command) entries.delete(command.id)
  }
}

export function activeCommands(): Command[] {
  return [...entries.values()].filter((command) => command.enabled?.() !== false)
}

export function clearCommands(): void {
  entries.clear()
}

const recentKey = 'jube.palette.recent'
const recentLimit = 8

export function readRecents(): string[] {
  try {
    const parsed: unknown = JSON.parse(localStorage.getItem(recentKey) ?? '[]')

    return Array.isArray(parsed)
      ? parsed.filter((id): id is string => typeof id === 'string').slice(0, recentLimit)
      : []
  } catch {
    return []
  }
}

export function rememberRecent(id: string): void {
  try {
    localStorage.setItem(
      recentKey,
      JSON.stringify([id, ...readRecents().filter((other) => other !== id)].slice(0, recentLimit)),
    )
  } catch {
    return
  }
}

function rank(command: Command, tokens: string[]): number | null {
  const title = command.title.toLowerCase()
  const words = title.split(/[\s:/-]+/)
  const other = `${command.group} ${command.keywords ?? ''}`.toLowerCase()
  let total = 0

  for (const token of tokens) {
    if (title.startsWith(token)) total += 0
    else if (words.some((word) => word.startsWith(token))) total += 1
    else if (title.includes(token)) total += 2
    else if (other.includes(token)) total += 3
    else return null
  }

  return total
}

export function searchCommands(
  commands: Command[],
  query: string,
  recents: string[] = [],
): Command[] {
  const tokens = query
    .toLowerCase()
    .split(/\s+/)
    .filter((token) => token !== '')

  if (tokens.length === 0) return commands

  return commands
    .map((command, index) => ({ command, score: rank(command, tokens), index }))
    .filter(
      (item): item is { command: Command; score: number; index: number } => item.score !== null,
    )
    .sort((a, b) => {
      const recentA = recents.indexOf(a.command.id)
      const recentB = recents.indexOf(b.command.id)

      return (
        a.score - b.score ||
        (recentA < 0 ? 99 : recentA) - (recentB < 0 ? 99 : recentB) ||
        a.command.title.length - b.command.title.length ||
        a.index - b.index
      )
    })
    .map((item) => item.command)
}
