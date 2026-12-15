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
import ApiAlert from '../components/ApiAlert.vue'
import DataGrid from '../components/DataGrid.vue'
import GridSection from '../components/GridSection.vue'
import type { GridColumn } from '../components/dataGridTypes'
import { wrappedCell } from '../components/gridCells'
import { directionFor } from '../i18n'
import StatCard from '../components/StatCard.vue'
import { useFormat } from '../composables/useFormat'
import { intlTag } from '../composables/useFormat'
import { formatBytes } from '../preservation/state'
import {
  archiveKeysApi,
  archiveKeyStatisticsKey,
  findingSeverityLabelKey,
  findingSeverityTone,
} from './archiveKeysApi'

const { t, locale } = useI18n()
const format = useFormat()

const statistics = useQuery({
  queryKey: archiveKeyStatisticsKey(),
  queryFn: () => archiveKeysApi.statistics(),
  retry: false,
  staleTime: 30_000,
})

const found = computed(() => statistics.data.value)
const bytes = (value: number) => formatBytes(value, intlTag(locale.value))

const badgeClass = {
  error: 'badge-error',
  warning: 'badge-warning',
  info: 'badge-soft badge-info',
} as const

const direction = computed(() => directionFor(locale.value))

const findingRows = computed(() =>
  (found.value?.findings ?? []).map((finding) => ({
    ...finding,
    key: `${finding.code}:${finding.subject ?? ''}`,
    about: finding.subject || t('archiveKeys.findings.whole'),
    severity: t(findingSeverityLabelKey(finding.severityId)),
  })),
)

type FindingRow = (typeof findingRows.value)[number]

function textColumn(
  field: 'about' | 'message' | 'meaning' | 'action',
  title: string,
  className = '',
): GridColumn {
  return {
    field,
    title,
    minWidth: 200,
    draw: (row) => wrappedCell(String((row as FindingRow)[field] ?? ''), '', className),
  }
}

const findingColumns = computed<GridColumn[]>(() => [
  {
    field: 'severity',
    title: t('archiveKeys.findings.severity'),
    width: 130,
    draw: (data) => {
      const row = data as FindingRow
      const badge = document.createElement('span')

      badge.className = `badge badge-sm whitespace-nowrap ${badgeClass[findingSeverityTone(row.severityId)]}`
      badge.textContent = row.severity

      return badge
    },
  },
  textColumn('about', t('archiveKeys.findings.about'), 'font-mono'),
  textColumn('message', t('archiveKeys.findings.found')),
  textColumn('meaning', t('archiveKeys.findings.meaning')),
  textColumn('action', t('archiveKeys.findings.action')),
])

function findingTestId(): string {
  return 'archive-keys-finding'
}
</script>

<template>
  <GridSection :title="t('archiveKeys.status.title')" :hint="t('archiveKeys.status.hint')">
    <ApiAlert v-if="statistics.isError.value" key="failed" data-testid="archive-keys-status-failed">
      {{ t('archiveKeys.status.failed') }}
    </ApiAlert>

    <div
      v-else-if="statistics.isPending.value"
      key="loading"
      class="flex flex-col gap-3"
      role="status"
    >
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-20 w-full"></div>
    </div>

    <div v-else-if="found" key="loaded" class="flex flex-col gap-3">
      <div class="grid gap-3 sm:grid-cols-2 lg:grid-cols-4" data-testid="archive-keys-figures">
        <StatCard
          :title="t('archiveKeys.status.keys')"
          :help="t('archiveKeys.status.keysHelp')"
          small
          value-testid="archive-keys-figure-keys"
        >
          {{ format.number(Math.round(found.archiveKeyTable.estimatedRows)) }}
        </StatCard>
        <StatCard
          :title="t('archiveKeys.status.size')"
          :help="t('archiveKeys.status.sizeHelp')"
          small
          value-testid="archive-keys-figure-size"
        >
          {{ bytes(found.archiveKeyTable.totalSizeBytes) }}
        </StatCard>
        <StatCard
          :title="t('archiveKeys.status.perTransaction')"
          :help="t('archiveKeys.status.perTransactionHelp')"
          small
          value-testid="archive-keys-figure-per-transaction"
        >
          {{ format.fixed(found.keysPerArchivedTransaction, 1) }}
        </StatCard>
        <StatCard
          :title="t('archiveKeys.status.dead')"
          :help="t('archiveKeys.status.deadHelp')"
          small
          value-testid="archive-keys-figure-dead"
        >
          {{ format.percent(found.archiveKeyTable.deadTupleRatio ?? 0) }}
        </StatCard>
      </div>

      <div
        v-if="found.findings.length > 0"
        key="findings"
        class="min-w-0"
        data-testid="archive-keys-findings"
      >
        <DataGrid
          auto-height
          :columns="findingColumns"
          :rows="findingRows"
          :direction="direction"
          :empty-text="t('archiveKeys.status.clear')"
          :label="t('archiveKeys.findings.title')"
          row-key="key"
          :row-test-id="findingTestId"
        />
      </div>

      <ApiAlert v-else key="clear" kind="info" class="text-sm" data-testid="archive-keys-clear">
        {{ t('archiveKeys.status.clear') }}
      </ApiAlert>
    </div>
  </GridSection>
</template>
