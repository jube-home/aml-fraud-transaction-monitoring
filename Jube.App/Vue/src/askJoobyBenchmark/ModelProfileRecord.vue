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
import { computed, ref, useId, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { SlidersHorizontal } from 'lucide-vue-next'
import { ApiError } from '../api/useApi'
import ApiAlert from '../components/ApiAlert.vue'
import ConfirmDialog from '../components/ConfirmDialog.vue'
import PanelCard from '../components/PanelCard.vue'
import { useToasts } from '../stores/toasts'
import { validationReasons } from '../api/problems'
import BenchmarkRunsTable from './BenchmarkRunsTable.vue'
import ModelProfileKeyCard from './ModelProfileKeyCard.vue'
import {
  dialectLabelKey,
  dialects,
  emptyProfile,
  memoryTiers,
  modelBenchmarkApi,
  platformValues,
  profileInput,
  profileKey,
  profilesKey,
  tierLabelKey,
  kinds,
  type ModelProfile,
  type ModelProfileInput,
} from './modelBenchmarkApi'

const props = defineProps<{ guid?: string }>()

const emit = defineEmits<{
  saved: [guid: string]
  deleted: []
  cancel: []
  start: [kind: number]
  openRun: [guid: string]
}>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()
const uid = useId()

const loaded = useQuery({
  queryKey: computed(() => profileKey(props.guid ?? '')),
  queryFn: () => modelBenchmarkApi.profile(props.guid ?? ''),
  enabled: computed(() => props.guid !== undefined),
  retry: false,
})

const form = ref<ModelProfileInput>(emptyProfile())
const reasons = ref<string[]>([])
const confirming = ref(false)

watch(
  () => loaded.data.value,
  (profile) => {
    if (profile) form.value = profileInput(profile)
  },
  { immediate: true },
)

const profile = computed<ModelProfile | null>(() => loaded.data.value ?? null)
const creating = computed(() => props.guid === undefined)
const platform = computed(() => (profile.value ? platformValues(profile.value) : []))

function failure(error: unknown): void {
  if (error instanceof ApiError && error.kind === 'validation') {
    reasons.value = validationReasons(error, t('crud.refused'))

    return
  }

  toasts.apiError(error)
}

const save = useMutation({
  mutationFn: () =>
    creating.value
      ? modelBenchmarkApi.createProfile(form.value)
      : modelBenchmarkApi.updateProfile(form.value),
  onSuccess: (saved) => {
    reasons.value = []
    toasts.success(t('crud.saved'))
    void client.invalidateQueries({ queryKey: profilesKey })
    emit('saved', saved.guid)
  },
  onError: failure,
})

const remove = useMutation({
  mutationFn: () => modelBenchmarkApi.removeProfile(props.guid ?? ''),
  onSuccess: () => {
    confirming.value = false
    toasts.success(t('crud.deleted'))
    void client.invalidateQueries({ queryKey: profilesKey })
    emit('deleted')
  },
  onError: (error) => {
    confirming.value = false
    failure(error)
  },
})

function number(value: string): number | null {
  return value.trim() === '' ? null : Number(value)
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" data-testid="model-profile-record">
    <ApiAlert v-if="loaded.isError.value" key="failed" data-testid="model-profile-failed">
      {{ t('askJoobyBenchmark.failed') }}
    </ApiAlert>

    <template v-else>
      <PanelCard>
        <ApiAlert v-if="reasons.length > 0" key="reasons" data-testid="model-profile-reasons">
          <ul>
            <li v-for="reason in reasons" :key="reason" dir="auto">{{ reason }}</li>
          </ul>
        </ApiAlert>

        <form
          class="grid gap-x-6 gap-y-3 md:grid-cols-2"
          data-testid="model-profile-form"
          @submit.prevent="save.mutate()"
        >
          <fieldset class="fieldset">
            <label class="label" :for="`${uid}-name`">{{
              t('askJoobyBenchmark.columns.name')
            }}</label>
            <input
              :id="`${uid}-name`"
              v-model="form.name"
              class="input input-sm w-full"
              dir="auto"
              required
              data-testid="profile-name"
            />
          </fieldset>
          <fieldset class="fieldset">
            <label class="label" :for="`${uid}-model`">{{
              t('askJoobyBenchmark.columns.model')
            }}</label>
            <input
              :id="`${uid}-model`"
              v-model="form.model"
              class="input input-sm w-full font-mono"
              dir="ltr"
              required
              data-testid="profile-model"
            />
          </fieldset>
          <fieldset class="fieldset md:col-span-2">
            <label class="label" :for="`${uid}-endpoint`">{{
              t('askJoobyBenchmark.fields.endpoint')
            }}</label>
            <input
              :id="`${uid}-endpoint`"
              v-model="form.endpoint"
              class="input input-sm w-full font-mono"
              dir="ltr"
              required
              data-testid="profile-endpoint"
            />
          </fieldset>
          <fieldset class="fieldset md:col-span-2">
            <label class="label" :for="`${uid}-description`">{{
              t('askJoobyBenchmark.fields.description')
            }}</label>
            <textarea
              :id="`${uid}-description`"
              v-model="form.description"
              class="textarea w-full"
              dir="auto"
              rows="2"
            ></textarea>
          </fieldset>
          <fieldset class="fieldset">
            <label class="label" :for="`${uid}-tier`">{{
              t('askJoobyBenchmark.columns.tier')
            }}</label>
            <select
              :id="`${uid}-tier`"
              v-model.number="form.memoryTierId"
              class="select select-sm w-full"
              data-testid="profile-tier"
            >
              <option v-for="id in memoryTiers" :key="id" :value="id">
                {{ t(tierLabelKey(id)) }}
              </option>
            </select>
          </fieldset>
          <fieldset class="fieldset">
            <label class="label" :for="`${uid}-parameters`">{{
              t('askJoobyBenchmark.fields.parameterBillions')
            }}</label>
            <input
              :id="`${uid}-parameters`"
              :value="form.parameterBillions ?? ''"
              type="number"
              min="0"
              step="any"
              class="input input-sm w-full font-mono tabular-nums"
              @input="form.parameterBillions = number(($event.target as HTMLInputElement).value)"
            />
          </fieldset>
          <fieldset class="fieldset">
            <label class="label" :for="`${uid}-dialect`">{{
              t('askJoobyBenchmark.columns.dialect')
            }}</label>
            <select
              :id="`${uid}-dialect`"
              v-model.number="form.thinkingDialectId"
              class="select select-sm w-full"
              data-testid="profile-dialect"
            >
              <option v-for="id in dialects" :key="id" :value="id">
                {{ t(dialectLabelKey(id)) }}
              </option>
            </select>
          </fieldset>
          <fieldset class="fieldset">
            <label class="label" :for="`${uid}-tokens`">{{
              t('askJoobyBenchmark.fields.maxOutputTokens')
            }}</label>
            <input
              :id="`${uid}-tokens`"
              :value="form.maxOutputTokens ?? ''"
              type="number"
              min="1"
              class="input input-sm w-full font-mono tabular-nums"
              @input="form.maxOutputTokens = number(($event.target as HTMLInputElement).value)"
            />
          </fieldset>
          <div class="flex flex-wrap gap-x-8 gap-y-1">
            <label class="flex min-h-8 cursor-pointer items-center gap-3 text-base-content">
              <input
                v-model="form.enableThinking"
                type="checkbox"
                class="toggle toggle-sm toggle-primary shrink-0"
                data-testid="profile-enable-thinking"
              />
              <span class="text-sm font-medium">{{
                t('askJoobyBenchmark.fields.enableThinking')
              }}</span>
            </label>
            <label class="flex min-h-8 cursor-pointer items-center gap-3 text-base-content">
              <input
                v-model="form.planningCallThinking"
                type="checkbox"
                class="toggle toggle-sm toggle-primary shrink-0"
                data-testid="profile-planning-thinking"
              />
              <span class="text-sm font-medium">{{
                t('askJoobyBenchmark.fields.planningCallThinking')
              }}</span>
            </label>
          </div>
          <div class="flex flex-wrap gap-x-8 gap-y-1">
            <label class="flex min-h-8 cursor-pointer items-center gap-3 text-base-content">
              <input
                v-model="form.thirdParty"
                type="checkbox"
                class="toggle toggle-sm toggle-primary shrink-0"
                data-testid="profile-third-party"
              />
              <span class="text-sm font-medium">{{
                t('askJoobyBenchmark.fields.thirdParty')
              }}</span>
            </label>
            <label class="flex min-h-8 cursor-pointer items-center gap-3 text-base-content">
              <input
                v-model="form.baseline"
                type="checkbox"
                class="toggle toggle-sm toggle-primary shrink-0"
                data-testid="profile-baseline"
              />
              <span class="text-sm font-medium">{{ t('askJoobyBenchmark.baseline') }}</span>
            </label>
            <label class="flex min-h-8 cursor-pointer items-center gap-3 text-base-content">
              <input
                v-model="form.active"
                type="checkbox"
                class="toggle toggle-sm toggle-primary shrink-0"
                data-testid="profile-active"
              />
              <span class="text-sm font-medium">{{ t('askJoobyBenchmark.fields.active') }}</span>
            </label>
          </div>

          <div class="flex flex-wrap items-center justify-end gap-2 md:col-span-2">
            <button
              v-if="!creating"
              key="delete"
              type="button"
              class="btn btn-sm btn-error btn-outline"
              data-testid="model-profile-delete"
              @click="confirming = true"
            >
              {{ t('crud.delete') }}
            </button>
            <button
              v-if="creating"
              key="cancel"
              type="button"
              class="btn btn-sm btn-ghost"
              @click="emit('cancel')"
            >
              {{ t('crud.close') }}
            </button>
            <button
              type="submit"
              class="btn btn-sm btn-primary"
              :disabled="save.isPending.value"
              data-testid="model-profile-save"
            >
              {{ creating ? t('crud.create') : t('crud.save') }}
            </button>
          </div>
        </form>
      </PanelCard>

      <template v-if="profile">
        <ModelProfileKeyCard :guid="profile.guid" :key-set="profile.apiKeySet" />

        <BenchmarkRunsTable :profile-guid="profile.guid" @open="(run) => emit('openRun', run)">
          <template #actions>
            <span class="ms-auto text-sm text-secondary">{{
              t('askJoobyBenchmark.run.start')
            }}</span>
            <button
              type="button"
              class="btn btn-sm"
              data-testid="model-profile-start-compatibility"
              @click="emit('start', kinds.compatibility)"
            >
              {{ t('askJoobyBenchmark.kinds.1') }}
            </button>
            <button
              type="button"
              class="btn btn-sm btn-primary"
              data-testid="model-profile-start-benchmark"
              @click="emit('start', kinds.benchmark)"
            >
              {{ t('askJoobyBenchmark.kinds.2') }}
            </button>
            <button
              type="button"
              class="btn btn-sm"
              data-testid="model-profile-start-load"
              @click="emit('start', kinds.load)"
            >
              {{ t('askJoobyBenchmark.kinds.3') }}
            </button>
          </template>
        </BenchmarkRunsTable>

        <PanelCard
          :level="2"
          :title="t('askJoobyBenchmark.platform.title')"
          :hint="t('askJoobyBenchmark.platform.hint')"
        >
          <template #icon>
            <SlidersHorizontal class="size-4" />
          </template>
          <dl class="grid grid-cols-[max-content_1fr] gap-x-6 gap-y-1 text-sm">
            <template v-for="entry in platform" :key="entry.key">
              <dt class="font-mono text-secondary">{{ entry.key }}</dt>
              <dd class="font-mono break-all" dir="ltr">{{ entry.value }}</dd>
            </template>
          </dl>
        </PanelCard>
      </template>
    </template>

    <ConfirmDialog
      id="model-profile-delete"
      :open="confirming"
      :title="t('crud.confirmTitle')"
      :body="t('askJoobyBenchmark.profile.deleteBody')"
      :confirm-label="t('crud.delete')"
      :cancel-label="t('crud.close')"
      @confirm="remove.mutate()"
      @cancel="confirming = false"
    />
  </div>
</template>
