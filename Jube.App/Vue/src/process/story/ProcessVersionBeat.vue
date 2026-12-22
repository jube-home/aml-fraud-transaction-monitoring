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
import { Download, FileCode2, Workflow } from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../../auth/me'
import GridRowSummary from '../../components/GridRowSummary.vue'
import type { GridSummaryFact } from '../../components/gridRowSummaryTypes'
import PanelCard from '../../components/PanelCard.vue'
import { useBeatBack } from '../../story/beatBack'
import BpmnPreview from '../BpmnPreview.vue'
import ProcessEditorPage from '../ProcessEditorPage.vue'
import { definitionFileName, downloadText } from '../download'
import { authorPermission, processApi, processVersionKey } from '../processApi'
import { useCollapsedCards } from '../../preferences/useCollapsedCards'

const props = defineProps<{ versionId: number; backLabel: string }>()

const emit = defineEmits<{ back: []; saved: [versionId: number] }>()
const cards = useCollapsedCards()

const { t } = useI18n()
const me = useQuery(meQueryOptions)

useBeatBack(() => ({
  label: props.backLabel,
  testid: 'process-version-back',
  run: () => emit('back'),
}))

const mayAuthor = computed(() => hasPermission(me.data.value, authorPermission))

const viewed = useQuery({
  queryKey: computed(() => processVersionKey(props.versionId)),
  queryFn: () => processApi.version(props.versionId),
  retry: false,
})

const isBpmn = computed(() => viewed.data.value?.kind === 1)
const editable = computed(() => mayAuthor.value && isBpmn.value)

const facts = computed<GridSummaryFact[]>(() => {
  const version = viewed.data.value

  if (!version) return []

  return [
    { label: t('process.topics'), value: version.topics.join(', ') || '—', mono: true },
    {
      label: t('process.calls'),
      value: [...version.calledDefinitionKeys, ...version.decisionKeys].join(', ') || '—',
      mono: true,
    },
    { label: t('process.runAs'), value: version.runAsUser ?? '—' },
    {
      label: t('process.requiredPermissionsShort'),
      value: version.requiredPermissions.join(', ') || '—',
      mono: true,
    },
    {
      label: t('process.historyDays'),
      value: String(version.historyTimeToLiveDays ?? '—'),
      mono: true,
    },
    ...(version.decisionReason
      ? [{ label: t('process.reason'), value: version.decisionReason }]
      : []),
  ]
})

function download(): void {
  const version = viewed.data.value

  if (!version || version.content === null) return

  downloadText(
    definitionFileName(version.definitionKey, version.versionNumber, version.kind),
    version.content,
  )
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-3">
    <p v-if="viewed.isError.value" key="failed" role="alert" class="alert alert-error">
      {{ t('process.failed') }}
    </p>
    <div
      v-else-if="viewed.isPending.value"
      key="loading"
      class="skeleton h-64 w-full"
      role="status"
      :aria-label="t('crud.loading')"
    ></div>
    <div
      v-else-if="viewed.data.value"
      key="viewer"
      class="flex min-w-0 flex-col gap-3"
      data-testid="process-viewer"
    >
      <div v-if="!editable" class="flex flex-wrap items-center justify-end gap-2">
        <button
          type="button"
          class="btn btn-sm"
          data-testid="process-viewer-download"
          @click="download()"
        >
          <Download class="size-4" aria-hidden="true" />
          {{ viewed.data.value.kind === 2 ? t('editor.downloadDmn') : t('editor.downloadBpmn') }}
        </button>
      </div>

      <PanelCard
        v-if="isBpmn && !editable && viewed.data.value.content"
        :title="t('process.previewLabel')"
        compact
      >
        <template #icon>
          <Workflow class="size-4" />
        </template>
        <BpmnPreview :xml="viewed.data.value.content" />
      </PanelCard>

      <ProcessEditorPage
        v-if="editable"
        :hosted-version-id="versionId"
        data-testid="process-version-editor"
        @saved="(_definitionId, saved) => emit('saved', saved)"
        @close="emit('back')"
      />

      <PanelCard compact>
        <GridRowSummary :facts="facts" :testid="`process-version-facts-${versionId}`" />
      </PanelCard>

      <details
        class="collapse collapse-arrow rounded-box border border-base-300 bg-base-100"
        data-testid="process-source-toggle"
        :open="cards.isOpen('processVersion:source')"
        @toggle="cards.toggled('processVersion:source', $event)"
      >
        <summary class="collapse-title flex items-center gap-2 py-3 text-sm heading-title">
          <FileCode2 class="size-4" aria-hidden="true" />
          {{ t('process.showSource') }}
        </summary>
        <div class="collapse-content min-w-0">
          <pre
            class="max-h-96 overflow-auto rounded-field bg-base-200 p-3 font-mono text-xs"
            data-testid="process-source"
            >{{ viewed.data.value.content }}</pre>
        </div>
      </details>
    </div>
  </div>
</template>
