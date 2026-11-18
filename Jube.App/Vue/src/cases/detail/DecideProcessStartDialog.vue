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
import {ref, watch} from 'vue'
import {useI18n} from 'vue-i18n'
import {useMutation, useQueryClient} from '@tanstack/vue-query'
import {GitBranch} from 'lucide-vue-next'
import {definitionLabel} from '../../process/definitionName'
import {instanceApi, instanceKey} from '../../process/instanceApi'
import {offerKey, type OfferedProcess} from '../../process/offerApi'
import {searchKey} from '../../process/searchApi'
import {useToasts} from '../../stores/toasts'
import DecideDialog from './DecideDialog.vue'

const props = defineProps<{ open: boolean; caseId: number; startable: OfferedProcess[] }>()

const emit = defineEmits<{ close: [] }>()

const {t} = useI18n()
const toasts = useToasts()
const client = useQueryClient()
const chosen = ref('')

watch(
  () => props.open,
  (open) => {
    if (open) chosen.value = ''
  },
)

const start = useMutation({
  mutationFn: () => instanceApi.start(chosen.value, String(props.caseId), crypto.randomUUID()),
  onSuccess: () => {
    toasts.success(t('processInstances.startedToast'))
    void client.invalidateQueries({queryKey: instanceKey})
    void client.invalidateQueries({queryKey: searchKey})
    void client.invalidateQueries({queryKey: ['service', 'Case']})
    emit('close')
  },
  onError: (error) => {
    toasts.apiError(error)
    void client.invalidateQueries({queryKey: offerKey})
  },
})
</script>

<template>
  <DecideDialog
    :open="open"
    :title="t('processInstances.startTitle')"
    :icon="GitBranch"
    testid="case-process-start-dialog"
    @close="emit('close')"
  >
    <form class="flex flex-col gap-4" data-testid="case-process-start" @submit.prevent="start.mutate()">
      <fieldset class="fieldset">
        <label class="label" for="case-process-choice">{{ t('processInstances.startLabel') }}</label>
        <select id="case-process-choice" v-model="chosen" class="select select-sm w-full" data-testid="case-process-choice">
          <option value="" disabled>{{ t('processInstances.startPlaceholder') }}</option>
          <option v-for="definition in startable" :key="definition.definitionKey" :value="definition.definitionKey"
                  :title="definition.definitionKey">
            {{ definitionLabel(definition.definitionName, definition.definitionKey) }}
          </option>
        </select>
      </fieldset>
      <div class="flex justify-end gap-2">
        <button type="button" class="btn btn-sm" @click="emit('close')">{{ t('caseDetail.decide.cancel') }}</button>
        <button type="submit" class="btn btn-sm btn-primary" :disabled="chosen === '' || start.isPending.value"
                data-testid="case-process-start-button">
          {{ t('processInstances.startAction') }}
        </button>
      </div>
    </form>
  </DecideDialog>
</template>
