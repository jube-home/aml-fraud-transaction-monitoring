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
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { useFormat } from '../composables/useFormat'
import { failedStatusId } from './model'
import type { ReprocessingRun } from './types'

const props = defineProps<{ run: ReprocessingRun }>()

const { t } = useI18n()
const { dateTime, number } = useFormat()

const missing = computed(() => t('reprocessing.record.notRecorded'))

const recorded = computed(
  () => props.run.snapshotDate !== null && props.run.snapshotDate !== undefined,
)

const moment = (value: string | null) => (value ? dateTime(new Date(value)) : missing.value)

const scope = computed(() => [
  { key: 'windowFrom', value: moment(props.run.windowFromDate) },
  { key: 'windowTo', value: moment(props.run.windowToDate) },
  { key: 'snapshot', value: moment(props.run.snapshotDate) },
  {
    key: 'sample',
    value:
      props.run.reprocessingSample === null || props.run.reprocessingSample === undefined
        ? missing.value
        : `${number(props.run.reprocessingSample)}%`,
  },
])

const outcome = computed(() => {
  const split = (value: number) => (recorded.value ? number(value) : missing.value)

  return [
    { key: 'matched', value: number(props.run.matchedCount) },
    { key: 'rewritten', value: split(props.run.rewrittenCount) },
    { key: 'unchanged', value: split(props.run.unchangedCount) },
    { key: 'noGatewayMatch', value: split(props.run.noGatewayMatchCount) },
    { key: 'partialHistory', value: split(props.run.partialHistoryCount) },
    { key: 'errors', value: number(props.run.errorCount) },
  ]
})

const form = computed(() => {
  switch (props.run.ruleScriptTypeId) {
    case 1:
      return t('reprocessing.record.builder')
    case 2:
      return t('reprocessing.record.coder')
    default:
      return ''
  }
})
</script>

<template>
  <div class="grid min-w-0 gap-3 p-2 lg:grid-cols-3" data-testid="reprocessing-record">
    <section class="card card-border border-base-300 bg-base-100 p-3">
      <h3 class="text-sm heading-title">{{ t('reprocessing.record.scope') }}</h3>
      <dl class="grid grid-cols-[auto_1fr] gap-x-3 text-sm">
        <template v-for="item in scope" :key="item.key">
          <dt class="text-base-content/70">{{ t(`reprocessing.record.${item.key}`) }}</dt>
          <dd class="font-mono tabular-nums">{{ item.value }}</dd>
        </template>
      </dl>
    </section>
    <section class="card card-border min-w-0 border-base-300 bg-base-100 p-3">
      <h3 class="text-sm heading-title">
        {{ t('reprocessing.record.rule') }}
        <span v-if="form" key="form" class="badge badge-soft badge-sm">{{ form }}</span>
      </h3>
      <pre v-if="props.run.ruleScript" key="script" class="overflow-x-auto font-mono text-xs">{{
        props.run.ruleScript
      }}</pre>
      <p v-else key="missing" class="text-sm">{{ missing }}</p>
    </section>
    <section class="card card-border border-base-300 bg-base-100 p-3">
      <h3 class="text-sm heading-title">{{ t('reprocessing.record.outcome') }}</h3>
      <dl class="grid grid-cols-[auto_1fr] gap-x-3 text-sm">
        <template v-for="item in outcome" :key="item.key">
          <dt class="text-base-content/70">{{ t(`reprocessing.record.${item.key}`) }}</dt>
          <dd class="font-mono tabular-nums">{{ item.value }}</dd>
        </template>
      </dl>
      <p
        v-if="props.run.statusId === failedStatusId"
        key="failure"
        class="alert alert-error alert-soft mt-2 text-sm"
        data-testid="reprocessing-failure"
      >
        {{ props.run.failureReason ?? missing }}
      </p>
    </section>
  </div>
</template>
