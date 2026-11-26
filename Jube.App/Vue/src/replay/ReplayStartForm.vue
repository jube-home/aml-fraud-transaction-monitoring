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
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQueryClient } from '@tanstack/vue-query'
import { Info, Play } from 'lucide-vue-next'
import PanelCard from '../components/PanelCard.vue'
import { useToasts } from '../stores/toasts'
import { replayApi, replayKey, windowValid } from './replayApi'

const emit = defineEmits<{ started: []; cancel: [] }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()

const from = ref('')
const to = ref('')
const maximum = ref(50)
const asOf = ref(60)

const ready = computed(() => windowValid(from.value, to.value) && maximum.value > 0)

const start = useMutation({
  mutationFn: () =>
    replayApi.start(`${from.value}T00:00:00Z`, `${to.value}T23:59:59Z`, maximum.value, asOf.value),
  onSuccess: () => {
    toasts.success(t('replay.started'))
    void client.invalidateQueries({ queryKey: replayKey })
    emit('started')
  },
  onError: (error) => toasts.apiError(error),
})
</script>

<template>
  <PanelCard :title="t('replay.start')" :level="2">
    <template #icon>
      <Play class="size-4" />
    </template>

    <div role="note" class="alert alert-soft alert-info text-sm" data-testid="replay-start-guide">
      <Info class="size-5" aria-hidden="true" />
      <span>{{ t('replay.startGuide') }}</span>
    </div>

    <fieldset class="fieldset" data-testid="replay-form">
      <div class="grid gap-4 sm:grid-cols-2">
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('replay.from') }}</span>
          <input
            v-model="from"
            type="date"
            class="input input-sm w-full"
            data-testid="replay-from"
          />
          <span class="text-xs text-base-content/70">{{ t('replay.fromHelp') }}</span>
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('replay.to') }}</span>
          <input v-model="to" type="date" class="input input-sm w-full" data-testid="replay-to" />
          <span class="text-xs text-base-content/70">{{ t('replay.toHelp') }}</span>
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('replay.maximum') }}</span>
          <input
            v-model.number="maximum"
            type="number"
            min="1"
            max="200"
            class="input input-sm w-full"
            data-testid="replay-maximum"
          />
          <span class="text-xs text-base-content/70">{{ t('replay.maximumHelp') }}</span>
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('replay.asOf') }}</span>
          <input
            v-model.number="asOf"
            type="number"
            min="0"
            max="10080"
            class="input input-sm w-full"
            data-testid="replay-as-of"
          />
          <span class="text-xs text-base-content/70">{{ t('replay.asOfHelp') }}</span>
        </label>
      </div>
    </fieldset>

    <div class="flex flex-wrap justify-end gap-2">
      <button
        type="button"
        class="btn btn-sm btn-ghost"
        data-testid="replay-cancel"
        @click="emit('cancel')"
      >
        {{ t('replay.cancel') }}
      </button>
      <button
        type="button"
        class="btn btn-sm btn-primary"
        :disabled="!ready || start.isPending.value"
        data-testid="replay-start"
        @click="start.mutate()"
      >
        {{ t('replay.start') }}
      </button>
    </div>
  </PanelCard>
</template>
