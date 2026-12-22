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
import { computed, ref, useId, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery, useQueryClient } from '@tanstack/vue-query'
import { describeApiError } from '../api/problems'
import { queryKeys } from '../api/queryKeys'
import {
  importCounts,
  importRefetchInterval,
  importStatusLabelKey,
  importStatusTone,
  isImportActive,
  sanctionImportStatus,
  sanctionsApi,
} from './api'
import ApiAlert from '../components/ApiAlert.vue'
import FileUpload from '../components/FileUpload.vue'
import PanelCard from '../components/PanelCard.vue'
import { Upload } from 'lucide-vue-next'
import ProblemAlert from '../components/ProblemAlert.vue'
import { useFormat } from '../composables/useFormat'
import { toneClass } from '../replay/replayApi'
import SanctionImports from './SanctionImports.vue'

withDefaults(defineProps<{ allowed?: boolean }>(), { allowed: true })

const { t } = useI18n()
const id = useId()
const format = useFormat()
const client = useQueryClient()

const sourceId = ref('')
const problems = ref<string[]>([])
const loaded = ref('')
const followedGuid = ref('')

const sources = useQuery({
  queryKey: queryKeys.sanctionSources(),
  queryFn: sanctionsApi.sources,
  retry: false,
})

const list = computed(() => sources.data.value ?? [])

watch(
  list,
  (value) => {
    if (sourceId.value === '' && value.length > 0) sourceId.value = String(value[0]!.id)
  },
  { immediate: true },
)

watch(sourceId, (_now, before) => {
  if (before === '') return

  loaded.value = ''
  followedGuid.value = ''
})

const followed = useQuery({
  queryKey: computed(() => queryKeys.sanctionImport(followedGuid.value)),
  queryFn: () => sanctionsApi.importByGuid(followedGuid.value),
  enabled: computed(() => followedGuid.value !== ''),
  refetchInterval: (query) => importRefetchInterval(query.state.data?.statusId),
  retry: false,
})

const current = computed(() => (followedGuid.value === '' ? null : (followed.data.value ?? null)))
const counts = computed(() => (current.value ? importCounts(current.value) : []))

watch(
  () => current.value?.statusId,
  (now, before) => {
    if (current.value && isImportActive(before) && !isImportActive(now)) {
      void client.invalidateQueries({
        queryKey: queryKeys.sanctionImports(current.value.sanctionEntrySourceId),
      })
    }
  },
)

async function upload(file: File): Promise<void> {
  const target = Number(sourceId.value)
  const queued = await sanctionsApi.importFile(target, file)

  if (queued) client.setQueryData(queryKeys.sanctionImport(queued.guid), queued)

  followedGuid.value = queued?.guid ?? ''

  void client.invalidateQueries({ queryKey: queryKeys.sanctionImports(target) })
}

function uploaded(filename: string): void {
  problems.value = []
  loaded.value = filename
}

function failed(error: unknown): void {
  loaded.value = ''
  problems.value = describeApiError(error, {
    failed: t('sanctionsLoader.failed'),
    refused: t('sanctionsLoader.refused'),
  })
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4">
    <PanelCard :title="t('sanctionsLoader.title')" :level="2">
      <template #icon>
        <Upload class="size-4" />
      </template>
      <div class="flex min-w-0 flex-col gap-4" data-testid="sanctions-loader">
        <p class="text-sm text-secondary">{{ t('sanctionsLoader.hint') }}</p>

        <p
          v-if="!allowed"
          key="refused"
          class="text-sm"
          role="status"
          data-testid="sanctions-refused"
        >
          {{ t('sanctionsLoader.refused') }}
        </p>

        <template v-else>
          <label class="flex flex-col gap-1" :for="`${id}-source`">
            <span class="label text-xs">{{ t('sanctionsLoader.source') }}</span>
            <select
              :id="`${id}-source`"
              v-model="sourceId"
              class="select select-sm w-full max-w-sm"
              :disabled="sources.isPending.value"
              data-testid="sanctions-source"
            >
              <option v-for="source in list" :key="source.id" :value="String(source.id)">
                {{ source.name }}
              </option>
            </select>
          </label>

          <FileUpload
            :label="t('sanctionsLoader.file')"
            :extensions="['.csv']"
            :upload="upload"
            :disabled="sourceId === ''"
            @uploaded="uploaded"
            @failed="failed"
          />

          <ProblemAlert
            v-if="problems.length > 0"
            key="problems"
            :reasons="problems"
            data-testid="sanctions-problems"
          />
          <p
            v-else-if="loaded"
            key="loaded"
            class="text-sm"
            role="status"
            data-testid="sanctions-loaded"
          >
            {{
              followedGuid === ''
                ? t('sanctionsLoader.loaded', { name: loaded })
                : t('sanctionsLoader.queued', { name: loaded })
            }}
          </p>

          <div
            v-if="current"
            key="import"
            class="flex min-w-0 flex-col gap-3"
            data-testid="sanctions-import"
          >
            <p class="flex flex-wrap items-center gap-2 text-sm" role="status">
              <span class="text-secondary">{{ t('sanctionsLoader.status') }}</span>
              <span
                class="badge badge-sm"
                :class="toneClass('badge', importStatusTone(current.statusId))"
                data-testid="sanctions-import-status"
                >{{ t(importStatusLabelKey(current.statusId)) }}</span
              >
              <span v-if="current.fileName" key="file" dir="auto">{{ current.fileName }}</span>
            </p>

            <ApiAlert
              v-if="followed.isError.value"
              key="follow"
              kind="warning"
              class="text-sm"
              data-testid="sanctions-import-follow-failed"
            >
              {{ t('sanctionsLoader.followFailed') }}
            </ApiAlert>

            <ApiAlert
              v-if="current.statusId === sanctionImportStatus.failed"
              key="error"
              class="text-sm"
              data-testid="sanctions-import-error"
            >
              <span dir="auto">{{ current.error ?? t('sanctionsLoader.failedUnknown') }}</span>
            </ApiAlert>
            <dl
              v-else-if="current.statusId === sanctionImportStatus.succeeded"
              key="counts"
              class="grid grid-cols-[max-content_1fr] gap-x-6 gap-y-1 text-sm"
              data-testid="sanctions-import-counts"
            >
              <template v-for="count in counts" :key="count.field">
                <dt class="text-secondary">{{ t(count.labelKey) }}</dt>
                <dd class="font-mono tabular-nums" :data-testid="`sanctions-import-${count.field}`">
                  {{ format.number(count.value) }}
                </dd>
              </template>
            </dl>
          </div>
        </template>
      </div>
    </PanelCard>

    <SanctionImports
      v-if="allowed && sourceId !== ''"
      key="imports"
      :source-id="Number(sourceId)"
    />
  </div>
</template>
