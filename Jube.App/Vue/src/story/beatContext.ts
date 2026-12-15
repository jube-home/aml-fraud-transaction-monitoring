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

import { inject, provide, reactive, type InjectionKey } from 'vue'

export interface BeatContexts {
  hold: <T extends object>(beat: string, name: string, initial: () => T) => T
  keep: (beats: readonly string[]) => void
}

const beatContextsKey: InjectionKey<BeatContexts> = Symbol('beatContexts')
const beatIdKey: InjectionKey<string> = Symbol('beatId')

export function provideBeatContexts(): BeatContexts {
  const held = new Map<string, Map<string, object>>()

  const contexts: BeatContexts = {
    hold<T extends object>(beat: string, name: string, initial: () => T): T {
      let named = held.get(beat)

      if (!named) {
        named = new Map()
        held.set(beat, named)
      }

      let value = named.get(name) as T | undefined

      if (!value) {
        value = reactive(initial()) as T
        named.set(name, value)
      }

      return value
    },
    keep(beats) {
      const alive = new Set(beats)

      for (const beat of [...held.keys()]) if (!alive.has(beat)) held.delete(beat)
    },
  }

  provide(beatContextsKey, contexts)

  return contexts
}

export function provideBeatId(id: string): void {
  provide(beatIdKey, id)
}

export function useBeatContext<T extends object>(name: string, initial: () => T): T {
  const contexts = inject(beatContextsKey, undefined)
  const beat = inject(beatIdKey, undefined)

  if (!contexts || beat === undefined) return reactive(initial()) as T

  return contexts.hold(beat, name, initial)
}
