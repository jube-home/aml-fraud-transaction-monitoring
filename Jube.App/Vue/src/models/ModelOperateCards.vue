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
import { useQuery } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import { integrityApi } from '../integrity/api'
import { analyticsApi } from '../askJoobyAnalytics/api'
import { verdictOf } from '../integrity/model'
import type { Operate } from '../story/path'
import {
  Banknote,
  BrainCircuit,
  ClipboardCheck,
  Download,
  Send,
  HeartPulse,
  KeyRound,
  UserCheck,
} from 'lucide-vue-next'
import HubTile from '../components/HubTile.vue'
import { archiveKeyModelKey, archiveKeysApi, summaryPill } from '../archiveKeys/archiveKeysApi'
import { useFormat } from '../composables/useFormat'

const props = withDefaults(
  defineProps<{
    modelId: number
    canSample: boolean
    canTestRequest?: boolean
    canIntegrity: boolean
    canAnalytics: boolean
    canHolds?: boolean
    canGovern?: boolean
    canApprovals?: boolean
    pipeline?: boolean
    modelGuid?: string
    landlord?: boolean
    holdsAwaiting?: number
    analyticsAwaiting?: number
  }>(),
  {
    canHolds: false,
    canGovern: false,
    canApprovals: false,
    pipeline: false,
    modelGuid: undefined,
    landlord: false,
    holdsAwaiting: undefined,
    analyticsAwaiting: undefined,
  },
)

const emit = defineEmits<{
  operate: [which: Operate]
  archiveKeys: [modelGuid: string]
}>()

const { t } = useI18n()
const format = useFormat()

const archiveKeys = useQuery({
  queryKey: computed(() => archiveKeyModelKey(props.modelGuid ?? '')),
  queryFn: () => archiveKeysApi.byModel(props.modelGuid ?? ''),
  enabled: computed(() => !props.pipeline && props.modelGuid !== undefined),
  retry: false,
  staleTime: 30_000,
})

const archiveKeysShown = computed(() => !props.pipeline && (archiveKeys.data.value?.total ?? 0) > 0)

const archiveKeysPill = computed(() => {
  const found = archiveKeys.data.value

  if (!found) return undefined

  const pill = summaryPill(found)

  return t(`archiveKeys.tile.${pill.key}`, { count: format.number(pill.count) })
})

const archiveKeysTone = computed(() => {
  const found = archiveKeys.data.value

  return found === undefined
    ? 'neutral'
    : found.failed > 0
      ? 'error'
      : found.indexing > 0
        ? 'warning'
        : 'success'
})

const archiveKeysMeta = computed(() => {
  const found = archiveKeys.data.value

  return found === undefined
    ? undefined
    : t('archiveKeys.tile.meta', {
        written: format.number(found.indexed),
        total: format.number(found.total),
      })
})

const report = useQuery({
  queryKey: computed(() => queryKeys.integrityReport(props.modelId)),
  queryFn: () => integrityApi.report(props.modelId),
  enabled: computed(() => props.canIntegrity && !props.pipeline),
  retry: false,
  staleTime: 30_000,
})

const analyticsEnabled = computed(() => props.canAnalytics && props.pipeline)

const instances = useQuery({
  queryKey: queryKeys.analyticsInstances(),
  queryFn: analyticsApi.instances,
  enabled: analyticsEnabled,
  retry: false,
})

const analyticsScoped = computed(() =>
  (instances.data.value ?? []).filter(
    (instance) =>
      !instance.deletedUser &&
      (instance.entityAnalysisModelId === props.modelId || instance.entityAnalysisModelId == null),
  ),
)

const analyticsCount = computed(() =>
  instances.isSuccess.value ? analyticsScoped.value.length : undefined,
)

const analyticsMeta = computed(() =>
  instances.isSuccess.value
    ? t('hierarchy.active', {
        count: analyticsScoped.value.filter((instance) => instance.active).length,
      })
    : undefined,
)

function awaitingPill(count: number | undefined): string | undefined {
  return count === undefined || count === 0 ? undefined : t('hierarchy.awaiting', { count })
}

const verdict = computed(() => (report.data.value ? verdictOf(report.data.value) : undefined))

const integrityPill = computed(() => {
  const found = verdict.value

  if (!found) return undefined

  return found === 'unsound'
    ? t('integrity.verdict.unsound')
    : found === 'warnings'
      ? t('integrity.verdict.warnings')
      : t('integrity.verdict.sound')
})

const integrityTone = computed(() => {
  const found = verdict.value

  return found === 'unsound' ? 'error' : found === 'warnings' ? 'warning' : 'success'
})
</script>

<template>
  <div class="contents">
    <HubTile
      v-if="pipeline && canAnalytics"
      key="analytics"
      id="analytics"
      :label="t('models.analytics.title')"
      :icon="BrainCircuit"
      :meta="analyticsMeta"
      :count="analyticsCount"
      :pill="awaitingPill(analyticsAwaiting)"
      tone="warning"
      :pending="instances.isPending.value"
      :order="135"
      @open="emit('operate', 'analytics')"
    />
    <HubTile
      v-if="!pipeline && canSample"
      key="sample"
      id="sample"
      :label="t('models.sample.title')"
      :icon="Download"
      :meta="t('models.sample.hint')"
      @open="emit('operate', 'sample')"
    />
    <HubTile
      v-if="!pipeline && canTestRequest"
      key="test-request"
      id="test-request"
      :label="t('models.testRequest.title')"
      :icon="Send"
      :meta="t('models.testRequest.hint')"
      @open="emit('operate', 'test-request')"
    />
    <HubTile
      v-if="!pipeline && canIntegrity"
      key="integrity"
      id="integrity"
      :label="t('models.integrity.title')"
      :icon="HeartPulse"
      :meta="t('models.integrity.hint')"
      :pill="integrityPill"
      :tone="integrityTone"
      @open="emit('operate', 'integrity')"
    />
    <HubTile
      v-if="!pipeline && canHolds"
      key="holds"
      id="holds"
      :label="t('models.holds.title')"
      :icon="Banknote"
      :meta="t('models.holds.hint')"
      :pill="awaitingPill(holdsAwaiting)"
      tone="warning"
      @open="emit('operate', 'holds')"
    />
    <HubTile
      v-if="!pipeline && canGovern"
      key="governance"
      id="governance"
      :label="t('models.governance.title')"
      :icon="ClipboardCheck"
      :meta="t('models.governance.hint')"
      @open="emit('operate', 'governance')"
    />
    <HubTile
      v-if="!pipeline && canApprovals"
      key="approvals"
      id="approvals"
      :label="t('models.approvals.title')"
      :icon="UserCheck"
      :meta="t('models.approvals.hint')"
      @open="emit('operate', 'approvals')"
    />
    <HubTile
      v-if="archiveKeysShown"
      key="archiveKeys"
      id="archive-keys"
      :label="t('archiveKeys.title')"
      :icon="KeyRound"
      :meta="archiveKeysMeta"
      :count="archiveKeys.data.value?.total"
      :pill="archiveKeysPill"
      :tone="archiveKeysTone"
      :openable="landlord"
      @open="emit('archiveKeys', modelGuid ?? '')"
    />
  </div>
</template>
