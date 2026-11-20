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
import {computed, ref} from 'vue'
import {useI18n} from 'vue-i18n'
import {RouterLink} from 'vue-router'
import {useQuery} from '@tanstack/vue-query'
import {ListTree} from 'lucide-vue-next'
import {hasPermission, meQueryOptions} from '../auth/me'
import FieldHelp from '../components/FieldHelp.vue'
import {effortClass, levelClass} from './turnHealth'
import {
  duration,
  emptyFilter,
  filterableHealthFlags,
  healthClass,
  planProgress,
  pollInterval,
  runMonitorApi,
  runsKey,
  runsPermissions,
  runStates,
  stateClass,
  stopReasons,
  tokens,
  type RunFilter,
} from './askJoobyRunMonitorApi'

const {t, locale} = useI18n()
const me = useQuery(meQueryOptions)

const allowed = computed(() => runsPermissions.some((permission) => hasPermission(me.data.value, permission)))
const landlord = computed(() => me.data.value?.landlord === true)

const draft = ref<RunFilter>({...emptyFilter})
const applied = ref<RunFilter>({...emptyFilter})
const cursors = ref<(number | null)[]>([null])
const cursor = computed(() => cursors.value[cursors.value.length - 1] ?? null)

const loaded = useQuery({
  queryKey: computed(() => runsKey(applied.value, cursor.value)),
  queryFn: () => runMonitorApi.list(applied.value, cursor.value),
  enabled: allowed,
  refetchInterval: (query) => (cursor.value === null ? pollInterval(query.state.data, applied.value) : false),
  retry: false,
})

const rows = computed(() => loaded.data.value?.rows ?? [])

function apply(): void {
  applied.value = {...draft.value}
  cursors.value = [null]
}

function clear(): void {
  draft.value = {...emptyFilter}
  apply()
}

function older(): void {
  const next = loaded.data.value?.nextAfterId

  if (next !== null && next !== undefined) cursors.value = [...cursors.value, next]
}

function newer(): void {
  if (cursors.value.length > 1) cursors.value = cursors.value.slice(0, -1)
}

function when(value: string | null): string {
  if (value === null) return ''

  const date = new Date(value.endsWith('Z') ? value : `${value}Z`)

  return Number.isNaN(date.getTime())
    ? value
    : new Intl.DateTimeFormat(locale.value, {month: 'short', day: 'numeric', hour: '2-digit', minute: '2-digit'}).format(date)
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminAskJoobyRuns-page">
    <h1 class="flex items-center gap-2 text-lg font-semibold">
      <ListTree class="size-4" aria-hidden="true"/>
      {{ t('askJoobyRuns.title') }}
      <FieldHelp :label="t('askJoobyRuns.title')" :text="t('askJoobyRuns.hint')"/>
    </h1>

    <p v-if="me.isSuccess.value && !allowed" role="alert" class="text-sm" data-testid="runs-denied">
      {{ t('askJoobyRuns.denied') }}
    </p>

    <template v-else-if="allowed">
      <form class="flex flex-wrap items-end gap-3" data-testid="runs-filters" @submit.prevent="apply">
        <label class="flex flex-col gap-1 text-sm">
          {{ t('askJoobyRuns.filters.state') }}
          <select v-model="draft.state" class="select select-sm w-36" data-testid="runs-filter-state">
            <option value="">{{ t('askJoobyRuns.filters.any') }}</option>
            <option v-for="state in runStates" :key="state" :value="state">{{ t(`askJoobyRuns.states.${state}`) }}</option>
          </select>
        </label>
        <label class="flex flex-col gap-1 text-sm">
          {{ t('askJoobyRuns.filters.stopReason') }}
          <select v-model="draft.stopReason" class="select select-sm w-40" data-testid="runs-filter-stop">
            <option value="">{{ t('askJoobyRuns.filters.any') }}</option>
            <option v-for="reason in stopReasons" :key="reason" :value="reason">{{ t(`askJoobyRuns.stopReasons.${reason}`) }}</option>
          </select>
        </label>
        <label class="flex flex-col gap-1 text-sm">
          {{ t('askJoobyRuns.filters.health') }}
          <select v-model="draft.health" class="select select-sm w-40" data-testid="runs-filter-health">
            <option value="">{{ t('askJoobyRuns.filters.any') }}</option>
            <option v-for="flag in filterableHealthFlags" :key="flag" :value="flag">{{ t(`askJoobyRuns.health.${flag}`) }}</option>
          </select>
        </label>
        <label class="flex flex-col gap-1 text-sm">
          {{ t('askJoobyRuns.filters.agent') }}
          <input v-model="draft.agent" type="text" class="input input-sm w-44" data-testid="runs-filter-agent"/>
        </label>
        <label class="flex flex-col gap-1 text-sm">
          {{ t('askJoobyRuns.filters.user') }}
          <input v-model="draft.user" type="text" class="input input-sm w-40" data-testid="runs-filter-user"/>
        </label>
        <label v-if="landlord" class="flex flex-col gap-1 text-sm">
          {{ t('askJoobyRuns.filters.tenant') }}
          <input v-model="draft.tenant" type="text" inputmode="numeric" class="input input-sm w-28" data-testid="runs-filter-tenant"/>
        </label>
        <label class="flex flex-col gap-1 text-sm">
          {{ t('askJoobyRuns.filters.from') }}
          <input v-model="draft.from" type="datetime-local" class="input input-sm" data-testid="runs-filter-from"/>
        </label>
        <label class="flex flex-col gap-1 text-sm">
          {{ t('askJoobyRuns.filters.to') }}
          <input v-model="draft.to" type="datetime-local" class="input input-sm" data-testid="runs-filter-to"/>
        </label>
        <label class="flex flex-col gap-1 text-sm">
          {{ t('askJoobyRuns.filters.minDuration') }}
          <input v-model="draft.minDurationSeconds" type="text" inputmode="numeric" class="input input-sm w-24" data-testid="runs-filter-duration"/>
        </label>
        <label class="flex flex-col gap-1 text-sm">
          {{ t('askJoobyRuns.filters.minTokens') }}
          <input v-model="draft.minTokens" type="text" inputmode="numeric" class="input input-sm w-28" data-testid="runs-filter-tokens"/>
        </label>
        <button type="submit" class="btn btn-sm btn-primary" data-testid="runs-apply">{{ t('askJoobyRuns.filters.apply') }}</button>
        <button type="button" class="btn btn-sm" data-testid="runs-clear" @click="clear">{{ t('askJoobyRuns.filters.clear') }}</button>
      </form>

      <p v-if="loaded.isError.value" role="alert" class="alert alert-error text-sm" data-testid="runs-failed">{{ t('askJoobyRuns.failed') }}</p>

      <template v-else-if="loaded.data.value">
        <p class="text-sm font-medium" data-testid="runs-live-count">{{ t('askJoobyRuns.liveCount', {count: loaded.data.value.liveCount}) }}</p>

        <p v-if="rows.length === 0" class="text-base-content/70 text-sm" data-testid="runs-empty">{{ t('askJoobyRuns.empty') }}</p>

        <div v-else class="max-w-full min-w-0 overflow-x-auto">
          <table class="table table-sm" data-testid="runs-table">
            <thead class="text-base-content">
            <tr>
              <th>{{ t('askJoobyRuns.col.started') }}</th>
              <th>{{ t('askJoobyRuns.col.ask') }}</th>
              <th>{{ t('askJoobyRuns.col.agent') }}</th>
              <th>{{ t('askJoobyRuns.col.state') }}</th>
              <th>{{ t('askJoobyRuns.col.duration') }}</th>
              <th class="max-w-28 whitespace-normal">{{ t('askJoobyRuns.col.tokens') }}</th>
              <th>{{ t('askJoobyRuns.col.cost') }}</th>
              <th class="max-w-24 whitespace-normal">{{ t('askJoobyRuns.col.work') }}</th>
              <th>{{ t('askJoobyRuns.col.plan') }}</th>
              <th>{{ t('askJoobyRuns.col.turnHealth') }}</th>
              <th>{{ t('askJoobyRuns.col.health') }}</th>
            </tr>
            </thead>
            <tbody>
            <tr v-for="row in rows" :key="row.rootRunId" :data-testid="`runs-row-${row.rootRunId}`">
              <td class="whitespace-nowrap">
                {{ when(row.createdDate) }}
                <span class="text-base-content/70 block text-xs">{{ row.createdUser }}</span>
                <span v-if="landlord && row.tenantName" class="text-base-content/70 block text-xs" :data-testid="`runs-tenant-${row.rootRunId}`">{{ row.tenantName }}</span>
              </td>
              <td class="min-w-60 max-w-96">
                <RouterLink class="link" :to="{name: 'adminAskJoobyRun', params: {rootRunId: row.rootRunId}}"
                            :data-testid="`runs-open-${row.rootRunId}`">
                  {{ row.ask }}
                </RouterLink>
                <RouterLink v-if="row.processInstanceId !== null" class="link text-base-content/70 block text-xs"
                            :to="{name: 'adminProcessInstance', params: {id: row.processInstanceId}}"
                            :data-testid="`runs-process-${row.rootRunId}`">
                  {{ t('askJoobyRuns.detail.fromProcess', {id: row.processInstanceId}) }}
                </RouterLink>
              </td>
              <td>
                {{ row.agent }}
                <span v-if="row.routingStage" class="text-base-content/60 block text-xs">{{ t(`askJoobyRuns.stages.${row.routingStage}`) }}</span>
              </td>
              <td>
                <span class="badge badge-sm whitespace-nowrap" :class="stateClass(row.state)" :data-testid="`runs-state-${row.rootRunId}`">
                  {{ t(`askJoobyRuns.states.${row.state}`) }}
                </span>
                <span v-if="row.stopReason && row.state !== 'Completed'" class="text-base-content/70 block text-xs">
                  {{ t(`askJoobyRuns.stopReasons.${row.stopReason}`) }}
                </span>
              </td>
              <td class="whitespace-nowrap">{{ duration(row.durationMs) }}</td>
              <td class="whitespace-nowrap text-xs">
                {{ tokens(row.inputTokens) }} / {{ tokens(row.outputTokens) }} / {{ tokens(row.cachedInputTokens) }}
              </td>
              <td>{{ row.cost === null ? '' : row.cost.toFixed(4) }}</td>
              <td class="whitespace-nowrap">{{ row.agents }} / {{ row.toolCalls }}</td>
              <td class="whitespace-nowrap">
                {{ planProgress(row) }}
                <span v-if="row.offPlan > 0" class="text-error block text-xs">{{ t('askJoobyRuns.offPlan', {count: row.offPlan}) }}</span>
              </td>
              <td>
                <div class="flex flex-wrap gap-1" :data-testid="`runs-turn-health-${row.rootRunId}`">
                  <span class="badge badge-sm whitespace-nowrap" :class="levelClass(row.healthLevel)">{{ t(`turnHealth.levels.${row.healthLevel}`) }}</span>
                  <span v-if="row.healthEffort !== 'Proportionate'" class="badge badge-sm whitespace-nowrap" :class="effortClass(row.healthEffort)">
                    {{ t(`turnHealth.efforts.${row.healthEffort}`) }}
                  </span>
                </div>
                <span v-if="row.peakHealthLevel !== row.healthLevel" class="text-base-content/70 block text-xs">
                  {{ t('turnHealth.peakLevel', {level: t(`turnHealth.levels.${row.peakHealthLevel}`)}) }}
                </span>
              </td>
              <td>
                <div class="flex flex-wrap gap-1">
                  <span v-for="flag in row.health" :key="flag" class="badge badge-sm whitespace-nowrap" :class="healthClass(flag)"
                        :data-testid="`runs-health-${row.rootRunId}-${flag}`">
                    {{ t(`askJoobyRuns.health.${flag}`) }}
                  </span>
                </div>
              </td>
            </tr>
            </tbody>
          </table>
        </div>

        <div class="flex gap-2">
          <button type="button" class="btn btn-sm" :disabled="cursors.length < 2" data-testid="runs-newer" @click="newer">
            {{ t('askJoobyRuns.newer') }}
          </button>
          <button type="button" class="btn btn-sm" :disabled="!loaded.data.value.hasMore" data-testid="runs-older" @click="older">
            {{ t('askJoobyRuns.older') }}
          </button>
        </div>
      </template>
    </template>
  </section>
</template>
