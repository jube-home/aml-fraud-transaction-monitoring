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
import { useEscapeLayer } from '../../hotkeys/useHotkey'
import { isRangeType, sameLane, type LaneOperator } from './lanes'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery } from '@tanstack/vue-query'
import { Lock, MapPin, X } from 'lucide-vue-next'
import GridRowSummary from '../../components/GridRowSummary.vue'
import PanelCard from '../../components/PanelCard.vue'
import TabStrip from '../../components/TabStrip.vue'
import { useFormat } from '../../composables/useFormat'
import CaseActionLauncher from '../detail/CaseActionLauncher.vue'
import HoldLegs from '../detail/HoldLegs.vue'
import { holdState, operationsApi } from '../detail/operationsApi'
import { stateClass, stateText } from '../detail/holdText'
import { journalApi } from './api'
import { meQueryOptions } from '../../auth/me'
import SvirfdPanel from './SvirfdPanel.vue'
import TransactionFacts from './TransactionFacts.vue'
import TransactionFired from './TransactionFired.vue'
import type { NotableRow, TransactionKey, TransactionPayload } from './types'
import type { JournalDrawer, Lane } from './state'
import type { RowPaint } from './paint'

const props = defineProps<{
  workflow: string
  id: number
  caseId?: number
  lanes: Lane[]
  canAddLane: boolean
  paint?: RowPaint | null
  canShowOnMap?: boolean
  notable?: NotableRow | null
  tab: JournalDrawer | null
  active: boolean
}>()

const emit = defineEmits<{
  close: []
  pivot: [key: string, value: string]
  merge: [key: string, value: string, op?: LaneOperator, to?: string]
  open: [id: number]
  showOnMap: [guid: string]
  tab: [tab: JournalDrawer | null]
}>()

const { t } = useI18n()
const { dateTime, fixed, number } = useFormat()
const me = useQuery(meQueryOptions)
const svirfdKey = ref<string | null>(null)
const svirfdEnabled = computed(() => me.data.value?.svirfd === true)

function svirfdable(key: TransactionKey): boolean {
  return svirfdEnabled.value && key.dataTypeId === 8 && key.value !== null && key.value !== ''
}

const card = useQuery({
  queryKey: computed(
    () => ['service', 'Case', 'keyjournal', 'transaction', props.workflow, props.id] as const,
  ),
  queryFn: () => journalApi.transaction(props.workflow, props.id),
  staleTime: 30_000,
  retry: false,
})

const caseHolds = useQuery({
  queryKey: computed(() => ['service', 'Case', 'holds', props.caseId] as const),
  queryFn: () => operationsApi.holds(props.caseId!),
  enabled: computed(
    () => props.caseId !== undefined && card.data.value?.hold?.stateId === holdState.held,
  ),
  retry: false,
})

const actionable = computed(() =>
  caseHolds.data.value?.find(
    (hold) =>
      hold.stateId === holdState.held &&
      hold.entityAnalysisModelInstanceEntryGuid ===
        card.data.value?.entityAnalysisModelInstanceEntryGuid,
  ),
)

const aroundShown = ref(false)

const around = useQuery({
  queryKey: computed(
    () => ['service', 'Case', 'keyjournal', 'around', props.workflow, props.id] as const,
  ),
  queryFn: () => journalApi.around(props.workflow, props.id),
  enabled: aroundShown,
  staleTime: 30_000,
  retry: false,
})

const payload = ref<TransactionPayload | null>(null)

const loadPayload = useMutation({
  mutationFn: () => journalApi.payload(props.workflow, props.id),
  onSuccess: (result) => {
    payload.value = result
  },
})

const data = computed(() => card.data.value)

const tabKeys: Record<string, JournalDrawer | null> = {
  'journal-transaction': null,
  'journal-fired': 'activations',
  'journal-facts': 'models',
}

const current = computed(() =>
  props.tab === 'activations'
    ? 'journal-fired'
    : props.tab === 'models'
      ? 'journal-facts'
      : 'journal-transaction',
)

const tabs = computed(() => [
  { key: 'journal-transaction', label: t('journal.drawer.label') },
  {
    key: 'journal-fired',
    label: `${t('journal.fired.label')} · ${number(data.value?.activations.length ?? 0)}`,
  },
  {
    key: 'journal-facts',
    label: `${t('journal.facts.label')} · ${number(data.value?.adaptations.length ?? 0)}`,
  },
])

function choose(key: string): void {
  emit('tab', tabKeys[key] ?? null)
}

const groups = computed(() => {
  const grouped = new Map<string, { name: string; value: unknown }[]>()

  for (const value of data.value?.values ?? []) {
    grouped.set(value.group, [...(grouped.get(value.group) ?? []), value])
  }

  return [...grouped.entries()]
})

function groupText(group: string): string {
  if (group === 'abstraction') return t('journal.group.abstraction')
  if (group === 'calculation') return t('journal.group.calculation')
  if (group === 'counter') return t('journal.group.counter')
  if (group === 'dictionary') return t('journal.group.dictionary')
  if (group === 'sanction') return t('journal.group.sanction')
  if (group === 'exhaustive') return t('journal.group.exhaustive')
  if (group === 'advanced') return t('journal.group.advanced')
  if (group === 'graph') return t('journal.group.graph')
  if (group === 'svirfd') return t('journal.group.svirfd')

  return t('journal.group.http')
}

function show(value: unknown): string {
  if (typeof value === 'number') return fixed(value, Number.isInteger(value) ? 0 : 3)

  return value === null || value === undefined ? '' : String(value)
}

function pivotable(key: TransactionKey): boolean {
  return key.payloadKey !== null && key.value !== null && key.value !== ''
}

function rangeable(key: TransactionKey): boolean {
  return pivotable(key) && isRangeType(key.dataTypeId)
}

function inRangeLane(key: string, value: string, op: LaneOperator): boolean {
  return props.lanes.some((lane) => sameLane(lane, { key, value, op }))
}

function inLane(key: string, value: string): boolean {
  return props.lanes.some((lane) => lane.key === key && lane.value === value)
}

function escape(): void {
  if (props.tab !== null) emit('tab', null)
  else emit('close')
}

useEscapeLayer(escape, () => props.active)
</script>

<template>
  <GridRowSummary
    class="@container"
    testid="journal-drawer"
    role="region"
    :aria-label="t('journal.drawer.title', { id })"
  >
    <PanelCard :title="t('journal.drawer.title', { id })" compact>
      <template #actions>
        <div class="ms-auto flex flex-wrap items-center gap-2">
          <button
            v-if="canShowOnMap && data"
            key="map"
            type="button"
            class="btn btn-sm"
            data-testid="journal-drawer-map"
            @click="emit('showOnMap', data.entityAnalysisModelInstanceEntryGuid)"
          >
            <MapPin class="size-4" aria-hidden="true" />
            {{ t('journal.drawer.map') }}
          </button>
          <button
            type="button"
            class="btn btn-ghost btn-sm btn-square"
            :aria-label="t('journal.drawer.close')"
            data-testid="journal-drawer-close"
            @click="emit('close')"
          >
            <X class="size-4" aria-hidden="true" />
          </button>
        </div>
      </template>

      <div v-if="card.isPending.value" key="loading" class="flex flex-col gap-2" role="status">
        <span class="sr-only">{{ t('cases.loading') }}</span>
        <div class="skeleton h-6 w-40"></div>
        <div class="skeleton h-32 w-full"></div>
      </div>

      <div v-else-if="card.isError.value" key="failed" role="alert" class="alert alert-error">
        <span>{{ t('journal.drawer.failed') }}</span>
      </div>

      <template v-else-if="data">
        <p class="flex flex-wrap gap-x-3 font-mono text-xs text-base-content/70">
          <span v-if="data.referenceDate">{{ dateTime(data.referenceDate) }}</span>
          <span>{{ t('journal.drawer.elevation', { n: fixed(data.responseElevation, 0) }) }}</span>
          <span v-if="data.responseElevationName" data-testid="journal-drawer-range">{{
            data.responseElevationName
          }}</span>
          <span v-if="data.modelName">{{ data.modelName }}</span>
          <span v-for="tag in data.tags" :key="tag" class="badge badge-soft badge-sm">{{
            tag
          }}</span>
        </p>

        <div class="min-w-0" data-testid="journal-drawer-launch">
          <TabStrip
            :label="t('journal.drawer.title', { id })"
            :current="current"
            :tabs="tabs"
            @choose="choose"
          />
        </div>
      </template>
    </PanelCard>

    <template v-if="data">
      <TransactionFired
        v-if="current === 'journal-fired'"
        key="fired"
        :workflow="workflow"
        :id="id"
        :notable="notable ?? null"
        :transaction="data"
        @facts="emit('tab', 'models')"
      />

      <TransactionFacts
        v-else-if="current === 'journal-facts'"
        key="facts"
        :workflow="workflow"
        :id="id"
        :models="data.adaptations"
      />

      <div
        v-else
        key="transaction"
        class="grid min-w-0 items-start gap-3 *:min-w-0 @3xl:grid-cols-2"
      >
        <div class="flex min-w-0 flex-col gap-3">
          <PanelCard
            v-if="paint"
            key="highlights"
            :title="t('journal.drawer.highlights')"
            :hint="t('journal.help.drawer.highlights')"
            compact
            data-testid="journal-drawer-highlights"
          >
            <ul class="flex flex-col gap-1">
              <li
                v-for="reason in paint.reasons"
                :key="reason"
                class="rounded-field border border-base-300 px-2 py-1 text-sm"
                :class="{ 'font-bold': paint.row.bold }"
                :style="{ color: paint.row.fore, backgroundColor: paint.row.back }"
              >
                {{ reason }}
              </li>
            </ul>
          </PanelCard>

          <PanelCard
            v-if="data.hold"
            key="hold"
            :title="t('journal.drawer.hold')"
            compact
            data-testid="journal-drawer-hold"
          >
            <template #actions>
              <span
                class="badge badge-sm"
                :class="stateClass(data.hold.stateId)"
                data-testid="journal-drawer-hold-state"
                >{{ stateText(t, data.hold.stateId) }}</span
              >
            </template>
            <p v-if="data.hold.decision" class="text-sm">
              {{
                t('caseDetail.hold.decision', {
                  state: stateText(t, data.hold.stateId),
                  user: data.hold.decision.actor ?? '',
                  when: dateTime(data.hold.decision.date),
                })
              }}
              <span class="block text-xs text-base-content/70">{{
                t('caseDetail.hold.decisionReason', { reason: data.hold.decision.reason ?? '' })
              }}</span>
            </p>
            <HoldLegs :legs="data.hold.legs" testid="journal-drawer-hold-legs" />
            <div
              v-if="actionable && caseId !== undefined"
              :key="actionable.entityAnalysisModelInstanceEntryGuid"
              class="flex"
              data-testid="journal-drawer-hold-launch"
            >
              <CaseActionLauncher
                action="hold"
                density="button"
                place="drawer"
                :args="{ guid: actionable.entityAnalysisModelInstanceEntryGuid }"
              />
            </div>
          </PanelCard>

          <PanelCard
            v-if="groups.length > 0"
            key="values"
            :title="t('journal.drawer.values')"
            :hint="t('journal.help.drawer.values')"
            compact
            data-testid="journal-drawer-values"
          >
            <dl v-for="[group, entries] in groups" :key="group" class="flex flex-col gap-1">
              <dt class="text-xs text-base-content/70">{{ groupText(group) }}</dt>
              <dd
                v-for="entry in entries"
                :key="entry.name"
                class="flex justify-between gap-3 border-b border-base-300 py-0.5 text-sm"
              >
                <span dir="auto">{{ entry.name }}</span>
                <span dir="auto" class="font-mono tabular-nums">{{ show(entry.value) }}</span>
              </dd>
            </dl>
          </PanelCard>
        </div>

        <div class="flex min-w-0 flex-col gap-3">
          <PanelCard
            v-if="data.keys.length > 0"
            key="keys"
            :title="t('journal.drawer.keys')"
            :hint="t('journal.help.drawer.keys')"
            compact
            data-testid="journal-drawer-keys"
          >
            <ul class="flex flex-col gap-1">
              <li
                v-for="key in data.keys"
                :key="key.name"
                class="flex flex-wrap items-center justify-between gap-2 rounded-field px-1"
                :style="{
                  color: paint?.cells[key.name]?.fore,
                  backgroundColor: paint?.cells[key.name]?.back,
                }"
              >
                <span class="text-sm">
                  {{ key.name }}
                  <span dir="auto" class="font-mono">{{ key.value }}</span>
                </span>
                <span class="flex flex-wrap gap-1">
                  <button
                    v-if="pivotable(key)"
                    type="button"
                    class="btn btn-sm"
                    :data-testid="`journal-pivot-${key.name}`"
                    @click="emit('pivot', key.payloadKey!, key.value!)"
                  >
                    {{ t('journal.drawer.pivot') }}
                  </button>
                  <button
                    v-if="pivotable(key)"
                    type="button"
                    class="btn btn-sm"
                    :disabled="inLane(key.payloadKey!, key.value!) || !canAddLane"
                    :data-testid="`journal-merge-${key.name}`"
                    @click="emit('merge', key.payloadKey!, key.value!)"
                  >
                    {{
                      inLane(key.payloadKey!, key.value!)
                        ? t('journal.merge.added')
                        : t('journal.merge.add')
                    }}
                  </button>
                  <button
                    v-if="svirfdable(key)"
                    type="button"
                    class="btn btn-sm"
                    :data-testid="`journal-svirfd-${key.name}`"
                    @click="svirfdKey = svirfdKey === key.name ? null : key.name"
                  >
                    {{ t('journal.svirfd.open') }}
                  </button>
                  <button
                    v-if="rangeable(key)"
                    type="button"
                    class="btn btn-sm"
                    :disabled="inRangeLane(key.payloadKey!, key.value!, 'ge') || !canAddLane"
                    :data-testid="`journal-merge-atleast-${key.name}`"
                    @click="emit('merge', key.payloadKey!, key.value!, 'ge')"
                  >
                    {{ t('journal.merge.atLeast') }}
                  </button>
                  <button
                    v-if="rangeable(key)"
                    type="button"
                    class="btn btn-sm"
                    :disabled="inRangeLane(key.payloadKey!, key.value!, 'le') || !canAddLane"
                    :data-testid="`journal-merge-atmost-${key.name}`"
                    @click="emit('merge', key.payloadKey!, key.value!, 'le')"
                  >
                    {{ t('journal.merge.atMost') }}
                  </button>
                </span>
              </li>
            </ul>
          </PanelCard>

          <SvirfdPanel
            v-if="svirfdKey !== null"
            key="svirfd"
            :workflow="workflow"
            :id="id"
            :field="svirfdKey"
            @close="svirfdKey = null"
          />

          <PanelCard
            :title="t('journal.around.title')"
            :hint="t('journal.help.drawer.around')"
            compact
            data-testid="journal-drawer-around"
          >
            <template v-if="!aroundShown">
              <p class="text-xs text-base-content/70">{{ t('journal.around.note') }}</p>
              <button
                type="button"
                class="btn btn-sm w-fit"
                data-testid="journal-around-load"
                @click="aroundShown = true"
              >
                {{ t('journal.around.show') }}
              </button>
            </template>
            <div
              v-else-if="around.isPending.value"
              key="loading"
              class="skeleton h-16 w-full"
              role="status"
            >
              <span class="sr-only">{{ t('cases.loading') }}</span>
            </div>
            <p v-else-if="around.isError.value" key="failed" role="alert" class="text-sm">
              {{ t('journal.around.failed') }}
            </p>
            <p
              v-else-if="around.data.value && around.data.value.groups.length === 0"
              key="none"
              class="text-sm text-base-content/70"
              data-testid="journal-around-none"
            >
              {{ t('journal.around.none') }}
            </p>
            <div v-else-if="around.data.value" key="groups" class="flex flex-col gap-3">
              <div
                v-for="group in around.data.value.groups"
                :key="`${group.key}-${group.value}`"
                class="flex flex-col gap-1"
                data-testid="journal-around-group"
              >
                <p class="text-sm font-semibold">
                  {{ group.name }}
                  <span dir="auto" class="font-mono font-normal">{{ group.value }}</span>
                </p>
                <p v-if="group.truncated" key="more" class="text-xs text-base-content/70">
                  {{ t('journal.around.truncated', { n: group.rows.length }) }}
                </p>
                <ul class="flex flex-col gap-1">
                  <li
                    v-for="row in group.rows"
                    :key="row.id"
                    class="flex flex-wrap items-center justify-between gap-2 border-b border-base-300 py-0.5 text-sm"
                  >
                    <span class="flex flex-wrap items-center gap-x-3">
                      <span dir="ltr" class="font-mono">{{
                        row.referenceDate ? dateTime(row.referenceDate) : ''
                      }}</span>
                      <span class="font-mono tabular-nums">
                        {{ t('journal.drawer.elevation', { n: fixed(row.responseElevation, 0) }) }}
                      </span>
                      <span v-if="row.activations" dir="auto">{{ row.activations }}</span>
                    </span>
                    <button
                      type="button"
                      class="btn btn-sm"
                      data-testid="journal-around-open"
                      @click="emit('open', row.id)"
                    >
                      {{ t('journal.action.open') }}
                    </button>
                  </li>
                </ul>
              </div>
            </div>
          </PanelCard>

          <PanelCard
            :title="t('journal.drawer.payload')"
            :hint="t('journal.help.drawer.payload')"
            compact
            data-testid="journal-drawer-payload"
          >
            <template v-if="payload === null">
              <p class="flex items-center gap-1 text-xs text-base-content/70">
                <Lock class="size-3" aria-hidden="true" />
                {{ t('journal.drawer.payloadNote') }}
              </p>
              <button
                type="button"
                class="btn btn-sm w-fit"
                :disabled="loadPayload.isPending.value"
                data-testid="journal-payload-load"
                @click="loadPayload.mutate()"
              >
                {{ t('journal.drawer.showPayload') }}
              </button>
              <p v-if="loadPayload.isError.value" key="payloadfailed" class="text-sm" role="alert">
                {{ t('journal.drawer.payloadFailed') }}
              </p>
            </template>
            <dl
              v-else
              key="payload"
              class="flex flex-col gap-1"
              data-testid="journal-payload-fields"
            >
              <div
                v-for="(value, name) in payload.fields"
                :key="name"
                class="flex justify-between gap-3 border-b border-base-300 py-0.5 text-sm"
              >
                <dt dir="auto">{{ name }}</dt>
                <dd dir="auto" class="font-mono tabular-nums">{{ show(value) }}</dd>
              </div>
            </dl>
          </PanelCard>
        </div>
      </div>
    </template>
  </GridRowSummary>
</template>
