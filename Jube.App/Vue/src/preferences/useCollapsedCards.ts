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

import { useQueryClient } from '@tanstack/vue-query'
import { preferenceApi, preferenceKey, type Preference } from './api'
import { useJsonPreference } from './useJsonPreference'

const key = 'collapsedCards'
const maximumLength = 20000

function parse(json: string | null): string[] {
  try {
    const parsed: unknown = JSON.parse(json ?? '[]')

    return Array.isArray(parsed) ? parsed.filter((item) => typeof item === 'string') : []
  } catch {
    return []
  }
}

function serialise(cards: string[]): string {
  let kept = cards

  while (JSON.stringify(kept).length > maximumLength) kept = kept.slice(1)

  return JSON.stringify(kept)
}

export function useCollapsedCards() {
  const client = useQueryClient()
  const preference = useJsonPreference<string[]>(key, parse, serialise)

  const isOpen = (card: string, startsClosed = false): boolean =>
    preference.value.value.includes(card) === startsClosed

  async function remember(card: string, open: boolean, startsClosed = false): Promise<void> {
    try {
      await client.ensureQueryData({
        queryKey: preferenceKey(key),
        queryFn: () => preferenceApi.get(key),
      })
    } catch {
      return
    }

    const collapsed = parse(
      client.getQueryData<Preference | null>(preferenceKey(key))?.json ?? null,
    )

    const changed = open === startsClosed

    if (collapsed.includes(card) === changed) return

    await preference.set(changed ? [...collapsed, card] : collapsed.filter((item) => item !== card))
  }

  function toggled(card: string, event: Event, held = false, startsClosed = false): void {
    const details = event.target as HTMLDetailsElement

    if (held) details.open = true
    else if (details.open !== isOpen(card, startsClosed))
      void remember(card, details.open, startsClosed)
  }

  return { isOpen, remember, toggled }
}
