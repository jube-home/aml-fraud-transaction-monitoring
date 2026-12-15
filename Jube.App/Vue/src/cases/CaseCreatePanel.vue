<!-- Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 -->

<script setup vapor lang="ts">
import { useDiscardAsk } from '../composables/useDiscardAsk'
import { useDirtyGuard } from '../composables/useDirtyGuard'
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { ApiError } from '../api/useApi'
import { queryKeys } from '../api/queryKeys'
import ApiAlert from '../components/ApiAlert.vue'
import { casesApi } from './api'

const props = defineProps<{ workflow: string }>()
const emit = defineEmits<{ created: [caseId: number]; close: []; dirty: [dirty: boolean] }>()

const { t } = useI18n()
const client = useQueryClient()
const chosenStatus = ref('')
const caseKey = ref('')
const caseKeyValue = ref('')

const workflows = useQuery({
  queryKey: [...queryKeys.service('Case'), 'workflows'] as const,
  queryFn: casesApi.workflows,
  staleTime: 60_000,
})

const statuses = useQuery({
  queryKey: computed(
    () => [...queryKeys.service('CaseWorkflowStatus'), 'create', props.workflow] as const,
  ),
  queryFn: () => casesApi.createStatuses(props.workflow),
})

const modelGuid = computed(
  () => workflows.data.value?.find((choice) => choice.guid === props.workflow)?.modelGuid ?? '',
)

const keys = useQuery({
  queryKey: computed(
    () => [...queryKeys.service('EntityAnalysisModel'), 'caseKeys', modelGuid.value] as const,
  ),
  queryFn: () => casesApi.caseKeys(modelGuid.value),
  enabled: computed(() => modelGuid.value !== ''),
})

const status = computed(() => chosenStatus.value || (statuses.data.value?.[0]?.guid ?? ''))
const loadFailed = computed(
  () => workflows.isError.value || statuses.isError.value || keys.isError.value,
)

const create = useMutation({
  mutationFn: () =>
    casesApi.create({
      caseWorkflowGuid: props.workflow,
      caseWorkflowStatusGuid: status.value,
      caseKey: caseKey.value,
      caseKeyValue: caseKeyValue.value,
    }),
  onSuccess: (created) => {
    chosenStatus.value = ''
    caseKey.value = ''
    caseKeyValue.value = ''
    emit('dirty', false)
    void client.invalidateQueries({ queryKey: queryKeys.service('Case') })
    emit('created', created.id)
  },
})

const dirty = computed(
  () =>
    caseKey.value !== '' ||
    caseKeyValue.value !== '' ||
    status.value !== (statuses.data.value?.[0]?.guid ?? ''),
)

useDirtyGuard(dirty, () => t('crud.leave'))

watch(dirty, (next) => emit('dirty', next))

const discard = useDiscardAsk()

async function cancel(): Promise<void> {
  if (dirty.value && !(await discard())) return

  emit('close')
}

const ready = computed(
  () =>
    status.value !== '' &&
    caseKey.value !== '' &&
    caseKeyValue.value !== '' &&
    !create.isPending.value,
)

const refusal = computed(() => {
  const error = create.error.value

  if (!error) return ''
  if (!(error instanceof ApiError)) return t('cases.create.failed')
  if (error.status === 403) return t('cases.create.forbidden')

  const fields = Object.values(error.fieldErrors).flat()

  if (fields.length > 0) return fields.join(' ')

  if ((error.status === 404 || error.status === 409) && typeof error.body === 'string')
    return error.body

  return t('cases.create.failed')
})

function submit(): void {
  if (ready.value) create.mutate()
}
</script>

<template>
  <div
    class="flex min-w-0 flex-col gap-3 rounded-box border border-base-300 bg-base-200 p-4"
    role="group"
    :aria-label="t('cases.create.title')"
    data-testid="case-create"
  >
    <h4 class="text-sm heading-title">{{ t('cases.create.title') }}</h4>
    <form class="flex flex-wrap items-end gap-3" @submit.prevent="submit">
      <label class="flex min-w-0 flex-col gap-1">
        <span class="label text-xs">{{ t('cases.create.status') }}</span>
        <select
          class="select select-sm min-w-48 max-w-full"
          :value="status"
          data-testid="case-create-status"
          @change="chosenStatus = ($event.target as HTMLSelectElement).value"
        >
          <option
            v-for="choice in statuses.data.value ?? []"
            :key="choice.guid"
            :value="choice.guid"
          >
            {{ choice.name }}
          </option>
        </select>
      </label>
      <label class="flex min-w-0 flex-col gap-1">
        <span class="label text-xs">{{ t('cases.create.key') }}</span>
        <select
          v-model="caseKey"
          class="select select-sm min-w-48 max-w-full"
          data-testid="case-create-key"
        >
          <option value="" disabled>{{ t('cases.create.chooseKey') }}</option>
          <option v-for="name in keys.data.value ?? []" :key="name" :value="name">
            {{ name }}
          </option>
        </select>
      </label>
      <label class="flex min-w-0 flex-1 flex-col gap-1">
        <span class="label text-xs">{{ t('cases.create.value') }}</span>
        <input
          v-model="caseKeyValue"
          type="text"
          class="input input-sm w-full"
          data-testid="case-create-value"
        />
      </label>
      <button
        type="submit"
        class="btn btn-sm btn-primary"
        :disabled="!ready"
        :title="ready ? undefined : t('cases.create.incomplete')"
        data-testid="case-create-submit"
      >
        {{ t('cases.create.submit') }}
      </button>
      <button type="button" class="btn btn-sm" data-testid="case-create-cancel" @click="cancel">
        {{ t('caseDetail.decide.cancel') }}
      </button>
    </form>
    <ApiAlert v-if="loadFailed" key="loadfailed" kind="error" data-testid="case-create-load-error">
      {{ t('cases.create.loadFailed') }}
    </ApiAlert>
    <ApiAlert v-if="refusal" key="refused" kind="error" data-testid="case-create-error">
      {{ refusal }}
    </ApiAlert>
  </div>
</template>
