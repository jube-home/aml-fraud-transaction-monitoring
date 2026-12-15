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
import { inject, provide, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { hubStoryKey, splitHubPath, type HubStory } from './hubStoryKey'
import { storyPathOwnerKey } from './storyPathOwnerKey'

export function useStoryPath() {
  const route = useRoute()
  const router = useRouter()
  const hub = inject(hubStoryKey, undefined)

  if (hub) return useHostedStoryPath(hub)

  function queryPath(): string | undefined {
    return typeof route.query.path === 'string' ? route.query.path : undefined
  }

  const start = ref(queryPath())
  const generation = ref(0)
  let written = queryPath()

  function remember(text: string): void {
    written = text === '' ? undefined : text
    void router.replace({ query: { ...route.query, path: written } })
  }

  provide(storyPathOwnerKey, (to) => {
    const next = typeof to.query.path === 'string' ? to.query.path : undefined

    return next === written
  })

  watch(
    () => queryPath(),
    (now) => {
      if (now === written) return

      written = now
      start.value = now
      generation.value += 1
    },
  )

  return { start, generation, remember }
}

function useHostedStoryPath(hub: HubStory) {
  const start = ref(hub.inner())
  const generation = ref(0)
  let written = hub.inner()

  function remember(text: string): void {
    written = text === '' ? undefined : text
    hub.write(text)
  }

  provide(storyPathOwnerKey, (to) => {
    const next = typeof to.query.path === 'string' ? splitHubPath(to.query.path).inner : undefined

    return next === written
  })

  watch(
    () => hub.inner(),
    (now) => {
      if (now === written) return

      written = now
      start.value = now
      generation.value += 1
    },
  )

  return { start, generation, remember }
}
