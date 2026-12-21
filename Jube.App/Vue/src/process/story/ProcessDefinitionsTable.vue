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
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { hasTemplateDelimiter } from '../editor/delimiters'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { CircleAlert, Download, Plus, Search, Upload, X } from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../../auth/me'
import ApiAlert from '../../components/ApiAlert.vue'
import DataGrid from '../../components/DataGrid.vue'
import FieldHelp from '../../components/FieldHelp.vue'
import PanelCard from '../../components/PanelCard.vue'
import LoadingBlock from '../../components/LoadingBlock.vue'
import type { GridActionEvent, GridBadge, GridColumn } from '../../components/dataGridTypes'
import { useDirtyGuard } from '../../composables/useDirtyGuard'
import { useGridExpandLabels } from '../../composables/useGridExpandLabels'
import { usePagerLabels } from '../../composables/usePagerLabels'
import { directionFor } from '../../i18n'
import { useToasts } from '../../stores/toasts'
import { definitionLabel } from '../definitionName'
import {
  authorPermission,
  processApi,
  processKey,
  processListKey,
  statusPending,
  type GuardFinding,
  type ProcessDefinition,
} from '../processApi'
import ProcessDefinitionSummary from './ProcessDefinitionSummary.vue'
import { statusTone } from './statusTone'
import { processTypes } from '../editor/processType'
import { viewStateFor } from '../../story/viewState'

const emit = defineEmits<{
  open: [definitionId: number]
  uploaded: [definitionId: number, versionId: number]
  create: []
}>()

const { t, locale } = useI18n()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()
const toasts = useToasts()
const client = useQueryClient()
const me = useQuery(meQueryOptions)

const mayAuthor = computed(() => hasPermission(me.data.value, authorPermission))
const direction = computed(() => directionFor(locale.value))

const definitions = useQuery({
  queryKey: processListKey,
  queryFn: () => processApi.list(),
  staleTime: 10_000,
  retry: false,
})

const kept = viewStateFor('list:processDefinitions')
const search = ref(kept.search)

watch(search, (text) => {
  kept.search = text
})

const visible = ref<number | undefined>(undefined)
const uploading = ref(false)

const list = computed<ProcessDefinition[]>(() =>
  Array.isArray(definitions.data.value) ? definitions.data.value : [],
)
const pendingCount = computed(
  () => list.value.filter((d) => d.latestStatus === statusPending).length,
)

const rows = computed(() =>
  list.value.map((definition) => ({
    ...definition,
    label: definitionLabel(definition.name, definition.definitionKey),
    find: `${definitionLabel(definition.name, definition.definitionKey)} ${definition.definitionKey}`.toLowerCase(),
  })),
)

function statusBadge(value: unknown): GridBadge {
  return { label: t(`process.statuses.${value}`), tone: statusTone(Number(value)) }
}

function versionText(value: unknown): string {
  return typeof value === 'number' ? t('process.versionLabel', { version: value }) : ''
}

function nameCell(row: object): HTMLElement {
  const definition = row as ProcessDefinition & { label: string }
  const button = document.createElement('button')
  const name = document.createElement('span')
  const key = document.createElement('span')

  button.type = 'button'
  button.className = 'flex cursor-pointer flex-col items-start py-0.5 text-start leading-tight'
  button.dataset.testid = `process-open-${definition.id}`
  name.className = 'link link-primary font-medium'
  name.textContent = definition.label
  key.className = 'font-mono text-xs text-base-content/70'
  key.textContent = definition.definitionKey
  button.append(name, key)
  button.addEventListener('click', () => emit('open', definition.id))

  return button
}

const columns = computed<GridColumn[]>(() => [
  { field: 'label', title: t('process.name'), minWidth: 260, draw: nameCell },
  {
    field: 'kind',
    title: t('process.kind'),
    width: 150,
    format: (value) => t(`process.kinds.${value}`),
  },
  {
    field: 'processTypeId',
    title: t('process.type'),
    width: 140,
    format: (value) => (typeof value === 'number' ? t(`process.types.${value}`) : '—'),
  },
  {
    field: 'latestVersionNumber',
    title: t('process.latest'),
    width: 150,
    mono: true,
    type: 'number',
    format: versionText,
  },
  { field: 'latestStatus', title: t('process.status'), width: 170, badge: statusBadge },
  {
    field: 'approvedVersionNumber',
    title: t('process.approved'),
    width: 170,
    mono: true,
    type: 'number',
    format: versionText,
  },
  { field: 'createdUser', title: t('process.uploadedBy'), width: 150 },
  {
    field: '',
    title: t('process.actions'),
    hiddenTitle: t('process.actions'),
    width: 110,
    pinned: true,
    actions: () => [{ id: 'open', label: t('process.open') }],
  },
])

function onAction(event: GridActionEvent): void {
  if (event.id === 'open') emit('open', (event.row as ProcessDefinition).id)
}

const kind = ref(1)
const name = ref('')
const type = ref(0)
const content = ref('')
const findings = ref<GuardFinding[]>([])

const delimited = computed(() => hasTemplateDelimiter(content.value))
const uploadReady = computed(
  () => name.value.trim().length > 0 && content.value.trim().length > 0 && !delimited.value,
)

useDirtyGuard(
  computed(() => name.value !== '' || content.value !== ''),
  () => t('crud.leave'),
)

async function pickFile(event: Event): Promise<void> {
  const file = (event.target as HTMLInputElement).files?.[0]

  if (!file) return

  content.value = await file.text()

  if (!name.value.trim()) name.value = file.name.replace(/\.[^.]+$/, '').slice(0, 100)
}

const upload = useMutation({
  mutationFn: () =>
    processApi.upload(
      kind.value,
      name.value.trim(),
      content.value,
      kind.value === 1 && type.value !== 0 ? type.value : null,
    ),
  onSuccess: (result) => {
    findings.value = result.findings

    if (!result.accepted) return

    toasts.success(t('process.uploaded'))
    content.value = ''
    name.value = ''
    uploading.value = false
    void client.invalidateQueries({ queryKey: processKey })

    if (result.version) emit('uploaded', result.version.processDefinitionId, result.version.id)
  },
  onError: (error) => toasts.apiError(error),
})
</script>

<template>
  <PanelCard compact data-testid="process-list">
    <template #actions>
      <label class="input input-sm w-full max-w-xs">
        <Search class="size-4 opacity-60" aria-hidden="true" />
        <input
          v-model="search"
          type="search"
          :placeholder="t('crud.searchPlaceholder')"
          :aria-label="t('crud.search')"
          data-testid="process-search"
        />
      </label>
      <span
        class="badge badge-sm badge-neutral font-mono tabular-nums"
        data-testid="process-count"
        >{{ visible ?? list.length }}</span
      >
      <FieldHelp :label="t('process.title')" :text="t('process.hint')" />
      <span
        v-if="pendingCount > 0"
        key="pending"
        class="badge badge-warning badge-sm"
        role="status"
        data-testid="process-pending"
        >{{ t('process.pending', { count: pendingCount }) }}</span
      >
      <button
        v-if="mayAuthor"
        key="upload"
        type="button"
        class="btn btn-sm ms-auto"
        :aria-expanded="uploading"
        data-testid="process-upload-toggle"
        @click="uploading = !uploading"
      >
        <Upload class="size-4" aria-hidden="true" />
        {{ t('process.upload') }}
      </button>
      <button
        v-if="mayAuthor"
        key="new"
        type="button"
        class="btn btn-sm btn-primary"
        data-testid="process-new"
        @click="emit('create')"
      >
        <Plus class="size-4" aria-hidden="true" />
        {{ t('editor.newProcess') }}
      </button>
    </template>

    <fieldset
      v-if="uploading && mayAuthor"
      key="upload"
      class="fieldset rounded-box border border-base-300 bg-base-200 p-4"
      data-testid="process-upload"
    >
      <legend class="fieldset-legend">{{ t('process.upload') }}</legend>
      <div class="flex flex-wrap items-end gap-3">
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('process.kind') }}</span>
          <select v-model.number="kind" class="select select-sm" data-testid="process-upload-kind">
            <option :value="1">{{ t('process.kinds.1') }}</option>
            <option :value="2">{{ t('process.kinds.2') }}</option>
          </select>
        </label>
        <label v-if="kind === 1" class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('process.type') }}</span>
          <select v-model.number="type" class="select select-sm" data-testid="process-upload-type">
            <option :value="0">{{ t('process.typeKeep') }}</option>
            <option v-for="value in processTypes" :key="value" :value="value">
              {{ t(`process.types.${value}`) }}
            </option>
          </select>
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('process.name') }}</span>
          <input
            v-model="name"
            type="text"
            class="input input-sm"
            maxlength="100"
            data-testid="process-upload-name"
          />
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('process.file') }}</span>
          <input
            type="file"
            class="file-input file-input-sm"
            accept=".bpmn,.dmn,.xml"
            data-testid="process-upload-file"
            @change="pickFile"
          />
        </label>
        <a
          class="btn btn-sm btn-ghost ms-auto"
          :href="processApi.templatesUrl()"
          download="jube-element-templates.json"
          data-testid="process-templates"
        >
          <Download class="size-4" aria-hidden="true" />
          {{ t('process.templates') }}
        </a>
      </div>
      <label class="flex flex-col gap-1">
        <span class="label text-xs">{{ t('process.content') }}</span>
        <textarea
          v-model="content"
          class="textarea textarea-sm w-full font-mono"
          rows="8"
          data-testid="process-upload-content"
        ></textarea>
      </label>
      <ApiAlert v-if="delimited" data-testid="process-upload-delimiter">
        {{ t('process.uploadDelimiter') }}
      </ApiAlert>
      <div
        v-if="findings.length > 0"
        role="alert"
        class="alert alert-error items-start"
        data-testid="process-findings"
      >
        <CircleAlert class="size-5 shrink-0" aria-hidden="true" />
        <div class="flex flex-col gap-1">
          <p class="font-semibold">{{ t('process.refused') }}</p>
          <ul class="flex flex-col gap-0.5 text-sm">
            <li v-for="(finding, index) in findings" :key="index">
              <code class="font-mono">{{ finding.code }}</code>
              <span v-if="finding.line !== null"> ({{ finding.line }}:{{ finding.column }})</span>
              {{ finding.message }}
            </li>
          </ul>
        </div>
      </div>
      <div class="flex flex-wrap justify-end gap-2">
        <button
          type="button"
          class="btn btn-sm btn-ghost"
          data-testid="process-upload-close"
          @click="uploading = false"
        >
          <X class="size-4" aria-hidden="true" />
          {{ t('crud.close') }}
        </button>
        <button
          type="button"
          class="btn btn-sm btn-primary"
          :disabled="!uploadReady || upload.isPending.value"
          :aria-busy="upload.isPending.value"
          data-testid="process-upload-submit"
          @click="upload.mutate()"
        >
          <Upload class="size-4" aria-hidden="true" />
          {{ t('process.uploadAction') }}
        </button>
      </div>
    </fieldset>

    <ApiAlert v-if="definitions.isError.value" key="failed" data-testid="process-failed">
      {{ t('process.failed') }}
    </ApiAlert>
    <LoadingBlock v-else-if="definitions.isPending.value" key="loading" :blocks="['h-64']" />
    <div v-else key="grid" data-testid="process-table">
      <DataGrid
        :columns="columns"
        :rows="rows"
        :direction="direction"
        filter-field="find"
        :filter-text="search.trim().toLowerCase()"
        :page-size="25"
        :pager-labels="pagerLabels"
        :empty-text="t('process.none')"
        :label="t('process.title')"
        :expand-labels="expandLabels"
        row-key="id"
        state-key="processDefinitions"
        @action="onAction"
        @visible-rows="(count) => (visible = count)"
      >
        <template #summary="{ row }">
          <ProcessDefinitionSummary v-if="row" :definition="row as ProcessDefinition" />
        </template>
      </DataGrid>
    </div>
  </PanelCard>
</template>
