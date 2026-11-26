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

import { createApp, defineComponent, h, type Plugin } from 'vue'

export interface HostedSetup<T> {
  result: T
  unmount: () => void
}

export function runInApp<T>(
  setup: () => T,
  plugins: (Plugin | [Plugin, ...unknown[]])[] = [],
): HostedSetup<T> {
  let result!: T

  const app = createApp(
    defineComponent({
      setup() {
        result = setup()

        return () => h('span')
      },
    }),
  )

  for (const plugin of plugins) {
    if (Array.isArray(plugin)) app.use(plugin[0] as never, ...(plugin.slice(1) as never[]))
    else app.use(plugin as never)
  }

  app.mount(document.createElement('div'))

  return { result, unmount: () => app.unmount() }
}
