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

import { computed, onScopeDispose, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { hasPermission, meQueryOptions } from '../../auth/me'
import { useToasts } from '../../stores/toasts'
import { operationsApi } from './operationsApi'
import type { CaseNoteEntry } from './types'
import { queryKeys } from '../../api/queryKeys'

const casesPermission = 1
const pollMilliseconds = 4_000
const pollLimit = 15

const refusalKeys: Record<string, string> = {
  fixed: 'caseDetail.notes.narrative.refreshRefused.fixed',
  busy: 'caseDetail.notes.narrative.refreshRefused.busy',
  unavailable: 'caseDetail.notes.narrative.refreshRefused.unavailable',
}

export function useNarrativeActions(caseId: () => number) {
  const { t } = useI18n()
  const toasts = useToasts()
  const client = useQueryClient()
  const me = useQuery(meQueryOptions)
  const mayAct = computed(() => hasPermission(me.data.value, casesPermission))
  const refreshing = ref(false)
  let timer: ReturnType<typeof setInterval> | undefined

  const availability = useQuery({
    queryKey: [...queryKeys.service('Case'), 'narrativeRefreshAvailable'] as const,
    queryFn: () => operationsApi.narrativeRefreshAvailable(),
    enabled: mayAct,
    staleTime: 5 * 60_000,
    retry: false,
  })

  const canRefresh = computed(() => mayAct.value && availability.data.value?.available === true)

  function reload(): Promise<unknown> {
    return Promise.all([
      client.invalidateQueries({ queryKey: [...queryKeys.service('Case'), 'notes'] }),
      client.invalidateQueries({ queryKey: [...queryKeys.service('Case'), 'summary'] }),
    ])
  }

  function newestVersion(): number {
    let newest = 0

    for (const [, notes] of client.getQueriesData<CaseNoteEntry[]>({
      queryKey: [...queryKeys.service('Case'), 'notes'],
    })) {
      for (const note of notes ?? []) {
        if (note.caseId === caseId() && note.kindId === 2)
          newest = Math.max(newest, note.version ?? 1)
      }
    }

    return newest
  }

  function stopPolling(): void {
    if (timer !== undefined) clearInterval(timer)

    timer = undefined
    refreshing.value = false
  }

  function startPolling(): void {
    const before = newestVersion()
    let ticks = 0

    refreshing.value = true
    timer = setInterval(() => {
      ticks += 1
      void reload().then(() => {
        if (newestVersion() > before) {
          stopPolling()
        } else if (ticks >= pollLimit) {
          stopPolling()
          toasts.info(t('caseDetail.notes.narrative.refreshStillRunning'))
        }
      })
    }, pollMilliseconds)
  }

  onScopeDispose(() => {
    if (timer !== undefined) clearInterval(timer)
  })

  const fix = useMutation({
    mutationFn: (request: { id: number; fixed: boolean }) =>
      operationsApi.fixNarrative(request.id, request.fixed),
    onSuccess: (_data, request) => {
      toasts.success(
        t(
          request.fixed
            ? 'caseDetail.notes.narrative.fixedDone'
            : 'caseDetail.notes.narrative.unfixedDone',
        ),
      )

      return reload()
    },
    onError: (error) => toasts.apiError(error),
  })

  const refresh = useMutation({
    mutationFn: () => operationsApi.refreshNarrative(caseId()),
    onSuccess: (state) => {
      if (state.queued) {
        toasts.info(t('caseDetail.notes.narrative.refreshQueued'))
        startPolling()

        return
      }

      toasts.info(t(refusalKeys[state.outcome] ?? refusalKeys.unavailable!))
    },
    onError: (error) => toasts.apiError(error),
  })

  return { mayAct, canRefresh, refreshing, fix, refresh }
}
