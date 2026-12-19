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
import { computed, toValue, type MaybeRefOrGetter } from 'vue'
import { useQuery, type QueryClient } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import { typeModelCache } from '../api/typeModelCache'
import { ApiError } from '../api/useApi'
import { formModelApi } from './api'
import type { FormModel } from './types'

function formModelSetOptions() {
  return { queryKey: queryKeys.formModels(), queryFn: formModelApi.models, ...typeModelCache }
}

export function prefetchFormModels(client: QueryClient): Promise<void> {
  return client.prefetchQuery(formModelSetOptions())
}

function useFormModelSet(enabled: MaybeRefOrGetter<boolean> = true) {
  return useQuery(computed(() => ({ ...formModelSetOptions(), enabled: toValue(enabled) })))
}

export function useFormModels(enabled?: MaybeRefOrGetter<boolean>) {
  const query = useFormModelSet(enabled)

  const models = computed(() =>
    [...(query.data.value ?? [])].sort((a, b) => a.area.localeCompare(b.area)),
  )

  return {
    query,
    models,
    withApproval: computed(() => models.value.filter((model) => model.approval !== null)),
  }
}

export function useFormModel(area: MaybeRefOrGetter<string | undefined>) {
  const query = useFormModelSet()

  const data = computed<FormModel | undefined>(() => {
    const wanted = toValue(area)

    return wanted === undefined
      ? undefined
      : query.data.value?.find((model) => model.area === wanted)
  })

  const error = computed<unknown>(() => {
    if (query.error.value) return query.error.value

    return query.isSuccess.value && toValue(area) !== undefined && data.value === undefined
      ? new ApiError(404, undefined)
      : null
  })

  return {
    data,
    error,
    isError: computed(() => error.value !== null),
    isPending: query.isPending,
  }
}
