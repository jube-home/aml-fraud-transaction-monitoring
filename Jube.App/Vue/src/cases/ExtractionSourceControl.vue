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
import {computed, ref, watch} from 'vue'
import {useI18n} from 'vue-i18n'
import {keepPreviousData, useQuery} from '@tanstack/vue-query'
import {CircleAlert} from 'lucide-vue-next'
import {ApiError} from '../api/useApi'
import {useDebounced} from '../composables/useDebounced'
import type {FormField, RecordValues} from '../formModel/types'
import ExtractionCompositionEditor from './ExtractionCompositionEditor.vue'
import ExtractionPreviewTable from './ExtractionPreviewTable.vue'
import ExtractionSourcePicker from './ExtractionSourcePicker.vue'
import {
  compositionKinds,
  emptyGuid,
  kind,
  missing,
  parseComposition,
  reconcile,
  serialiseComposition,
  type Composition,
} from './extractionComposition'
import {extractionSourceApi, isChosen, type SourceField} from './extractionSourceApi'

const props = defineProps<{ field: FormField; values: RecordValues; disabled?: boolean }>()

const emit = defineEmits<{ change: [name: string, value: unknown] }>()

const {t} = useI18n()

const workflowId = computed(() => Number(props.values.caseWorkflowId) || 0)
const guid = computed(() => String(props.values[props.field.name] ?? ''))
const memberId = computed(() => Number(props.values.sourceMemberId ?? 0))

const kindId = computed(() => Number(props.values.compositionKindId ?? 0))
const composition = ref<Composition>(parseComposition(props.values.composition))
const revision = ref(0)
let sent = String(props.values.composition ?? '')
let single: { guid: string; memberId: number } | undefined

watch(
  () => String(props.values.composition ?? ''),
  (text) => {
    if (text === sent) return

    sent = text
    single = undefined
    composition.value = parseComposition(text)
    revision.value++
  },
)

watch(
  () => props.values.id,
  () => {
    single = undefined
  },
)

const serialised = computed(() => serialiseComposition(kindId.value, composition.value))
const settled = useDebounced(serialised, 350)

const fields = useQuery({
  queryKey: computed(() => ['lookup', 'extractionSource', workflowId.value] as const),
  queryFn: () => extractionSourceApi.fields(workflowId.value),
  enabled: computed(() => workflowId.value > 0),
  retry: false,
})

const chosen = computed(() =>
  fields.data.value?.find((field) => isChosen(field, guid.value, memberId.value)),
)

const legacyPath = computed(() =>
  kindId.value === 0 && !guid.value ? String(props.values.legacyXPath ?? '') : '',
)

const absent = computed(() => missing(kindId.value, composition.value))

const preview = useQuery({
  queryKey: computed(
    () => ['lookup', 'extractionPreview', workflowId.value, guid.value, memberId.value] as const,
  ),
  queryFn: async () =>
    (await extractionSourceApi.preview(workflowId.value, guid.value, memberId.value)) ?? null,
  enabled: computed(() => kindId.value === 0 && !!chosen.value),
  retry: false,
})

const composed = useQuery({
  queryKey: computed(
    () =>
      ['lookup', 'extractionComposition', workflowId.value, kindId.value, settled.value] as const,
  ),
  queryFn: async () =>
    (await extractionSourceApi.previewComposition(workflowId.value, kindId.value, settled.value)) ??
    null,
  enabled: computed(
    () =>
      kindId.value > 0 &&
      workflowId.value > 0 &&
      absent.value === null &&
      settled.value === serialised.value,
  ),
  placeholderData: keepPreviousData,
  retry: false,
})

const shown = computed(() => (kindId.value === 0 ? preview : composed))

const waiting = computed(
  () => shown.value.isFetching.value || (kindId.value > 0 && settled.value !== serialised.value),
)

const hint = computed(() => {
  if (kindId.value === 0)
    return chosen.value ? '' : t('extractionSource.composition.missing.source')

  const gap = absent.value

  return gap ? t(`extractionSource.composition.missing.${gap.reason}`, {number: gap.number}) : ''
})

const refusal = computed(() => {
  const error = shown.value.error.value

  if (!error) return ''

  const messages = error instanceof ApiError ? Object.values(error.fieldErrors).flat() : []

  return messages[0] ?? t('extractionSource.previewFailed')
})

function dataType(id: number): string {
  return t(`extractionSource.dataTypes.${id}`)
}

function choose(field: SourceField): void {
  emit('change', props.field.name, field.guid)
  emit('change', 'sourceMemberId', field.memberId)
}

function write(next: number, value: Composition): void {
  composition.value = value
  sent = next === 0 ? '' : serialiseComposition(next, value)
  emit('change', 'composition', next === 0 ? null : sent)
}

function chooseKind(event: Event): void {
  const next = Number((event.target as HTMLSelectElement).value)
  const before = chosen.value
  const all = fields.data.value ?? []

  if (kindId.value === 0 && before) single = {guid: guid.value, memberId: memberId.value}

  emit('change', 'compositionKindId', next)

  if (next === 0) {
    const first = all.find((field) => field.id === composition.value.inputs[0]?.id)
    const restored = single ?? first

    emit('change', props.field.name, restored?.guid ?? null)
    emit('change', 'sourceMemberId', restored?.memberId ?? 0)
    write(next, composition.value)

    return
  }

  emit('change', props.field.name, emptyGuid)
  emit('change', 'sourceMemberId', 0)

  const seeded =
    before && !composition.value.inputs.some((input) => input.id)
      ? {...composition.value, inputs: [{id: before.id}]}
      : composition.value

  write(next, all.length ? reconcile(next, seeded, all).composition : seeded)
  revision.value++
}
</script>

<template>
  <div class="@container min-w-0">
    <div
      class="grid min-w-0 gap-4"
      :class="kindId === kind.cases ? '' : '@4xl:grid-cols-2'"
      data-testid="extraction-source"
    >
      <div class="flex min-w-0 flex-col gap-3">
        <section class="card card-border card-sm border-base-300 bg-base-100 min-w-0">
          <div class="card-body">
            <label class="flex flex-col gap-2">
              <span class="card-title text-sm">{{ t('extractionSource.composition.kind') }}</span>
              <select
                class="select select-sm w-full"
                :disabled="disabled"
                data-testid="extraction-composition-kind"
                @change="chooseKind"
              >
                <option
                  v-for="item in compositionKinds"
                  :key="item"
                  :value="item"
                  :selected="item === kindId"
                >
                  {{ t(`extractionSource.composition.kinds.${item}`) }}
                </option>
              </select>
            </label>
            <p class="text-xs text-secondary" data-testid="extraction-kind-help">
              {{ t(`extractionSource.composition.kindHelp.${kindId}`) }}
              <template v-if="kindId > 0">
                {{ t('extractionSource.composition.notDrillable') }}
              </template>
            </p>

            <template v-if="kindId === 0">
              <ExtractionSourcePicker
                :name="field.name"
                :field-label="field.label"
                :fields="fields.data.value ?? []"
                :guid="guid"
                :member-id="memberId"
                :failed="fields.isError.value"
                :disabled="disabled"
                @choose="choose"
              />
              <div v-if="chosen" class="flex flex-wrap items-center gap-2">
                <span class="badge badge-ghost badge-sm">{{ dataType(chosen.dataTypeId) }}</span>
                <span v-if="chosen.archiveKey" class="badge badge-primary badge-soft badge-sm">
                  {{ t('extractionSource.archiveKey') }}
                </span>
                <output
                  class="min-w-0 font-mono text-xs break-all text-secondary"
                  dir="ltr"
                  :aria-label="t('extractionSource.path')"
                  data-testid="extraction-source-path"
                >{{ chosen.path }}
                </output
                >
              </div>
              <div
                v-if="legacyPath"
                class="flex flex-wrap items-center gap-2"
                data-testid="extraction-source-not-named"
              >
                <span class="badge badge-warning badge-soft badge-sm">
                  {{ t('extractionSource.sourceNotNamed') }}
                </span>
                <span class="text-xs text-secondary">{{ t('extractionSource.legacyPath') }}</span>
                <output
                  class="min-w-0 font-mono text-xs break-all text-secondary"
                  dir="ltr"
                  :aria-label="t('extractionSource.path')"
                >{{ legacyPath }}
                </output
                >
              </div>
            </template>
          </div>
        </section>

        <ExtractionCompositionEditor
          v-if="kindId > 0"
          :key="`${kindId}:${revision}`"
          :kind-id="kindId"
          :composition="composition"
          :fields="fields.data.value ?? []"
          :disabled="disabled"
          @change="write(kindId, $event)"
        />
      </div>

      <section
        class="card card-border card-sm border-base-300 bg-base-100 min-w-0 self-start w-full"
        aria-live="polite"
      >
        <div class="card-body">
          <h4 class="heading-title text-sm">
            {{ t('extractionSource.preview') }}
            <span
              v-if="waiting && !hint"
              class="loading loading-spinner loading-xs"
              :aria-label="t('extractionSource.reading')"
            ></span>
          </h4>
          <p
            v-if="hint"
            key="hint"
            class="rounded-box border-base-300 border border-dashed p-3 text-sm text-secondary"
            data-testid="extraction-preview-hint"
          >
            {{ hint }}
          </p>
          <div
            v-else-if="refusal"
            key="failed"
            role="alert"
            class="alert alert-error alert-soft text-sm"
            data-testid="extraction-preview-failed"
          >
            <CircleAlert aria-hidden="true" class="size-4"/>
            <span>{{ refusal }}</span>
          </div>
          <ExtractionPreviewTable
            v-else-if="shown.data.value"
            key="preview"
            :preview="shown.data.value"
            :class="waiting ? 'opacity-60' : ''"
          />
          <div v-else key="pending" class="skeleton h-24 w-full"></div>
        </div>
      </section>
    </div>
  </div>
</template>
