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
import { computed, ref, useId } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQueryClient } from '@tanstack/vue-query'
import { ApiError } from '../api/useApi'
import { validationReasons } from '../api/problems'
import ApiAlert from '../components/ApiAlert.vue'
import ConfirmDialog from '../components/ConfirmDialog.vue'
import PanelCard from '../components/PanelCard.vue'
import { useToasts } from '../stores/toasts'
import {
  areaLabelKey,
  areas,
  kinds,
  loadDefaults,
  modelBenchmarkApi,
  runsKey,
  startRequest,
} from './modelBenchmarkApi'

const props = defineProps<{ profileGuid: string; runKind: number }>()

const emit = defineEmits<{ started: [guid: string]; cancel: [] }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()
const uid = useId()

const repeats = ref(1)
const chosen = ref<number[]>([])
const confirming = ref(false)
const consent = ref(false)
const reasons = ref<string[]>([])
const maxConcurrency = ref(loadDefaults.maxConcurrency)
const promptTokens = ref(loadDefaults.promptTokens)

const benchmark = computed(() => props.runKind === kinds.benchmark)
const load = computed(() => props.runKind === kinds.load)

const start = useMutation({
  mutationFn: () =>
    modelBenchmarkApi.start(
      startRequest(props.profileGuid, props.runKind, repeats.value, chosen.value, consent.value, {
        maxConcurrency: maxConcurrency.value,
        promptTokens: promptTokens.value,
      }),
    ),
  onSuccess: (run) => {
    confirming.value = false
    void client.invalidateQueries({ queryKey: runsKey })
    emit('started', run.guid)
  },
  onError: (error) => {
    confirming.value = false

    if (error instanceof ApiError && error.kind === 'validation') {
      reasons.value = validationReasons(error, t('crud.refused'))

      return
    }

    toasts.apiError(error)
  },
})

function ask(): void {
  consent.value = false
  confirming.value = true
}

function confirm(): void {
  if (!consent.value || start.isPending.value) return

  start.mutate()
}
</script>

<template>
  <PanelCard>
    <p class="text-sm text-secondary">
      {{
        benchmark
          ? t('askJoobyBenchmark.start.benchmarkHint')
          : load
            ? t('askJoobyBenchmark.start.loadHint')
            : t('askJoobyBenchmark.start.compatibilityHint')
      }}
    </p>

    <ApiAlert v-if="reasons.length > 0" key="reasons" data-testid="benchmark-start-reasons">
      <ul>
        <li v-for="reason in reasons" :key="reason" dir="auto">{{ reason }}</li>
      </ul>
    </ApiAlert>

    <div v-if="benchmark" key="options" class="flex flex-col gap-3">
      <fieldset class="fieldset max-w-xs">
        <label class="label" :for="`${uid}-repeats`">{{
          t('askJoobyBenchmark.start.repeats')
        }}</label>
        <input
          :id="`${uid}-repeats`"
          v-model.number="repeats"
          type="number"
          min="1"
          max="10"
          class="input input-sm w-full font-mono tabular-nums"
          data-testid="benchmark-start-repeats"
        />
      </fieldset>
      <fieldset class="fieldset">
        <legend class="fieldset-legend">{{ t('askJoobyBenchmark.start.areas') }}</legend>
        <p class="label whitespace-normal">{{ t('askJoobyBenchmark.start.areasHint') }}</p>
        <div class="grid gap-x-6 gap-y-1 sm:grid-cols-2 lg:grid-cols-3">
          <label
            v-for="id in areas"
            :key="id"
            class="flex min-h-8 cursor-pointer items-center gap-3 text-sm text-base-content"
          >
            <input
              v-model="chosen"
              type="checkbox"
              class="toggle toggle-sm toggle-primary shrink-0"
              :value="id"
              :data-testid="`benchmark-start-area-${id}`"
            />
            <span>{{ t(areaLabelKey(id)) }}</span>
          </label>
        </div>
      </fieldset>
    </div>

    <div v-if="load" key="load" class="flex flex-wrap gap-3">
      <fieldset class="fieldset max-w-xs">
        <label class="label" :for="`${uid}-concurrency`">{{
          t('askJoobyBenchmark.start.maxInFlight')
        }}</label>
        <input
          :id="`${uid}-concurrency`"
          v-model.number="maxConcurrency"
          type="number"
          min="1"
          max="64"
          class="input input-sm w-full font-mono tabular-nums"
          data-testid="benchmark-start-concurrency"
        />
      </fieldset>
      <fieldset class="fieldset max-w-xs">
        <label class="label" :for="`${uid}-prompt-tokens`">{{
          t('askJoobyBenchmark.start.promptTokens')
        }}</label>
        <input
          :id="`${uid}-prompt-tokens`"
          v-model.number="promptTokens"
          type="number"
          min="1000"
          max="100000"
          class="input input-sm w-full font-mono tabular-nums"
          data-testid="benchmark-start-prompt-tokens"
        />
      </fieldset>
    </div>

    <div class="flex flex-wrap justify-end gap-2">
      <button type="button" class="btn btn-sm" @click="emit('cancel')">
        {{ t('crud.close') }}
      </button>
      <button
        type="button"
        class="btn btn-sm btn-primary"
        :disabled="start.isPending.value"
        data-testid="benchmark-start"
        @click="ask"
      >
        {{ t('askJoobyBenchmark.start.run') }}
      </button>
    </div>

    <ConfirmDialog
      id="benchmark-egress"
      :open="confirming"
      :title="t('askJoobyBenchmark.egress.title')"
      :body="t('askJoobyBenchmark.egress.body')"
      :confirm-label="t('askJoobyBenchmark.egress.confirm')"
      :cancel-label="t('crud.close')"
      :confirm-disabled="!consent || start.isPending.value"
      @confirm="confirm"
      @cancel="confirming = false"
    >
      <label class="flex cursor-pointer items-start gap-3 text-sm text-base-content">
        <input
          v-model="consent"
          type="checkbox"
          class="toggle toggle-sm toggle-primary mt-0.5 shrink-0"
          data-testid="benchmark-egress-consent"
        />
        <span>{{ t('askJoobyBenchmark.egress.consent') }}</span>
      </label>
    </ConfirmDialog>
  </PanelCard>
</template>
