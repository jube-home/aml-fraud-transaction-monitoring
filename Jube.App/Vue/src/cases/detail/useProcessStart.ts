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

import {useMutation, useQueryClient} from '@tanstack/vue-query'
import {useI18n} from 'vue-i18n'
import {ApiError} from '../../api/useApi'
import {queryKeys} from '../../api/queryKeys'
import {instanceApi, instanceKey} from '../../process/instanceApi'
import {offerKey} from '../../process/offerApi'
import {searchKey} from '../../process/searchApi'
import {taskListKey} from '../../process/taskApi'
import {useToasts} from '../../stores/toasts'

export function useProcessStart(options: {
  caseId: () => number
  onStarted?: () => void
  onInvalid?: (fieldErrors: Record<string, string[]>) => void
  onRefused?: (error: unknown) => void
  onStarting?: () => void
}) {
  const {t} = useI18n()
  const toasts = useToasts()
  const client = useQueryClient()
  let held: { definitionKey: string; requestId: string } | null = null

  function requestIdFor(definitionKey: string): string {
    if (held?.definitionKey !== definitionKey)
      held = {definitionKey, requestId: crypto.randomUUID()}

    return held.requestId
  }

  function renew(): void {
    held = null
  }

  const start = useMutation({
    mutationFn: ({
                   definitionKey,
                   entry = null,
                 }: {
      definitionKey: string
      entry?: Parameters<typeof instanceApi.start>[3]
    }) =>
      instanceApi.start(
        definitionKey,
        String(options.caseId()),
        requestIdFor(definitionKey),
        entry,
      ),
    onMutate: () => {
      options.onStarting?.()
    },
    onSuccess: () => {
      renew()
      toasts.success(t('processInstances.startedToast'))
      void client.invalidateQueries({queryKey: instanceKey})
      void client.invalidateQueries({queryKey: searchKey})
      void client.invalidateQueries({queryKey: taskListKey})
      void client.invalidateQueries({queryKey: queryKeys.service('Case')})
      options.onStarted?.()
    },
    onError: (error) => {
      if (options.onInvalid && error instanceof ApiError && error.kind === 'validation') {
        options.onInvalid(error.fieldErrors)

        return
      }

      if (options.onRefused) options.onRefused(error)
      else toasts.apiError(error)

      void client.invalidateQueries({queryKey: offerKey})
    },
  })

  return {start, renew}
}
