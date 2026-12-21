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
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQueryClient } from '@tanstack/vue-query'
import { Eraser, FilePenLine, Save, X } from 'lucide-vue-next'
import { validationReasons } from '../api/problems'
import { ApiError } from '../api/useApi'
import ApiAlert from '../components/ApiAlert.vue'
import PanelCard from '../components/PanelCard.vue'
import { useToasts } from '../stores/toasts'
import {
  environmentSettingApi,
  environmentSettingKey,
  overrideLimit,
  overrideReady,
  overrideRequest,
  sourceLabelKey,
  type EnvironmentSetting,
} from './environmentSettingsApi'

const props = defineProps<{ setting: EnvironmentSetting; conflicted: boolean }>()

const emit = defineEmits<{
  conflict: [value: boolean]
  dirty: [value: boolean]
  done: []
  close: []
}>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()

const text = ref(props.setting.overrideValue ?? '')
const allInstances = ref(false)
const reasons = ref<string[]>(props.conflicted ? [t('environmentSettings.conflict')] : [])

const dirty = computed(
  () => text.value !== (props.setting.overrideValue ?? '') || allInstances.value,
)

watch(dirty, (value) => emit('dirty', value), { immediate: true })

const heading = computed(() => t('crud.editTitle', { area: t('environmentSettings.columns.key') }))

function failure(error: unknown): void {
  if (error instanceof ApiError && error.kind === 'validation') {
    reasons.value = validationReasons(error, t('environmentSettings.refused'))

    return
  }

  if (error instanceof ApiError && error.kind === 'conflict') {
    reasons.value = [t('environmentSettings.conflict')]
    emit('conflict', true)
    void client.invalidateQueries({ queryKey: environmentSettingKey })

    return
  }

  toasts.apiError(error)
}

const save = useMutation({
  mutationFn: (value: string | null) =>
    environmentSettingApi.set(overrideRequest(props.setting, value, allInstances.value)),
  onMutate: () => {
    reasons.value = []
    emit('conflict', false)
  },
  onSuccess: (_result, value) => {
    toasts.success(
      value === null ? t('environmentSettings.cleared') : t('environmentSettings.saved'),
    )
    void client.invalidateQueries({ queryKey: environmentSettingKey })
    emit('done')
  },
  onError: failure,
})
</script>

<template>
  <section class="card card-border border-base-300 bg-base-100" :aria-label="heading">
    <header
      class="flex flex-wrap items-center gap-3 rounded-t-box border-b-2 border-b-accent bg-primary px-5 py-3 text-primary-content"
    >
      <FilePenLine aria-hidden="true" class="size-5" />
      <h3 class="text-base font-semibold">{{ heading }}</h3>
      <span class="badge badge-sm font-mono" dir="auto">{{ setting.key }}</span>
    </header>

    <div class="flex flex-col gap-4 p-5">
      <ApiAlert
        v-if="reasons.length > 0"
        key="reasons"
        class="text-sm"
        data-testid="environment-setting-reasons"
      >
        <ul class="flex flex-col gap-1">
          <li v-for="(reason, index) in reasons" :key="index" dir="auto">{{ reason }}</li>
        </ul>
      </ApiAlert>

      <PanelCard :title="t('environmentSettings.record.reported')" compact>
        <dl class="grid gap-x-6 gap-y-2 text-sm sm:grid-cols-[max-content_1fr]">
          <dt class="text-secondary">{{ t('environmentSettings.columns.instance') }}</dt>
          <dd class="font-mono" dir="auto">{{ setting.instance }}</dd>
          <dt class="text-secondary">{{ t('environmentSettings.columns.running') }}</dt>
          <dd class="font-mono break-all" dir="auto" data-testid="environment-setting-running">
            {{ setting.value || '–' }}
          </dd>
          <dt class="text-secondary">{{ t('environmentSettings.columns.source') }}</dt>
          <dd>{{ t(sourceLabelKey(setting.sourceId)) }}</dd>
        </dl>
      </PanelCard>

      <PanelCard :title="t('environmentSettings.columns.override')" compact>
        <label class="flex flex-col gap-1">
          <span class="sr-only">{{ t('environmentSettings.columns.override') }}</span>
          <textarea
            v-model="text"
            class="textarea w-full font-mono"
            rows="3"
            :maxlength="overrideLimit"
            data-testid="environment-setting-input"
          ></textarea>
          <span class="text-xs text-base-content/70">{{
            t('environmentSettings.overrideHelp')
          }}</span>
        </label>

        <label class="flex items-center gap-2 text-sm">
          <input
            v-model="allInstances"
            type="checkbox"
            class="checkbox checkbox-sm"
            data-testid="environment-setting-all"
          />
          <span>{{ t('environmentSettings.allInstances') }}</span>
        </label>
      </PanelCard>
    </div>

    <footer
      class="sticky bottom-0 z-10 flex flex-wrap items-center gap-2 rounded-b-box border-t border-base-300 bg-base-100 px-5 py-3"
    >
      <span v-if="dirty" key="dirty" class="flex items-center gap-2 text-sm font-medium">
        <span class="status status-warning" aria-hidden="true"></span>
        {{ t('crud.unsaved') }}
      </span>
      <span v-else key="clean" class="flex items-center gap-2 text-sm text-secondary">
        <span class="status status-success" aria-hidden="true"></span>
        {{ t('crud.upToDate') }}
      </span>
      <div class="ms-auto flex flex-wrap items-center gap-2">
        <button
          type="button"
          class="btn btn-sm btn-error btn-outline"
          :disabled="save.isPending.value || !setting.overrideValue"
          data-testid="environment-setting-clear"
          @click="save.mutate(null)"
        >
          <Eraser aria-hidden="true" class="size-4" />
          {{ t('environmentSettings.clear') }}
        </button>
        <button
          type="button"
          class="btn btn-sm btn-ghost"
          data-testid="environment-setting-close"
          @click="emit('close')"
        >
          <X aria-hidden="true" class="size-4" />
          {{ t('crud.close') }}
        </button>
        <button
          type="button"
          class="btn btn-sm btn-primary"
          :disabled="save.isPending.value || !overrideReady(text)"
          data-testid="environment-setting-save"
          @click="save.mutate(text)"
        >
          <Save aria-hidden="true" class="size-4" />
          {{ t('environmentSettings.save') }}
        </button>
      </div>
    </footer>
  </section>
</template>
