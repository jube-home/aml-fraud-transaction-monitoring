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
import { computed, ref, toRef, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { ClipboardList, Gauge, ListChecks, OctagonX, Trash2 } from 'lucide-vue-next'
import ApiAlert from '../components/ApiAlert.vue'
import ConfirmDialog from '../components/ConfirmDialog.vue'
import DataGrid from '../components/DataGrid.vue'
import type { GridActionEvent } from '../components/dataGridTypes'
import EmptyState from '../components/EmptyState.vue'
import FieldHelp from '../components/FieldHelp.vue'
import PanelCard from '../components/PanelCard.vue'
import StatCard from '../components/StatCard.vue'
import { useFormat } from '../composables/useFormat'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import { toneClass } from '../replay/replayApi'
import { useToasts } from '../stores/toasts'
import {
  departureLabelKey,
  familiesOf,
  familyLabelKey,
  filterResults,
  firstResponderApi,
  firstResponderDepartures,
  firstResponderInstanceKey,
  firstResponderKey,
  firstResponderResultsKey,
  firstResponderSeverities,
  firstResponderStatus,
  isActive,
  recordRefetchInterval,
  severityLabelKey,
  statusLabelKey,
  statusTone,
  type FirstResponderDepartureFilter,
  type FirstResponderResult,
} from './firstResponderApi'
import { resultColumns } from './firstResponderGrid'
import { useBeatContext } from '../story/beatContext'

const props = defineProps<{ guid: string }>()

const emit = defineEmits<{ open: [id: number]; deleted: [] }>()

const { t, locale } = useI18n()
const format = useFormat()
const toasts = useToasts()
const client = useQueryClient()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()

const direction = computed(() => directionFor(locale.value))

const loaded = useQuery({
  queryKey: computed(() => firstResponderInstanceKey(props.guid)),
  queryFn: () => firstResponderApi.get(props.guid),
  refetchInterval: (query) => recordRefetchInterval(query.state.data?.statusId),
  retry: false,
})

const instance = computed(() => loaded.data.value ?? null)
const active = computed(() => isActive(instance.value?.statusId))

const results = useQuery({
  queryKey: computed(() => firstResponderResultsKey(props.guid)),
  queryFn: () => firstResponderApi.results(props.guid),
  refetchInterval: () => recordRefetchInterval(instance.value?.statusId),
  retry: false,
})

watch(active, (now, before) => {
  if (before && !now) void results.refetch()
})

const filters = useBeatContext<{
  severity: number
  family: number
  kind: FirstResponderDepartureFilter
}>('departureFilters', () => ({ severity: 0, family: 0, kind: 'all' }))
const severity = toRef(filters, 'severity')
const family = toRef(filters, 'family')
const kind = toRef(filters, 'kind')
const confirming = ref(false)
const cancelling = ref(false)

const families = computed(() => familiesOf(results.data.value ?? []))

const rows = computed<FirstResponderResult[]>(() =>
  filterResults(results.data.value ?? [], severity.value, family.value, kind.value),
)

const columns = computed(() =>
  resultColumns({
    t,
    number: (value) => format.number(value),
    measure: (value) => format.evidenceNumber(value),
  }),
)

const facts = computed(() => {
  const now = instance.value

  if (!now) return []

  return [
    {
      label: t('firstResponder.record.requested'),
      value: `${format.dateTime(now.createdDate)} · ${now.createdUser}`,
    },
    {
      label: t('firstResponder.record.window'),
      value: `${format.dateTime(now.windowFromDate)} – ${format.dateTime(now.windowToDate)}`,
    },
    {
      label: t('firstResponder.record.contrast'),
      value:
        now.contrastFromDate && now.contrastToDate
          ? `${format.dateTime(now.contrastFromDate)} – ${format.dateTime(now.contrastToDate)}`
          : '–',
    },
    {
      label: t('firstResponder.record.ran'),
      value:
        now.startedDate && now.completedDate
          ? `${format.dateTime(now.startedDate)} – ${format.dateTime(now.completedDate)}`
          : now.startedDate
            ? format.dateTime(now.startedDate)
            : '–',
    },
    { label: t('firstResponder.record.progress'), value: format.percent(now.progress) },
    { label: t('firstResponder.record.catalogue'), value: now.catalogueHash.slice(0, 10) },
  ]
})

const cancel = useMutation({
  mutationFn: () => firstResponderApi.cancel(props.guid),
  onSuccess: () => {
    cancelling.value = false
    toasts.success(t('firstResponder.record.cancelled'))
    void client.invalidateQueries({ queryKey: firstResponderInstanceKey(props.guid) })
    void client.invalidateQueries({ queryKey: firstResponderKey, exact: true })
  },
  onError: (error) => {
    cancelling.value = false
    toasts.apiError(error)
  },
})

const remove = useMutation({
  mutationFn: () => firstResponderApi.remove(props.guid),
  onSuccess: () => {
    confirming.value = false
    toasts.success(t('firstResponder.record.deleted'))
    client.removeQueries({ queryKey: firstResponderInstanceKey(props.guid) })
    void client.invalidateQueries({ queryKey: firstResponderKey, exact: true })
    emit('deleted')
  },
  onError: (error) => {
    confirming.value = false
    toasts.apiError(error)
  },
})

function onAction(event: GridActionEvent): void {
  if (event.id === 'open') emit('open', (event.row as FirstResponderResult).id)
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" data-testid="first-responder-record">
    <ApiAlert v-if="loaded.isError.value" key="failed" data-testid="first-responder-record-failed">
      {{ t('firstResponder.recordFailed') }}
    </ApiAlert>

    <div v-else-if="loaded.isPending.value" key="loading" class="flex flex-col gap-3" role="status">
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-32 w-full"></div>
      <div class="skeleton h-64 w-full"></div>
    </div>

    <template v-else-if="instance">
      <PanelCard
        key="what"
        :title="t('firstResponder.record.what')"
        :level="2"
        :hint="t('firstResponder.record.whatHint')"
      >
        <template #icon>
          <ClipboardList class="size-4" />
        </template>
        <template #actions>
          <span
            class="badge badge-sm ms-auto"
            :class="toneClass('badge', statusTone(instance.statusId))"
            data-testid="first-responder-record-state"
            >{{ t(statusLabelKey(instance.statusId)) }}</span
          >
          <button
            v-if="active"
            type="button"
            class="btn btn-sm btn-warning btn-outline"
            :disabled="cancel.isPending.value || instance.cancelRequested"
            data-testid="first-responder-cancel"
            @click="cancelling = true"
          >
            <OctagonX class="size-4" aria-hidden="true" />
            {{ t('firstResponder.record.cancel') }}
          </button>
          <button
            v-if="!active"
            type="button"
            class="btn btn-sm btn-error btn-outline"
            :disabled="remove.isPending.value"
            data-testid="first-responder-delete"
            @click="confirming = true"
          >
            <Trash2 class="size-4" aria-hidden="true" />
            {{ t('crud.delete') }}
          </button>
        </template>

        <ApiAlert
          v-if="instance.statusId === firstResponderStatus.failed"
          key="error"
          class="text-sm"
          data-testid="first-responder-record-error"
        >
          <span dir="auto">{{ instance.error ?? t('firstResponder.record.failedUnknown') }}</span>
        </ApiAlert>

        <ApiAlert
          v-if="instance.resultsDropped > 0"
          key="dropped"
          kind="warning"
          class="text-sm"
          data-testid="first-responder-record-dropped"
        >
          {{
            t('firstResponder.record.dropped', { count: format.number(instance.resultsDropped) })
          }}
        </ApiAlert>

        <progress
          v-if="active"
          key="progress"
          class="progress progress-primary w-full"
          :value="instance.progress"
          max="1"
          :aria-label="t('firstResponder.record.progress')"
          data-testid="first-responder-record-progress"
        ></progress>

        <dl
          class="grid grid-cols-[max-content_1fr] gap-x-6 gap-y-1 text-sm"
          data-testid="first-responder-record-facts"
        >
          <template v-for="fact in facts" :key="fact.label">
            <dt class="text-secondary">{{ fact.label }}</dt>
            <dd dir="auto">{{ fact.value }}</dd>
          </template>
        </dl>
      </PanelCard>

      <PanelCard key="figures" :title="t('firstResponder.record.figures')" :level="2">
        <template #icon>
          <Gauge class="size-4" />
        </template>
        <div
          class="grid gap-3 sm:grid-cols-2 lg:grid-cols-5"
          data-testid="first-responder-record-figures"
        >
          <StatCard
            :title="t('firstResponder.columns.checks')"
            :help="t('firstResponder.help.checks')"
            small
            value-testid="first-responder-figure-checks"
          >
            {{ format.number(instance.checksEvaluated) }}
          </StatCard>
          <StatCard
            :title="t('firstResponder.columns.alerts')"
            :help="t('firstResponder.help.alerts')"
            small
            value-testid="first-responder-figure-alerts"
          >
            <span :class="instance.alertCount > 0 ? 'text-error' : ''">{{
              format.number(instance.alertCount)
            }}</span>
          </StatCard>
          <StatCard
            :title="t('firstResponder.columns.newAlerts')"
            :help="t('firstResponder.help.newAlerts')"
            small
            value-testid="first-responder-figure-new-alerts"
          >
            <span :class="(instance.newAlertCount ?? 0) > 0 ? 'text-warning' : ''">{{
              format.number(instance.newAlertCount ?? 0)
            }}</span>
          </StatCard>
          <StatCard
            :title="t('firstResponder.columns.notes')"
            :help="t('firstResponder.help.notes')"
            small
            value-testid="first-responder-figure-notes"
          >
            {{ format.number(instance.noteCount) }}
          </StatCard>
          <StatCard
            :title="t('firstResponder.record.sourcesFailed')"
            :help="t('firstResponder.help.sourcesFailed')"
            small
            value-testid="first-responder-figure-sources"
          >
            <span :class="instance.sourcesFailed > 0 ? 'text-error' : ''">{{
              format.number(instance.sourcesFailed)
            }}</span>
          </StatCard>
        </div>
      </PanelCard>

      <PanelCard key="results" :title="t('firstResponder.record.results')" :level="2" flush>
        <template #icon>
          <ListChecks class="size-4" />
        </template>
        <template #actions>
          <FieldHelp
            :label="t('firstResponder.record.results')"
            :text="t('firstResponder.record.resultsHint')"
          />
          <span
            class="badge badge-sm font-mono tabular-nums"
            data-testid="first-responder-results-count"
            >{{ rows.length }}</span
          >
          <label class="ms-auto flex items-center gap-2 text-sm">
            <span>{{ t('firstResponder.record.severity') }}</span>
            <select
              v-model.number="severity"
              class="select select-sm w-32"
              data-testid="first-responder-results-severity"
            >
              <option :value="0">{{ t('firstResponder.record.all') }}</option>
              <option v-for="id in firstResponderSeverities" :key="id" :value="id">
                {{ t(severityLabelKey(id)) }}
              </option>
            </select>
          </label>
          <label class="flex items-center gap-2 text-sm">
            <span>{{ t('firstResponder.record.departure') }}</span>
            <select
              v-model="kind"
              class="select select-sm w-32"
              data-testid="first-responder-results-departure"
            >
              <option value="all">{{ t('firstResponder.record.all') }}</option>
              <option v-for="option in firstResponderDepartures" :key="option" :value="option">
                {{ t(departureLabelKey(option)) }}
              </option>
            </select>
          </label>
          <label class="flex items-center gap-2 text-sm">
            <span>{{ t('firstResponder.record.family') }}</span>
            <select
              v-model.number="family"
              class="select select-sm w-52"
              data-testid="first-responder-results-family"
            >
              <option :value="0">{{ t('firstResponder.record.all') }}</option>
              <option v-for="id in families" :key="id" :value="id">
                {{ t(familyLabelKey(id)) }}
              </option>
            </select>
          </label>
        </template>

        <ApiAlert
          v-if="results.isError.value"
          key="failed"
          class="m-3 text-sm"
          data-testid="first-responder-results-failed"
        >
          {{ t('firstResponder.record.resultsFailed') }}
        </ApiAlert>

        <div
          v-else-if="results.isPending.value"
          key="loading"
          class="flex flex-col gap-3 p-3"
          role="status"
        >
          <span class="sr-only">{{ t('crud.loading') }}</span>
          <div class="skeleton h-24 w-full"></div>
        </div>

        <EmptyState
          v-else-if="rows.length === 0"
          key="empty"
          data-testid="first-responder-results-empty"
        >
          {{
            active
              ? t('firstResponder.record.resultsPending')
              : t('firstResponder.record.resultsNone')
          }}
        </EmptyState>

        <div
          v-else
          key="table"
          class="max-w-full min-w-0"
          data-testid="first-responder-results-table"
        >
          <DataGrid
            :columns="columns"
            :rows="rows"
            :direction="direction"
            :pager-labels="pagerLabels"
            :page-size="25"
            :empty-text="t('firstResponder.record.resultsNone')"
            :label="t('firstResponder.record.results')"
            :expand-labels="expandLabels"
            row-key="id"
            @action="onAction"
          />
        </div>
      </PanelCard>

      <ConfirmDialog
        id="first-responder-cancel"
        :open="cancelling"
        :title="t('firstResponder.record.cancelTitle')"
        :body="t('firstResponder.record.cancelBody')"
        :confirm-label="t('firstResponder.record.cancel')"
        :cancel-label="t('firstResponder.record.keepRunning')"
        :confirm-disabled="cancel.isPending.value"
        @confirm="cancel.mutate()"
        @cancel="cancelling = false"
      />

      <ConfirmDialog
        id="first-responder-delete"
        :open="confirming"
        :title="t('firstResponder.record.deleteTitle')"
        :body="t('firstResponder.record.deleteBody')"
        :confirm-label="t('crud.delete')"
        :cancel-label="t('firstResponder.start.cancel')"
        :confirm-disabled="remove.isPending.value"
        @confirm="remove.mutate()"
        @cancel="confirming = false"
      />
    </template>
  </div>
</template>
