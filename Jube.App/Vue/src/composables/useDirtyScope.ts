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

import { computed, inject, provide, shallowRef, type ComputedRef } from 'vue'
import { dirtyScopeKey } from './dirtyScopeKey'

export function useDirtyScope(): ComputedRef<boolean> {
  const parent = inject(dirtyScopeKey, undefined)
  const members = shallowRef<{ readonly value: boolean }[]>([])

  provide(dirtyScopeKey, {
    add(dirty) {
      members.value = [...members.value, dirty]
      const removeFromParent = parent?.add(dirty)

      return () => {
        members.value = members.value.filter((member) => member !== dirty)
        removeFromParent?.()
      }
    },
  })

  return computed(() => members.value.some((member) => member.value))
}
