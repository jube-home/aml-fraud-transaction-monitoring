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
import { computed, reactive, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import CursorPager from '../../components/CursorPager.vue'
import DataGrid from '../../components/DataGrid.vue'
import { stateText } from '../../cases/detail/holdText'
import { useDirtyScope } from '../../composables/useDirtyScope'
import { useDiscardAsk } from '../../composables/useDiscardAsk'
import { useFormat } from '../../composables/useFormat'
import { useGridExpandLabels } from '../../composables/useGridExpandLabels'
import { usePagerLabels } from '../../composables/usePagerLabels'
import { directionFor } from '../../i18n'
import { defaultHoldFilters, holdLimits, holdsApi, type HoldFilters, type ModelHold } from './api'
import HeldPaymentSummary from './HeldPaymentSummary.vue'
import { holdColumns } from './holdsGrid'

const props = defineProps<{ modelId: number }>()

const { t, locale } = useI18n()
const format = useFormat()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()

const direction = computed(() => directionFor(locale.value))
const filters = reactive<HoldFilters>(defaultHoldFilters())
const cursors = ref<(number | null)[]>([null])
const cursor = computed(() => cursors.value[cursors.value.length - 1] ?? null)

const holds = useQuery({
  queryKey: computed(
    () => ['service', 'PaymentHold', props.modelId, { ...filters }, cursor.value] as const,
  ),
  queryFn: () => holdsApi.list(props.modelId, { ...filters }, cursor.value),
  retry: false,
})

const rows = computed(() => holds.data.value?.rows ?? [])
const ranges = computed(() => holds.data.value?.ranges ?? [])
const capped = computed(() => holds.data.value?.nextCursor != null)
const columns = computed(() => holdColumns({ t, dateTime: (value) => format.dateTime(value) }))

const typed = useDirtyScope()
const discard = useDiscardAsk()

async function mayDrop(): Promise<boolean> {
  return !typed.value || discard()
}

async function apply(patch: Partial<HoldFilters>, event?: Event): Promise<void> {
  if (!(await mayDrop())) {
    const control = event?.target as HTMLInputElement | undefined
    const key = Object.keys(patch)[0] as keyof HoldFilters

    if (control && 'value' in control) control.value = String(filters[key])

    return
  }

  Object.assign(filters, patch)
  cursors.value = [null]
}

function text(event: Event): string {
  return (event.target as HTMLInputElement | HTMLSelectElement).value
}

async function page(next: (number | null)[]): Promise<void> {
  if (await mayDrop()) cursors.value = next
}

function later(): void {
  const next = holds.data.value?.nextCursor

  if (next !== null && next !== undefined) void page([...cursors.value, next])
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-3" data-testid="held-payments">
    <p class="text-sm text-base-content/70">{{ t('models.holds.intro') }}</p>
    <div class="flex flex-wrap items-end gap-2" data-testid="held-payments-filters">
      <label class="flex flex-col gap-1">
        <span class="label text-xs">{{ t('models.holds.filter') }}</span>
        <select
          class="select select-sm w-36"
          :value="filters.stateId"
          data-testid="held-payments-state"
          @change="apply({ stateId: Number(text($event)) }, $event)"
        >
          <option v-for="id in [1, 2, 3, 4]" :key="id" :value="id">{{ stateText(t, id) }}</option>
          <option :value="0">{{ t('models.holds.all') }}</option>
        </select>
      </label>
      <label class="flex flex-col gap-1">
        <span class="label text-xs">{{ t('models.holds.request') }}</span>
        <select
          class="select select-sm w-48"
          :value="filters.requestFilterId"
          data-testid="held-payments-request"
          @change="apply({ requestFilterId: Number(text($event)) }, $event)"
        >
          <option :value="0">{{ t('models.holds.any') }}</option>
          <option v-for="id in [1, 2, 3]" :key="id" :value="id">
            {{ t(`models.holds.requestFilter.${id}`) }}
          </option>
        </select>
      </label>
      <label class="flex flex-col gap-1">
        <span class="label text-xs">{{ t('models.holds.range') }}</span>
        <select
          class="select select-sm w-44"
          :value="filters.rangeId"
          data-testid="held-payments-range"
          @change="apply({ rangeId: Number(text($event)) }, $event)"
        >
          <option :value="0">{{ t('models.holds.any') }}</option>
          <option v-for="range in ranges" :key="range.id" :value="range.id">
            {{ range.name }}
          </option>
        </select>
      </label>
      <label class="flex flex-col gap-1">
        <span class="label text-xs">{{ t('caseDetail.hold.duePeriod') }}</span>
        <select
          class="select select-sm w-36"
          :value="filters.dueId"
          data-testid="held-payments-due"
          @change="apply({ dueId: Number(text($event)) }, $event)"
        >
          <option :value="0">{{ t('models.holds.any') }}</option>
          <option :value="1">{{ t('models.holds.overdue') }}</option>
          <option :value="2">{{ t('models.holds.notOverdue') }}</option>
        </select>
      </label>
      <label class="flex flex-col gap-1">
        <span class="label text-xs">{{ t('models.holds.key') }}</span>
        <input
          type="text"
          class="input input-sm w-44"
          :value="filters.entryKeyValue"
          data-testid="held-payments-key"
          @change="apply({ entryKeyValue: text($event) }, $event)"
        />
      </label>
      <label class="flex flex-col gap-1">
        <span class="label text-xs">{{ t('models.holds.from') }}</span>
        <input
          type="datetime-local"
          class="input input-sm"
          :value="filters.from"
          data-testid="held-payments-from"
          @change="apply({ from: text($event) }, $event)"
        />
      </label>
      <label class="flex flex-col gap-1">
        <span class="label text-xs">{{ t('models.holds.to') }}</span>
        <input
          type="datetime-local"
          class="input input-sm"
          :value="filters.to"
          data-testid="held-payments-to"
          @change="apply({ to: text($event) }, $event)"
        />
      </label>
      <label class="flex flex-col gap-1">
        <span class="label text-xs">{{ t('models.holds.limit') }}</span>
        <select
          class="select select-sm w-24"
          :value="filters.limit"
          data-testid="held-payments-limit"
          @change="apply({ limit: Number(text($event)) }, $event)"
        >
          <option v-for="size in holdLimits" :key="size" :value="size">{{ size }}</option>
        </select>
      </label>
      <button
        type="button"
        class="btn btn-sm btn-ghost"
        data-testid="held-payments-clear"
        @click="apply(defaultHoldFilters())"
      >
        {{ t('models.holds.clear') }}
      </button>
    </div>
    <div v-if="holds.isPending.value" key="loading" class="skeleton h-32 w-full"></div>
    <div v-else-if="holds.isError.value" key="failed" role="alert" class="alert alert-error">
      <span>{{ t('caseDetail.hold.failed') }}</span>
    </div>
    <p v-else-if="rows.length === 0" key="none" class="text-sm" data-testid="held-payments-none">
      {{ t('models.holds.none') }}
    </p>
    <div v-else key="list" class="flex min-w-0 flex-col gap-2">
      <p v-if="capped" key="capped" class="text-xs" data-testid="held-payments-capped">
        {{ t('models.holds.capped', { count: filters.limit }) }}
      </p>
      <DataGrid
        :columns="columns"
        :rows="rows"
        :direction="direction"
        :pager-labels="pagerLabels"
        :expand-labels="expandLabels"
        :empty-text="t('models.holds.none')"
        :label="t('models.holds.title')"
        row-key="entityAnalysisModelInstanceEntryGuid"
      >
        <template #summary="{ row }">
          <HeldPaymentSummary
            :model-id="modelId"
            :hold="row as ModelHold"
            :can-request="holds.data.value?.canRequest === true"
          />
        </template>
      </DataGrid>
    </div>
    <CursorPager
      v-if="cursors.length > 1 || capped"
      key="pager"
      :label="t('models.holds.title')"
      :page="cursors.length"
      :has-next="capped"
      :previous-label="t('models.holds.older')"
      :next-label="t('models.holds.newer')"
      testid="held-payments"
      standalone
      @first="page([null])"
      @previous="page(cursors.slice(0, -1))"
      @next="later"
    />
  </section>
</template>
