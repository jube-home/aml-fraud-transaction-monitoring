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
import { RouterLink } from 'vue-router'
import { useQuery } from '@tanstack/vue-query'
import { ListChecks } from 'lucide-vue-next'
import { meQueryOptions } from '../../auth/me'
import {
  formatWhen,
  instanceApi,
  instanceListKey,
  startPermission,
} from '../../process/instanceApi'
import {
  decisionLogApi,
  decisionLogListKey,
  distinctValues,
  filterDecisionLog,
} from '../../process/decisionLogApi'

const props = defineProps<{
  caseId: number
  processInstanceId?: number | null
  embedded?: boolean
  leftOver?: boolean
}>()

const { t, locale } = useI18n()
const opened = ref<number | null>(null)
const decisionKey = ref('')
const stepKey = ref('')

const log = useQuery({
  queryKey: computed(() => decisionLogListKey(props.caseId, props.processInstanceId ?? null)),
  queryFn: () => decisionLogApi.list(props.caseId, props.processInstanceId ?? null),
  staleTime: 10_000,
  retry: false,
})

const me = useQuery(meQueryOptions)

const showsCards = computed(() => {
  const permissions = me.data.value?.permissions

  return (
    props.leftOver === true && Array.isArray(permissions) && permissions.includes(startPermission)
  )
})

const instances = useQuery({
  queryKey: computed(() => instanceListKey(String(props.caseId), '')),
  queryFn: () => instanceApi.list(String(props.caseId), ''),
  enabled: showsCards,
  staleTime: 10_000,
  retry: false,
})

const carded = computed(
  () =>
    new Set(
      (Array.isArray(instances.data.value) ? instances.data.value : []).map(
        (instance) => instance.instanceId,
      ),
    ),
)

const rows = computed(() => {
  const all = Array.isArray(log.data.value) ? log.data.value : []

  return showsCards.value
    ? all.filter(
        (row) => row.processInstanceId === null || !carded.value.has(row.processInstanceId),
      )
    : all
})
const shown = computed(() =>
  filterDecisionLog(rows.value, { decisionKey: decisionKey.value, stepKey: stepKey.value }),
)
const decisions = computed(() => distinctValues(rows.value, (row) => row.decisionKey))
const steps = computed(() => distinctValues(rows.value, (row) => row.stepKey))
const outstanding = computed(() => rows.value.some((row) => row.engineHistoryOutstanding))

function toggle(id: number): void {
  opened.value = opened.value === id ? null : id
}
</script>

<template>
  <section
    v-if="rows.length > 0 && !(showsCards && instances.isPending.value)"
    class="flex min-w-0 flex-col gap-2"
    :class="
      embedded
        ? 'border-base-300 border-t pt-2'
        : 'rounded-box border border-base-300 bg-base-100 px-4 py-3'
    "
    data-testid="case-decision-log"
  >
    <h3
      class="flex items-center gap-2 font-semibold"
      :class="embedded ? 'text-xs uppercase' : 'text-sm'"
    >
      <ListChecks v-if="!embedded" class="size-4" aria-hidden="true" />
      {{ embedded ? t('decisionLog.byProcess') : t('decisionLog.title') }}
    </h3>

    <p
      v-if="outstanding"
      role="status"
      class="text-warning text-xs"
      data-testid="decision-log-outstanding"
    >
      {{ t('decisionLog.outstanding') }}
    </p>

    <div
      v-if="decisions.length > 1 || steps.length > 1"
      class="flex flex-wrap items-center gap-2 text-xs"
    >
      <label class="flex items-center gap-1">
        <span>{{ t('decisionLog.decision') }}</span>
        <select
          v-model="decisionKey"
          class="select select-xs"
          data-testid="decision-log-filter-decision"
        >
          <option value="">{{ t('decisionLog.all') }}</option>
          <option v-for="key in decisions" :key="key" :value="key">{{ key }}</option>
        </select>
      </label>
      <label class="flex items-center gap-1">
        <span>{{ t('decisionLog.step') }}</span>
        <select v-model="stepKey" class="select select-xs" data-testid="decision-log-filter-step">
          <option value="">{{ t('decisionLog.all') }}</option>
          <option v-for="key in steps" :key="key" :value="key">{{ key }}</option>
        </select>
      </label>
    </div>

    <p
      v-if="shown.length === 0"
      class="text-base-content/70 text-sm"
      data-testid="decision-log-none"
    >
      {{ t('decisionLog.none') }}
    </p>

    <ul class="flex flex-col gap-2 text-sm">
      <li
        v-for="row in shown"
        :key="row.id"
        class="flex min-w-0 flex-col gap-1"
        :data-testid="`decision-log-row-${row.id}`"
      >
        <div class="flex flex-wrap items-center gap-2">
          <span class="font-medium">{{ row.decisionKey }}</span>
          <span class="badge badge-ghost badge-sm">{{
            t('decisionLog.version', { version: row.definitionVersion })
          }}</span>
          <span v-if="row.engineHistoryOutstanding" class="badge badge-warning badge-sm">{{
            t('decisionLog.pending')
          }}</span>
          <span class="text-base-content/60 text-xs">
            {{ t('decisionLog.when', { when: formatWhen(row.evaluatedDate, locale) }) }}
          </span>
          <RouterLink
            v-if="row.processInstanceId !== null && !embedded"
            class="link text-xs"
            :to="{ name: 'adminProcessInstance', params: { id: row.processInstanceId } }"
            target="_blank"
            rel="noopener"
            :data-testid="`decision-log-instance-${row.id}`"
          >
            {{ t('decisionLog.instance', { id: row.processInstanceId }) }}
          </RouterLink>
          <button
            type="button"
            class="btn btn-xs ms-auto"
            :data-testid="`decision-log-toggle-${row.id}`"
            @click="toggle(row.id)"
          >
            {{ opened === row.id ? t('decisionLog.hide') : t('decisionLog.show') }}
          </button>
        </div>
        <p
          v-if="row.matchedRuleIds.length > 0"
          class="text-xs"
          :data-testid="`decision-log-rules-${row.id}`"
        >
          {{ t('decisionLog.matched', { rules: row.matchedRuleIds.join(', ') }) }}
        </p>

        <div
          v-if="opened === row.id"
          class="grid min-w-0 gap-2 text-xs md:grid-cols-2"
          :data-testid="`decision-log-detail-${row.id}`"
        >
          <div>
            <h4 class="font-semibold">{{ t('decisionLog.inputs') }}</h4>
            <dl class="grid grid-cols-[auto_1fr] gap-x-2">
              <template v-for="input in row.inputs" :key="input.name">
                <dt class="text-base-content/70">{{ input.name }}</dt>
                <dd class="break-words">{{ input.value ?? '' }}</dd>
              </template>
            </dl>
          </div>
          <div>
            <h4 class="font-semibold">{{ t('decisionLog.outputs') }}</h4>
            <dl class="grid grid-cols-[auto_1fr] gap-x-2">
              <template
                v-for="(output, index) in row.outputs"
                :key="`${output.ruleId}-${output.name}-${index}`"
              >
                <dt class="text-base-content/70">{{ output.name }}</dt>
                <dd class="break-words">{{ output.value ?? '' }}</dd>
              </template>
            </dl>
          </div>
        </div>
      </li>
    </ul>
  </section>
</template>
