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

import { computed, type ComputedRef } from 'vue'
import { useQueries } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import { useApi } from '../api/useApi'
import { isBlank, lookupChoices, lookupSelected, lookupUrl } from './lookups'
import type { FormModel, RecordValues } from './types'

export function useLookupNames(
  model: () => FormModel | undefined,
  rows: () => (RecordValues | undefined)[],
  skip: () => ReadonlySet<string>,
): ComputedRef<Record<string, string>[]> {
  const looked = computed(() =>
    rows().flatMap((row, index) =>
      row === undefined || model() === undefined
        ? []
        : model()!.fields.flatMap((field) => {
            const lookup = field.lookup
            const value = row[field.name]

            if (!lookup || isBlank(value) || skip().has(field.name)) return []

            const url = lookupUrl(lookup, lookup.parentField ? row[lookup.parentField] : undefined)

            return url === undefined ? [] : [{ index, field, lookup, url, value }]
          }),
    ),
  )

  const results = useQueries({
    queries: computed(() =>
      looked.value.map((entry) => ({
        queryKey: queryKeys.formLookup(entry.url),
        queryFn: () => useApi<unknown>(entry.url),
        retry: false,
      })),
    ),
  })

  return computed(() => {
    const names: Record<string, string>[] = rows().map(() => ({}))

    looked.value.forEach((entry, position) => {
      const choices = lookupChoices(results.value[position]?.data, entry.lookup)
      const picked = lookupSelected(choices, entry.value)
      const choice = choices.find((candidate) => String(candidate.value) === picked)

      if (choice) names[entry.index]![entry.field.name] = choice.text.trim()
    })

    return names
  })
}
