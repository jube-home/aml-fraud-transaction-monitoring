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
import { ref, useId } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQueryClient } from '@tanstack/vue-query'
import { KeyRound } from 'lucide-vue-next'
import PanelCard from '../components/PanelCard.vue'
import { useToasts } from '../stores/toasts'
import { modelBenchmarkApi, profileKey, profilesKey } from './modelBenchmarkApi'

const props = defineProps<{ guid: string; keySet: boolean }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()

const entry = ref('')
const inputId = useId()

function refresh(): void {
  void client.invalidateQueries({ queryKey: profilesKey })
  void client.invalidateQueries({ queryKey: profileKey(props.guid) })
}

const store = useMutation({
  mutationFn: (apiKey: string) => modelBenchmarkApi.setKey(props.guid, apiKey),
  onSuccess: () => {
    entry.value = ''
    toasts.success(t('askJoobyBenchmark.key.saved'))
    refresh()
  },
  onError: (error) => toasts.apiError(error),
})

const clear = useMutation({
  mutationFn: () => modelBenchmarkApi.clearKey(props.guid),
  onSuccess: () => {
    toasts.success(t('askJoobyBenchmark.key.cleared'))
    refresh()
  },
  onError: (error) => toasts.apiError(error),
})

function submit(): void {
  if (entry.value.trim() === '') return

  store.mutate(entry.value)
}
</script>

<template>
  <PanelCard
    :level="2"
    :title="t('askJoobyBenchmark.key.title')"
    :hint="t('askJoobyBenchmark.key.hint')"
  >
    <template #icon>
      <KeyRound class="size-4" />
    </template>
    <template #actions>
      <span
        :class="['badge badge-sm ms-auto', keySet ? 'badge-success' : 'badge-warning']"
        data-testid="model-profile-key-badge"
        >{{ keySet ? t('askJoobyBenchmark.key.set') : t('askJoobyBenchmark.key.notSet') }}</span
      >
    </template>
    <form class="flex flex-wrap items-end gap-2" @submit.prevent="submit">
      <fieldset class="fieldset min-w-64 flex-1">
        <label class="label" :for="inputId">{{ t('askJoobyBenchmark.key.field') }}</label>
        <input
          :id="inputId"
          v-model="entry"
          type="password"
          autocomplete="off"
          class="input input-sm w-full"
          dir="ltr"
          data-testid="model-profile-key-input"
        />
      </fieldset>
      <button
        v-if="keySet"
        key="clear"
        type="button"
        class="btn btn-sm"
        :disabled="clear.isPending.value"
        data-testid="model-profile-key-clear"
        @click="clear.mutate()"
      >
        {{ t('askJoobyBenchmark.key.clear') }}
      </button>
      <button
        type="submit"
        class="btn btn-sm btn-primary"
        :disabled="entry.trim() === '' || store.isPending.value"
        data-testid="model-profile-key-save"
      >
        {{ t('askJoobyBenchmark.key.save') }}
      </button>
    </form>
  </PanelCard>
</template>
