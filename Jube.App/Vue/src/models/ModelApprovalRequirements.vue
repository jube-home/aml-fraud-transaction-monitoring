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
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { Save, UserCheck, Undo2 } from 'lucide-vue-next'
import { describeApiError } from '../api/problems'
import { queryKeys } from '../api/queryKeys'
import PanelCard from '../components/PanelCard.vue'
import ProblemAlert from '../components/ProblemAlert.vue'
import { useDirtyGuard } from '../composables/useDirtyGuard'
import { formModelApi } from '../formModel/api'
import type { FormModel } from '../formModel/types'
import { approvalKindLabelKey } from '../integrity/labels'
import { useToasts } from '../stores/toasts'
import {
  entriesKey,
  entriesOf,
  requirementField,
  requirementKinds,
  requirementMaximum,
  requirementMinimum,
  requirementStart,
  requirementValid,
  requirementsOf,
  type RequirementEntries,
} from './approvalRequirements'

const props = defineProps<{ modelId: number; form: FormModel }>()

const emit = defineEmits<{ dirty: [dirty: boolean] }>()

const { t } = useI18n()
const toasts = useToasts()
const queryClient = useQueryClient()

const entries = ref<RequirementEntries>(new Map())
const reasons = ref<string[]>([])

const record = useQuery({
  queryKey: computed(() => queryKeys.formRecord(props.form.area, props.modelId)),
  queryFn: () => formModelApi.record(props.form, props.modelId),
  retry: false,
})

const original = computed(() => entriesOf(record.data.value ?? undefined))

watch(
  original,
  (next) => {
    entries.value = new Map(next)
  },
  { immediate: true },
)

const rows = computed(() =>
  requirementKinds.map((kind) => {
    const text = entries.value.get(kind)

    return {
      kind,
      name: t(approvalKindLabelKey(kind)),
      own: text !== undefined,
      text: text ?? '',
      invalid: text !== undefined && !requirementValid(text),
      none: text !== undefined && requirementValid(text) && Number(text) === requirementMinimum,
    }
  }),
)

const dirty = computed(() => entriesKey(entries.value) !== entriesKey(original.value))
const invalid = computed(() => rows.value.some((row) => row.invalid))

useDirtyGuard(dirty, () => t('crud.leave'))

watch(dirty, (value) => emit('dirty', value))

function setOwn(kind: number, own: boolean): void {
  const next = new Map(entries.value)

  if (own) next.set(kind, original.value.get(kind) ?? String(requirementStart))
  else next.delete(kind)

  entries.value = next
}

function setText(kind: number, text: string): void {
  const next = new Map(entries.value)

  next.set(kind, text.trim())
  entries.value = next
}

function discard(): void {
  entries.value = new Map(original.value)
  reasons.value = []
}

const save = useMutation({
  mutationFn: async () => {
    const current = await formModelApi.record(props.form, props.modelId)

    return formModelApi.update(props.form, {
      ...current,
      [requirementField]: requirementsOf(entries.value),
    })
  },
  onSuccess: async () => {
    reasons.value = []
    toasts.success(t('models.approvals.saved'))
    await Promise.all([
      queryClient.invalidateQueries({ queryKey: queryKeys.service(props.form.area) }),
      queryClient.invalidateQueries({ queryKey: queryKeys.approvalAll() }),
      queryClient.invalidateQueries({ queryKey: queryKeys.integrityPendingAll() }),
    ])
  },
  onError: (error) => {
    reasons.value = describeApiError(error, {
      failed: t('models.approvals.saveFailed'),
      refused: t('errors.forbidden'),
    })
  },
})

defineExpose({ dirty })
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" data-testid="model-approval-requirements">
    <p
      v-if="record.isError.value"
      key="error"
      role="alert"
      class="alert alert-error"
      data-testid="approval-requirements-failed"
    >
      {{ t('models.approvals.loadFailed') }}
    </p>
    <div
      v-else-if="record.isPending.value"
      key="pending"
      class="skeleton h-32 w-full"
      role="status"
    >
      <span class="sr-only">{{ t('crud.loading') }}</span>
    </div>
    <PanelCard
      v-else
      key="card"
      :title="t('models.approvals.title')"
      :level="2"
      :hint="t('models.approvals.intro')"
    >
      <template #icon>
        <UserCheck class="size-4" />
      </template>

      <ProblemAlert
        v-if="reasons.length > 0"
        key="problem"
        :reasons="reasons"
        data-testid="approval-requirements-problem"
      />

      <ul class="grid gap-x-6 gap-y-1 md:grid-cols-2" data-testid="approval-requirements-rows">
        <li
          v-for="row in rows"
          :key="row.kind"
          class="flex flex-col gap-1"
          :data-testid="`approval-requirement-row-${row.kind}`"
        >
          <div class="flex min-h-10 items-center gap-3">
            <label
              class="label min-w-0 flex-1 cursor-pointer justify-start gap-3 text-base-content"
            >
              <input
                type="checkbox"
                class="toggle toggle-sm toggle-primary"
                :checked="row.own"
                :disabled="save.isPending.value"
                :data-testid="`approval-requirement-own-${row.kind}`"
                @change="setOwn(row.kind, ($event.target as HTMLInputElement).checked)"
              />
              <span class="flex-1 whitespace-normal">{{ row.name }}</span>
            </label>
            <span
              v-if="row.none"
              key="none"
              class="badge badge-sm badge-warning font-mono"
              :data-testid="`approval-requirement-none-${row.kind}`"
            >
              {{ t('models.approvals.none') }}
            </span>
            <input
              v-if="row.own"
              key="number"
              type="number"
              inputmode="numeric"
              step="1"
              :min="requirementMinimum"
              :max="requirementMaximum"
              :class="['input input-sm w-20 font-mono', row.invalid ? 'input-error' : '']"
              :value="row.text"
              :disabled="save.isPending.value"
              :aria-label="t('models.approvals.number', { kind: row.name })"
              :aria-invalid="row.invalid"
              :data-testid="`approval-requirement-number-${row.kind}`"
              @input="setText(row.kind, ($event.target as HTMLInputElement).value)"
            />
            <span
              v-else
              key="default"
              class="badge badge-sm font-mono"
              :data-testid="`approval-requirement-default-${row.kind}`"
            >
              {{ t('models.approvals.default') }}
            </span>
          </div>
          <p
            v-if="row.invalid"
            role="alert"
            class="text-sm text-error"
            :data-testid="`approval-requirement-range-${row.kind}`"
          >
            {{ t('models.approvals.range', { min: requirementMinimum, max: requirementMaximum }) }}
          </p>
        </li>
      </ul>

      <div class="flex items-center gap-2 border-t border-base-300 pt-3">
        <button
          type="button"
          class="btn btn-sm btn-primary"
          :disabled="!dirty || invalid || save.isPending.value"
          data-testid="approval-requirements-save"
          @click="save.mutate()"
        >
          <Save aria-hidden="true" class="size-4" />
          {{ t('crud.save') }}
        </button>
        <button
          type="button"
          class="btn btn-sm"
          :disabled="!dirty || save.isPending.value"
          data-testid="approval-requirements-discard"
          @click="discard"
        >
          <Undo2 aria-hidden="true" class="size-4" />
          {{ t('models.approvals.discard') }}
        </button>
        <span
          v-if="dirty"
          class="badge badge-sm font-mono"
          data-testid="approval-requirements-dirty"
        >
          {{ t('crud.unsaved') }}
        </span>
      </div>
    </PanelCard>
  </div>
</template>
