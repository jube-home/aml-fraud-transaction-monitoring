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

import { computed, type MaybeRefOrGetter, toValue } from 'vue'
import { useQuery } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import { filterBuilderApi } from '../filterBuilder/api'

const payloadPrefix = 'Payload.'

export function useFindFields(workflow: MaybeRefOrGetter<string>) {
  const completions = useQuery({
    queryKey: computed(() => queryKeys.caseFilterCompletions(toValue(workflow))),
    queryFn: () => filterBuilderApi.caseCompletions({ kind: 'guid', value: toValue(workflow) }),
    enabled: computed(() => toValue(workflow) !== ''),
    staleTime: 5 * 60_000,
    retry: false,
  })

  return computed(() =>
    Array.isArray(completions.data.value)
      ? [
          ...new Set(
            completions.data.value
              .filter((item) => item.name.startsWith(payloadPrefix))
              .map((item) => item.name.slice(payloadPrefix.length))
              .filter((name) => name !== ''),
          ),
        ]
      : [],
  )
}
