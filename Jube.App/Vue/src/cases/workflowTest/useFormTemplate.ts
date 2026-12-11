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
import { computed, type Ref } from 'vue'
import { useQuery } from '@tanstack/vue-query'
import { queryKeys } from '../../api/queryKeys'
import { useApi } from '../../api/useApi'
import { casesApi } from '../api'

interface TemplateOwner {
  guid: string
  html: string | null
  caseWorkflowId: number
}

export function templateFieldNames(html: string): string[] {
  const parsed = new DOMParser().parseFromString(html, 'text/html')
  const elements = parsed.body.querySelectorAll('input[name], select[name], textarea[name]')
  const names = new Map<string, string>()

  for (const element of elements) {
    const name = element.getAttribute('name')!.trim()
    const type = element.getAttribute('type')?.toLowerCase() ?? ''

    if (name === '' || ['button', 'submit', 'reset'].includes(type)) continue

    if (!names.has(name.toLowerCase())) names.set(name.toLowerCase(), name)
  }

  return [...names.values()]
}

export function useFormTemplate(formGuid: Ref<string>) {
  const forms = useQuery({
    queryKey: computed(() => [...queryKeys.service('CaseWorkflowForm'), 'templates'] as const),
    queryFn: () => useApi<TemplateOwner[]>('/api/CaseWorkflowForm'),
    enabled: computed(() => formGuid.value !== ''),
    retry: false,
  })

  const form = computed(() =>
    forms.data.value?.find(
      (candidate) => candidate.guid.toLowerCase() === formGuid.value.toLowerCase(),
    ),
  )
  const names = computed(() => templateFieldNames(form.value?.html ?? ''))

  return { form, names }
}

export function useCaseKeys(caseWorkflowId: Ref<number>) {
  const keys = useQuery({
    queryKey: computed(
      () =>
        [
          ...queryKeys.service('EntityAnalysisModel'),
          'workflowCaseKeys',
          caseWorkflowId.value,
        ] as const,
    ),
    queryFn: async () => {
      const workflow = await useApi<{ entityAnalysisModelId: number }>(
        `/api/CaseWorkflow/${caseWorkflowId.value}`,
      )

      return casesApi.caseKeys(String(workflow.entityAnalysisModelId))
    },
    enabled: computed(() => caseWorkflowId.value > 0),
    retry: false,
  })

  return computed(() => keys.data.value ?? [])
}
