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
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { History, ListChecks } from 'lucide-vue-next'
import ApiAlert from '../components/ApiAlert.vue'
import ConfirmDialog from '../components/ConfirmDialog.vue'
import PanelCard from '../components/PanelCard.vue'
import StatCard from '../components/StatCard.vue'
import { useFormat } from '../composables/useFormat'
import { toneClass } from '../replay/replayApi'
import { useToasts } from '../stores/toasts'
import {
  archiveKeyRecordKey,
  archiveKeysApi,
  archiveKeysKey,
  archiveKeyStatus,
  canRequest,
  isActive,
  kindLabelKey,
  recordRefetchInterval,
  requestKindLabelKey,
  statusLabelKey,
  statusTone,
} from './archiveKeysApi'

const props = defineProps<{ guid: string }>()

const { t } = useI18n()
const format = useFormat()
const toasts = useToasts()
const client = useQueryClient()

const loaded = useQuery({
  queryKey: computed(() => archiveKeyRecordKey(props.guid)),
  queryFn: () => archiveKeysApi.get(props.guid),
  refetchInterval: (query) => recordRefetchInterval(query.state.data?.statusId),
  retry: false,
})

const field = computed(() => loaded.data.value ?? null)
const active = computed(() => isActive(field.value?.statusId))
const confirming = ref(false)

const when = (value: string | null): string => (value ? format.dateTime(value) : '–')

const facts = computed(() => {
  const now = field.value

  if (!now) return []

  return [
    { label: t('archiveKeys.columns.tenant'), value: now.tenantName ?? '–' },
    { label: t('archiveKeys.columns.model'), value: now.entityAnalysisModelName ?? '–' },
    { label: t('archiveKeys.columns.key'), value: now.key },
    { label: t('archiveKeys.columns.kind'), value: t(kindLabelKey(now.sourceKindId)) },
    {
      label: t('archiveKeys.record.requested'),
      value: `${when(now.requestedDate)} · ${now.requestedUser ?? '–'} · ${t(requestKindLabelKey(now.requestKindId))}`,
    },
    { label: t('archiveKeys.record.eligible'), value: when(now.eligibleDate) },
    { label: t('archiveKeys.record.started'), value: when(now.startedDate) },
    { label: t('archiveKeys.record.heartbeat'), value: when(now.heartbeatDate) },
    { label: t('archiveKeys.columns.completed'), value: when(now.completedDate) },
    { label: t('archiveKeys.record.runs'), value: format.number(now.runCount) },
    { label: t('archiveKeys.columns.progress'), value: format.percent(now.percent / 100) },
    {
      label: t('archiveKeys.record.position'),
      value: `${format.number(now.lastArchiveId ?? 0)} / ${format.number(now.highWaterMarkId ?? 0)}`,
    },
  ]
})

const sample = computed(() => {
  const now = field.value

  if (!now || now.sampleCompared === 0) return t('archiveKeys.record.sampleNone')

  return now.sampleMismatched === 0
    ? t('archiveKeys.record.sampleAgrees', { count: format.number(now.sampleCompared) })
    : t('archiveKeys.record.sampleDiffers', {
        count: format.number(now.sampleMismatched),
        compared: format.number(now.sampleCompared),
      })
})

const request = useMutation({
  mutationFn: () => archiveKeysApi.request(props.guid),
  onSuccess: (next) => {
    confirming.value = false
    toasts.success(t('archiveKeys.record.requestedToast'))
    client.setQueryData(archiveKeyRecordKey(props.guid), next)
    void client.invalidateQueries({ queryKey: archiveKeysKey })
  },
  onError: (error) => {
    confirming.value = false
    toasts.apiError(error)
  },
})
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" data-testid="archive-key-record">
    <ApiAlert v-if="loaded.isError.value" key="failed" data-testid="archive-key-record-failed">
      {{ t('archiveKeys.record.failed') }}
    </ApiAlert>

    <div v-else-if="loaded.isPending.value" key="loading" class="flex flex-col gap-3" role="status">
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-32 w-full"></div>
      <div class="skeleton h-24 w-full"></div>
    </div>

    <template v-else-if="field">
      <PanelCard
        key="what"
        :title="t('archiveKeys.record.what')"
        :level="2"
        :hint="t('archiveKeys.record.whatHint')"
      >
        <template #icon>
          <History class="size-4" />
        </template>
        <template #actions>
          <span
            class="badge badge-sm ms-auto"
            :class="toneClass('badge', statusTone(field.statusId))"
            data-testid="archive-key-record-state"
            >{{ t(statusLabelKey(field.statusId)) }}</span
          >
          <button
            type="button"
            class="btn btn-sm btn-primary btn-outline"
            :disabled="!canRequest(field.statusId) || request.isPending.value"
            data-testid="archive-key-request"
            @click="confirming = true"
          >
            <History class="size-4" aria-hidden="true" />
            {{ t('archiveKeys.record.request') }}
          </button>
        </template>

        <ApiAlert
          v-if="field.statusId === archiveKeyStatus.failed"
          key="error"
          class="text-sm"
          data-testid="archive-key-record-error"
        >
          <span dir="auto">{{ field.errorMessage ?? t('archiveKeys.field.failed') }}</span>
        </ApiAlert>

        <progress
          v-if="active"
          key="progress"
          class="progress progress-primary w-full"
          :value="field.percent"
          max="100"
          :aria-label="t('archiveKeys.columns.progress')"
          data-testid="archive-key-record-progress"
        ></progress>

        <dl
          class="grid grid-cols-[max-content_1fr] gap-x-6 gap-y-1 text-sm"
          data-testid="archive-key-record-facts"
        >
          <template v-for="fact in facts" :key="fact.label">
            <dt class="text-secondary">{{ fact.label }}</dt>
            <dd dir="auto">{{ fact.value }}</dd>
          </template>
        </dl>
      </PanelCard>

      <PanelCard
        key="counters"
        :title="t('archiveKeys.record.counters')"
        :level="2"
        :hint="t('archiveKeys.record.countersHint')"
      >
        <template #icon>
          <ListChecks class="size-4" />
        </template>

        <div class="grid gap-3 sm:grid-cols-2 lg:grid-cols-5" data-testid="archive-key-counters">
          <StatCard :title="t('archiveKeys.columns.scanned')" small>
            {{ format.number(field.scanned) }}
          </StatCard>
          <StatCard :title="t('archiveKeys.columns.withValue')" small>
            {{ format.number(field.withValue) }}
          </StatCard>
          <StatCard :title="t('archiveKeys.columns.inserted')" small>
            {{ format.number(field.inserted) }}
          </StatCard>
          <StatCard :title="t('archiveKeys.columns.updated')" small>
            {{ format.number(field.updated) }}
          </StatCard>
          <StatCard :title="t('archiveKeys.columns.castFailed')" small>
            <span :class="field.castFailed > 0 ? 'text-warning' : ''">{{
              format.number(field.castFailed)
            }}</span>
          </StatCard>
        </div>

        <p
          class="text-sm"
          :class="field.sampleMismatched > 0 ? 'text-warning' : 'text-secondary'"
          data-testid="archive-key-record-sample"
        >
          {{ sample }}
        </p>
      </PanelCard>

      <ConfirmDialog
        id="archive-key-request"
        :open="confirming"
        :title="t('archiveKeys.record.requestTitle')"
        :body="t('archiveKeys.record.requestBody')"
        :confirm-label="t('archiveKeys.record.request')"
        :cancel-label="t('archiveKeys.record.cancel')"
        :confirm-disabled="request.isPending.value"
        @confirm="request.mutate()"
        @cancel="confirming = false"
      />
    </template>
  </div>
</template>
