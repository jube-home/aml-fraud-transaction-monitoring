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

import { createApp, defineComponent, h } from 'vue'
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query'

export interface QueryApp<T> {
  result: T
  client: QueryClient
  unmount: () => void
}

export function runInQueryApp<T>(setup: () => T, shared?: QueryClient): QueryApp<T> {
  const client =
    shared ??
    new QueryClient({
      defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
    })

  let result!: T

  const app = createApp(
    defineComponent({
      setup() {
        result = setup()

        return () => h('span')
      },
    }),
  )

  app.use(VueQueryPlugin, { queryClient: client })
  app.mount(document.createElement('div'))

  return {
    result,
    client,
    unmount: () => {
      app.unmount()
      client.clear()
    },
  }
}

export async function settleQueries(): Promise<void> {
  await new Promise((resolve) => setTimeout(resolve, 20))
}
