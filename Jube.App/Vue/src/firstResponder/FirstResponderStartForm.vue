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
import { CalendarClock, GitCompareArrows, Play } from 'lucide-vue-next'
import { validationReasons } from '../api/problems'
import { ApiError } from '../api/useApi'
import ApiAlert from '../components/ApiAlert.vue'
import FieldHelp from '../components/FieldHelp.vue'
import PanelCard from '../components/PanelCard.vue'
import { refusalMessage, useToasts } from '../stores/toasts'
import {
  firstResponderApi,
  contrastReady,
  contrastRequest,
  firstResponderChoices,
  firstResponderContrastChoices,
  firstResponderKey,
  windowBounds,
  windowReady,
  windowRequest,
  type FirstResponderChoice,
  type FirstResponderContrastChoice,
} from './firstResponderApi'

const emit = defineEmits<{ started: [guid: string]; cancel: [] }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()

const choice = ref<FirstResponderChoice>('quarter')
const from = ref('')
const to = ref('')
const contrastChoice = ref<FirstResponderContrastChoice>('before')
const contrastFrom = ref('')
const contrastTo = ref('')
const reasons = ref<string[]>([])

const ready = computed(
  () =>
    windowReady(choice.value, from.value, to.value) &&
    contrastReady(contrastChoice.value, contrastFrom.value, contrastTo.value),
)

function request() {
  const now = new Date()

  return {
    ...windowRequest(choice.value, now, from.value, to.value),
    ...contrastRequest(
      contrastChoice.value,
      windowBounds(choice.value, now, from.value, to.value),
      contrastFrom.value,
      contrastTo.value,
    ),
  }
}

function failure(error: unknown): void {
  if (error instanceof ApiError && error.kind === 'validation') {
    reasons.value = validationReasons(error, t('firstResponder.start.refused'))

    return
  }

  if (error instanceof ApiError && error.kind === 'conflict') {
    reasons.value = [refusalMessage(error) ?? t('firstResponder.start.busy')]

    return
  }

  toasts.apiError(error)
}

const start = useMutation({
  mutationFn: () => firstResponderApi.start(request()),
  onMutate: () => {
    reasons.value = []
  },
  onSuccess: (created) => {
    toasts.success(t('firstResponder.start.started'))
    void client.invalidateQueries({ queryKey: firstResponderKey })
    emit('started', created.guid)
  },
  onError: failure,
})
</script>

<template>
  <PanelCard :level="2">
    <template #icon>
      <Play class="size-4 rtl:-scale-x-100" />
    </template>
    <template #actions>
      <FieldHelp :label="t('firstResponder.run')" :text="t('firstResponder.start.guide')" />
    </template>

    <ApiAlert
      v-if="reasons.length > 0"
      key="reasons"
      class="text-sm"
      data-testid="first-responder-start-reasons"
    >
      <ul class="flex flex-col gap-1">
        <li v-for="(reason, index) in reasons" :key="index" dir="auto">{{ reason }}</li>
      </ul>
    </ApiAlert>

    <div class="grid items-start gap-4 lg:grid-cols-2">
      <PanelCard :title="t('firstResponder.start.window')" compact class="min-w-0">
        <template #icon>
          <CalendarClock class="size-4" />
        </template>
        <fieldset class="flex min-w-0 flex-col gap-3" data-testid="first-responder-form">
          <legend class="sr-only">{{ t('firstResponder.start.window') }}</legend>
          <div class="join join-vertical self-start 2xl:join-horizontal">
            <input
              v-for="option in firstResponderChoices"
              :key="option"
              v-model="choice"
              type="radio"
              name="first-responder-window"
              class="join-item btn btn-sm"
              :value="option"
              :aria-label="t(`firstResponder.start.choices.${option}`)"
              :data-testid="`first-responder-choice-${option}`"
            />
          </div>

          <div v-if="choice === 'custom'" key="custom" class="grid gap-3 sm:grid-cols-2">
            <label class="fieldset min-w-0">
              <span class="fieldset-legend">{{ t('firstResponder.start.from') }}</span>
              <input
                v-model="from"
                type="datetime-local"
                class="input input-sm w-full"
                data-testid="first-responder-from"
              />
              <span class="label whitespace-normal">{{ t('firstResponder.start.fromHelp') }}</span>
            </label>
            <label class="fieldset min-w-0">
              <span class="fieldset-legend">{{ t('firstResponder.start.to') }}</span>
              <input
                v-model="to"
                type="datetime-local"
                class="input input-sm w-full"
                data-testid="first-responder-to"
              />
              <span class="label whitespace-normal">{{ t('firstResponder.start.toHelp') }}</span>
            </label>
          </div>
        </fieldset>
      </PanelCard>

      <PanelCard :title="t('firstResponder.start.contrast')" compact class="min-w-0">
        <template #icon>
          <GitCompareArrows class="size-4" />
        </template>
        <fieldset class="flex min-w-0 flex-col gap-3" data-testid="first-responder-contrast-form">
          <legend class="sr-only">{{ t('firstResponder.start.contrast') }}</legend>
          <div class="join join-vertical self-start 2xl:join-horizontal">
            <input
              v-for="option in firstResponderContrastChoices"
              :key="option"
              v-model="contrastChoice"
              type="radio"
              name="first-responder-contrast"
              class="join-item btn btn-sm"
              :value="option"
              :aria-label="t(`firstResponder.start.contrastChoices.${option}`)"
              :data-testid="`first-responder-contrast-${option}`"
            />
          </div>

          <div v-if="contrastChoice === 'custom'" key="custom" class="grid gap-3 sm:grid-cols-2">
            <label class="fieldset min-w-0">
              <span class="fieldset-legend">{{ t('firstResponder.start.from') }}</span>
              <input
                v-model="contrastFrom"
                type="datetime-local"
                class="input input-sm w-full"
                data-testid="first-responder-contrast-from"
              />
              <span class="label whitespace-normal">{{
                t('firstResponder.start.contrastFromHelp')
              }}</span>
            </label>
            <label class="fieldset min-w-0">
              <span class="fieldset-legend">{{ t('firstResponder.start.to') }}</span>
              <input
                v-model="contrastTo"
                type="datetime-local"
                class="input input-sm w-full"
                data-testid="first-responder-contrast-to"
              />
              <span class="label whitespace-normal">{{
                t('firstResponder.start.contrastToHelp')
              }}</span>
            </label>
          </div>
        </fieldset>
      </PanelCard>
    </div>

    <div class="flex flex-wrap justify-end gap-2 border-t border-base-300 pt-3">
      <button
        type="button"
        class="btn btn-sm"
        data-testid="first-responder-cancel"
        @click="emit('cancel')"
      >
        {{ t('firstResponder.start.cancel') }}
      </button>
      <span class="inline-flex" :title="ready ? undefined : t('firstResponder.start.incomplete')">
        <button
          type="button"
          class="btn btn-sm btn-primary"
          :disabled="!ready || start.isPending.value"
          data-testid="first-responder-start"
          @click="start.mutate()"
        >
          <Play class="size-4 rtl:-scale-x-100" aria-hidden="true" />
          {{ t('firstResponder.run') }}
        </button>
      </span>
    </div>
  </PanelCard>
</template>
