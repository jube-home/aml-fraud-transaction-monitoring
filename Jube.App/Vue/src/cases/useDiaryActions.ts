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

import { useMutation, useQueryClient } from '@tanstack/vue-query'
import { useI18n } from 'vue-i18n'
import { queryKeys } from '../api/queryKeys'
import { useToasts } from '../stores/toasts'
import { operationsApi } from './detail/operationsApi'
import { diaryApi } from './diaryApi'

export function useDiaryActions(caseId: () => number, onDone?: () => void) {
  const { t } = useI18n()
  const toasts = useToasts()
  const client = useQueryClient()

  function done(message: string): void {
    toasts.success(message)
    void client.invalidateQueries({ queryKey: queryKeys.service('Case') })
    onDone?.()
  }

  const save = useMutation({
    mutationFn: (diary: { diaryTypeId: number; dueDate: string }) =>
      diaryApi.set(caseId(), diary.diaryTypeId, diary.dueDate),
    onSuccess: () => done(t('cases.diary.saved')),
    onError: (error) => toasts.apiError(error),
  })

  const suspend = useMutation({
    mutationFn: (suspension: { closedStatusId: number; diaryDate: string }) =>
      operationsApi.change(caseId(), {
        closedStatusId: suspension.closedStatusId,
        diary: true,
        diaryDate: suspension.diaryDate,
      }),
    onSuccess: () => done(t('cases.diary.suspend.saved')),
    onError: (error) => toasts.apiError(error),
  })

  const resume = useMutation({
    mutationFn: () => operationsApi.change(caseId(), { closedStatusId: 0 }),
    onSuccess: () => done(t('cases.diary.suspend.resumed')),
    onError: (error) => toasts.apiError(error),
  })

  const clear = useMutation({
    mutationFn: () => diaryApi.clear(caseId()),
    onSuccess: () => done(t('cases.diary.cleared')),
    onError: (error) => toasts.apiError(error),
  })

  return { save, suspend, resume, clear }
}
