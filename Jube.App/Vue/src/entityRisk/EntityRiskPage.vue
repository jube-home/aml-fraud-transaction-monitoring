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
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { useMutation, useQueries, useQuery, useQueryClient } from '@tanstack/vue-query'
import { CalendarClock, ClipboardCheck, ShieldAlert, TriangleAlert } from 'lucide-vue-next'
import DataGrid from '../components/DataGrid.vue'
import PanelCard from '../components/PanelCard.vue'
import type { GridExpandEvent } from '../components/dataGridTypes'
import SearchCard from '../components/SearchCard.vue'
import { meQueryOptions } from '../auth/me'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { useDirtyGuard } from '../composables/useDirtyGuard'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import { useToasts } from '../stores/toasts'
import {
  canDecide,
  canRetract,
  entityRiskApi,
  entityRiskKey,
  entityRiskPermission,
  maximumKeyName,
  maximumKeyValue,
  maximumReason,
  tierClass,
  type Rating,
} from './entityRiskApi'
import { dueColumns } from './entityRiskGrid'
import EntityRatingBadge from './EntityRatingBadge.vue'

const { t, locale } = useI18n()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()

const direction = computed(() => directionFor(locale.value))
const router = useRouter()

function openCase(caseId: number): void {
  void router.push(`/cases/${caseId}`)
}

const dueGridColumns = computed(() => dueColumns({ t, openCase }))
const registerGridColumns = computed(() => dueColumns({ t }))
const toasts = useToasts()
const client = useQueryClient()
const me = useQuery(meQueryOptions)

const held = computed(() =>
  Array.isArray(me.data.value?.permissions) ? me.data.value.permissions : [],
)
const user = computed(() => me.data.value?.userName ?? null)
const canWrite = computed(() => held.value.includes(entityRiskPermission.write))
const canApprove = computed(() => held.value.includes(entityRiskPermission.approve))

const keyName = ref('')
const keyValue = ref('')
const wanted = ref({ keyName: '', keyValue: '' })
const notes = ref<Record<string, string>>({})

useDirtyGuard(
  computed(() => Object.values(notes.value).some((note) => note.trim() !== '')),
  () => t('crud.leave'),
)

const search = useQuery({
  queryKey: computed(() => [
    ...entityRiskKey,
    'search',
    wanted.value.keyName,
    wanted.value.keyValue,
  ]),
  queryFn: () => entityRiskApi.search(wanted.value.keyName, wanted.value.keyValue),
  retry: false,
})

const withId = (row: Rating) => ({ ...row, id: `${row.keyName}\u0000${row.keyValue}` })

const ratedRows = computed(() => (search.data.value ?? []).map(withId))

function runSearch(): void {
  wanted.value = { keyName: keyName.value.trim(), keyValue: keyValue.value.trim() }
  void search.refetch()
}

const requests = useQuery({
  queryKey: [...entityRiskKey, 'requests'],
  queryFn: () => entityRiskApi.requests(),
  retry: false,
})

const due = useQuery({
  queryKey: [...entityRiskKey, 'due'],
  queryFn: () => entityRiskApi.due(),
  retry: false,
})

const dueRows = computed(() => (due.data.value ?? []).map(withId))

const openedIds = ref<string[]>([])

function onExpand(event: GridExpandEvent): void {
  const id = String(event.id)
  const others = openedIds.value.filter((opened) => opened !== id)

  openedIds.value = event.host ? [...others, id] : others
}

const openedRows = computed(() =>
  openedIds.value.flatMap((id) => ratedRows.value.filter((row) => row.id === id)),
)

const evidence = useQueries({
  queries: computed(() =>
    openedRows.value.map((row) => ({
      queryKey: [...entityRiskKey, 'evidence', row.keyName, row.keyValue],
      queryFn: () => entityRiskApi.evidence(row.keyName, row.keyValue),
      retry: false,
    })),
  ),
})

function opened(id: unknown) {
  const index = openedRows.value.findIndex((row) => row.id === id)
  const rating = openedRows.value[index]

  if (!rating) return []

  const found = evidence.value[index]
  const openCaseId = found?.data?.openCaseId ?? null

  return [{ rating, openCaseId, evidence: found }]
}

function refresh(): void {
  void client.invalidateQueries({ queryKey: entityRiskKey })
}

const decide = useMutation({
  mutationFn: (work: () => Promise<unknown>) => work(),
  onSuccess: () => {
    toasts.success(t('entityRisk.recorded'))
    refresh()
  },
  onError: (error) => toasts.apiError(error),
})

function approve(guid: string): void {
  decide.mutate(async () => {
    await entityRiskApi.approve(guid, notes.value[guid]?.trim() || null)
    delete notes.value[guid]
  })
}

function reject(guid: string): void {
  decide.mutate(async () => {
    await entityRiskApi.reject(guid, (notes.value[guid] ?? '').trim())
    delete notes.value[guid]
  })
}

function retract(guid: string): void {
  decide.mutate(async () => {
    await entityRiskApi.retract(guid)
    delete notes.value[guid]
  })
}
</script>

<template>
  <section
    class="flex min-w-0 flex-col gap-4 [--grid-port:24rem]"
    data-testid="adminEntityRisk-page"
  >
    <h1 class="sr-only">{{ t('entityRisk.title') }}</h1>

    <SearchCard
      :title="t('entityRisk.search')"
      :submit-label="t('entityRisk.search')"
      submit-testid="entity-risk-lookup"
      form-testid="entity-risk-form"
      :busy="search.isFetching.value"
      @search="runSearch"
    >
      <label class="flex min-w-0 flex-col gap-1">
        <span class="label text-xs">{{ t('entityRisk.keyName') }}</span>
        <input
          v-model="keyName"
          type="text"
          class="input input-sm w-full"
          :maxlength="maximumKeyName"
          :placeholder="t('entityRisk.keyName')"
          data-testid="entity-risk-key-name"
        />
      </label>
      <label class="flex min-w-0 flex-col gap-1 lg:col-span-3">
        <span class="label text-xs">{{ t('entityRisk.keyValue') }}</span>
        <input
          v-model="keyValue"
          type="text"
          class="input input-sm w-full"
          :maxlength="maximumKeyValue"
          :placeholder="t('entityRisk.keyValue')"
          data-testid="entity-risk-key-value"
        />
      </label>
    </SearchCard>

    <PanelCard
      :title="t('entityRisk.register')"
      :hint="t('entityRisk.hint')"
      :level="2"
      :flush="ratedRows.length > 0"
    >
      <template #icon>
        <ShieldAlert class="size-4" />
      </template>
      <template #actions>
        <span class="badge badge-primary badge-sm font-mono tabular-nums">{{
          ratedRows.length
        }}</span>
      </template>
      <div v-if="search.isError.value" role="alert" class="alert alert-error">
        <TriangleAlert class="size-5" aria-hidden="true" />
        <span>{{ t('crud.recordsFailed') }}</span>
      </div>
      <p
        v-else-if="ratedRows.length === 0"
        class="text-base-content/70 py-6 text-center text-sm"
        data-testid="entity-risk-register-empty"
      >
        {{ t('entityRisk.noRatings') }}
      </p>
      <div v-else class="min-w-0" data-testid="entity-risk-register">
        <DataGrid
          :columns="registerGridColumns"
          :rows="ratedRows"
          :direction="direction"
          :pager-labels="pagerLabels"
          :page-size="25"
          :empty-text="t('entityRisk.noRatings')"
          :label="t('entityRisk.register')"
          :expand-labels="expandLabels"
          row-key="id"
          @expand="onExpand"
        >
          <template #summary="{ id: rowId }">
            <div
              v-for="item in opened(rowId)"
              :key="item.rating.id"
              class="flex min-w-0 flex-col gap-2 p-3 text-sm"
              data-testid="entity-risk-opened"
            >
              <div class="flex min-w-0 flex-wrap items-center gap-2">
                <span class="font-mono">{{ item.rating.keyName }}</span>
                <span class="font-mono font-semibold">{{ item.rating.keyValue }}</span>
                <span class="badge badge-ghost badge-sm" data-testid="entity-risk-opened-source">{{
                  t(`entityRisk.sources.${item.rating.sourceId}`)
                }}</span>
                <span
                  v-if="item.rating.reviewByDate"
                  key="review"
                  class="text-base-content/70 text-xs"
                  data-testid="entity-risk-opened-review"
                >
                  {{ t('entityRisk.review') }}
                  <span class="font-mono">{{ item.rating.reviewByDate.slice(0, 10) }}</span>
                </span>
                <button
                  v-if="item.openCaseId"
                  key="case"
                  type="button"
                  class="btn btn-sm ms-auto"
                  data-testid="entity-risk-opened-case"
                  @click="openCase(item.openCaseId)"
                >
                  {{ t('entityRisk.openCase') }}
                </button>
              </div>
              <p class="text-base-content/70 flex min-w-0 flex-wrap items-center gap-2 text-xs">
                <span class="font-mono">{{ item.rating.createdDate.slice(0, 10) }}</span>
                <span>{{ item.rating.createdUser }}</span>
                <span v-if="item.rating.reason" key="reason" dir="auto">{{
                  item.rating.reason
                }}</span>
              </p>
              <div
                v-if="item.evidence?.isError"
                key="failed"
                role="alert"
                class="alert alert-error alert-soft"
              >
                <TriangleAlert class="size-5" aria-hidden="true" />
                <span>{{ t('crud.recordsFailed') }}</span>
              </div>
              <div
                v-else-if="!item.evidence?.data"
                key="loading"
                class="skeleton h-10 w-full"
                role="status"
              >
                <span class="sr-only">{{ t('crud.loading') }}</span>
              </div>
              <div
                v-else
                key="evidence"
                class="text-base-content/70 flex min-w-0 flex-col gap-1 text-xs"
                data-testid="entity-risk-opened-evidence"
              >
                <p>
                  {{
                    t('entityRisk.evidence', {
                      confirmed: item.evidence.data.confirmedCases,
                      closed: item.evidence.data.closedCases,
                      open: item.evidence.data.openCases,
                      sanctions: item.evidence.data.sanctionMatchesNotExempted,
                    })
                  }}
                </p>
                <p v-if="item.evidence.data.distanceToConfirmed !== null" key="distance">
                  {{ t('entityRisk.distance', { hops: item.evidence.data.distanceToConfirmed }) }}
                </p>
                <p data-testid="entity-risk-opened-suggestion">
                  {{
                    item.evidence.data.suggestedTierId
                      ? t('entityRisk.suggested', {
                          tier: t(`entityRisk.tiers.${item.evidence.data.suggestedTierId}`),
                        })
                      : t('entityRisk.noSuggestion')
                  }}
                </p>
                <ul
                  v-if="item.evidence.data.factorIds.length > 0"
                  key="factors"
                  class="list-disc ps-4"
                >
                  <li v-for="factor in item.evidence.data.factorIds" :key="factor">
                    {{ t(`entityRisk.factors.${factor}`) }}
                  </li>
                </ul>
              </div>
              <EntityRatingBadge
                :key-name="item.rating.keyName"
                :key-value="item.rating.keyValue"
                history
              />
            </div>
          </template>
        </DataGrid>
      </div>
    </PanelCard>

    <PanelCard :title="t('entityRisk.pending')" :level="2">
      <template #icon>
        <ClipboardCheck class="size-4" />
      </template>
      <template #actions>
        <span class="badge badge-primary badge-sm font-mono tabular-nums">{{
          (requests.data.value ?? []).length
        }}</span>
      </template>

      <div v-if="requests.isError.value" role="alert" class="alert alert-error">
        <TriangleAlert class="size-5" aria-hidden="true" />
        <span>{{ t('crud.recordsFailed') }}</span>
      </div>
      <div v-else-if="requests.isPending.value" class="skeleton h-16 w-full" role="status">
        <span class="sr-only">{{ t('crud.loading') }}</span>
      </div>
      <p
        v-else-if="(requests.data.value ?? []).length === 0"
        class="text-base-content/70 py-6 text-center text-sm"
        data-testid="entity-risk-empty"
      >
        {{ t('entityRisk.none') }}
      </p>
      <ul v-else class="flex flex-col gap-3">
        <li
          v-for="item in requests.data.value ?? []"
          :key="item.guid"
          class="rounded-box border-base-300 bg-base-200 flex min-w-0 flex-col gap-2 border p-3 text-sm"
          :data-testid="`entity-risk-request-${item.guid}`"
        >
          <div class="flex flex-wrap items-center gap-2">
            <span class="font-mono">{{ item.keyName }}</span>
            <span class="font-mono font-semibold">{{ item.keyValue }}</span>
            <span class="badge badge-sm" :class="tierClass(item.tierId)">{{
              t(`entityRisk.tiers.${item.tierId}`)
            }}</span>
            <span class="text-base-content/70 ms-auto text-xs">{{
              t('entityRisk.by', { user: item.requestedUser })
            }}</span>
          </div>
          <p class="text-base-content/70">{{ item.reason }}</p>
          <input
            v-if="canApprove && canDecide(item, user)"
            v-model="notes[item.guid]"
            type="text"
            class="input input-sm w-full"
            :maxlength="maximumReason"
            :placeholder="t('entityRisk.note')"
            :aria-label="t('entityRisk.note')"
          />
          <div class="flex flex-wrap justify-end gap-2">
            <button
              v-if="canRetract(item, user) && canWrite"
              type="button"
              class="btn btn-sm"
              :data-testid="`entity-risk-retract-${item.guid}`"
              @click="retract(item.guid)"
            >
              {{ t('entityRisk.retract') }}
            </button>
            <template v-if="canApprove && canDecide(item, user)">
              <button
                type="button"
                class="btn btn-sm"
                :disabled="!(notes[item.guid] ?? '').trim()"
                :data-testid="`entity-risk-reject-${item.guid}`"
                @click="reject(item.guid)"
              >
                {{ t('entityRisk.reject') }}
              </button>
              <button
                type="button"
                class="btn btn-sm btn-primary"
                :data-testid="`entity-risk-approve-${item.guid}`"
                @click="approve(item.guid)"
              >
                {{ t('entityRisk.approve') }}
              </button>
            </template>
          </div>
        </li>
      </ul>
    </PanelCard>

    <PanelCard :title="t('entityRisk.due')" :level="2" :flush="(due.data.value ?? []).length > 0">
      <template #icon>
        <CalendarClock class="size-4" />
      </template>
      <template #actions>
        <span
          class="badge badge-sm font-mono tabular-nums"
          :class="(due.data.value ?? []).length > 0 ? 'badge-warning' : 'badge-ghost'"
        >
          {{ (due.data.value ?? []).length }}
        </span>
      </template>
      <p
        v-if="(due.data.value ?? []).length === 0"
        class="text-base-content/70 py-6 text-center text-sm"
        data-testid="entity-risk-due-empty"
      >
        {{ t('entityRisk.noneDue') }}
      </p>
      <div v-else class="min-w-0" data-testid="entity-risk-due">
        <DataGrid
          :columns="dueGridColumns"
          :rows="dueRows"
          :direction="direction"
          :pager-labels="pagerLabels"
          :page-size="25"
          :empty-text="t('entityRisk.noneDue')"
          :label="t('entityRisk.due')"
          :expand-labels="expandLabels"
          row-key="id"
        />
      </div>
    </PanelCard>
  </section>
</template>
