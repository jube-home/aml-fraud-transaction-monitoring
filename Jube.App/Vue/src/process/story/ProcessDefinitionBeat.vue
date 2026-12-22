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
import { computed, ref, type Component, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter, type RouteLocationRaw } from 'vue-router'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { GitBranch, Map as MapIcon, Trash2, Workflow, X } from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../../auth/me'
import GridRowSummary from '../../components/GridRowSummary.vue'
import type { GridSummaryFact, GridSummaryStat } from '../../components/gridRowSummaryTypes'
import HubDeck from '../../components/HubDeck.vue'
import HubTile from '../../components/HubTile.vue'
import { useFormat } from '../../composables/useFormat'
import { useBeatBack } from '../../story/beatBack'
import { useConfirmStore } from '../../stores/confirm'
import { useToasts } from '../../stores/toasts'
import { mapPermission } from '../mapApi'
import {
  approvePermission,
  authorPermission,
  canRetire,
  processApi,
  processKey,
  processVersionsKey,
  type ProcessDefinition,
  type ProcessVersion,
} from '../processApi'
import { defaultFilters, requestOf, searchApi, searchKey, searchPermission } from '../searchApi'
import ProcessEditorPage from '../ProcessEditorPage.vue'
import type { ProcessBranch } from './processStoryPath'
import ApprovalPanel from '../../components/ApprovalPanel.vue'
import { processApprovalSource } from '../processApprovalSource'
import ProcessSubmitForm from './ProcessSubmitForm.vue'

const props = defineProps<{ definition: ProcessDefinition }>()

const emit = defineEmits<{
  branch: [which: ProcessBranch]
  back: []
  saved: [versionId: number]
  version: [versionId: number]
}>()

interface Tile {
  id: string
  label: string
  meta: string
  icon: Component
  count?: number
  pending: boolean
  pill?: string
  open: () => void
}

const { t } = useI18n()
const { dateTime } = useFormat()
const router = useRouter()
const toasts = useToasts()
const confirm = useConfirmStore()
const client = useQueryClient()
const me = useQuery(meQueryOptions)

useBeatBack(() => ({ label: t('process.title'), testid: 'process-back', run: () => emit('back') }))

const caller = computed(() => ({
  userName: me.data.value?.userName ?? '',
  permissions: me.data.value?.permissions ?? [],
}))
const isProcess = computed(() => props.definition.kind === 1)
const mayAuthor = computed(() => hasPermission(me.data.value, authorPermission))
const mayApprove = computed(() => hasPermission(me.data.value, approvePermission))
const maySearch = computed(() => hasPermission(me.data.value, searchPermission))
const mayMap = computed(() => hasPermission(me.data.value, mapPermission))

const versions = useQuery({
  queryKey: computed(() => processVersionsKey(props.definition.id)),
  queryFn: () => processApi.versions(props.definition.id),
  retry: false,
})

const instances = useQuery({
  queryKey: computed(() => [...searchKey, 'definition', props.definition.definitionKey] as const),
  queryFn: () =>
    searchApi.search(
      requestOf(
        { ...defaultFilters, state: 'all', definitionKey: props.definition.definitionKey },
        undefined,
      ),
    ),
  enabled: computed(() => isProcess.value && maySearch.value),
  staleTime: 10_000,
  retry: false,
})

const versionList = computed(() => (Array.isArray(versions.data.value) ? versions.data.value : []))
const latest = computed(() =>
  versionList.value.reduce<(typeof versionList.value)[number] | undefined>(
    (found, version) =>
      found === undefined || version.versionNumber > found.versionNumber ? version : found,
    undefined,
  ),
)

const submitting = ref<ProcessVersion | null>(null)

const approvalSource = computed(() =>
  processApprovalSource({
    definition: props.definition,
    caller: () => caller.value,
    t,
    submit: (version) => {
      submitting.value = version
    },
    open: (versionId) => emit('version', versionId),
  }),
)

const holding = ref(false)
const editorVersion = ref<number | undefined>()

watch(
  [() => latest.value?.id, holding],
  ([id, held]) => {
    if (!held) editorVersion.value = id
  },
  { immediate: true },
)

const editable = computed(
  () => isProcess.value && mayAuthor.value && editorVersion.value !== undefined,
)

function go(to: RouteLocationRaw): void {
  void router.push(to)
}

const children = computed<Tile[]>(() => {
  const result: Tile[] = []

  if (!isProcess.value) return result

  if (maySearch.value) {
    const running = instances.data.value?.byState.find((facet) => facet.name === 'RUNNING')?.count

    result.push({
      id: 'instances',
      label: t('nav.adminProcessInstances'),
      meta:
        running === undefined
          ? t('adminHub.cards.processInstances')
          : t('hierarchy.active', { count: running }),
      icon: GitBranch,
      count: instances.data.value?.total,
      pending: instances.isPending.value,
      open: () => emit('branch', 'instances'),
    })
  }

  if (mayMap.value) {
    result.push({
      id: 'processMap',
      label: t('nav.adminProcessMap'),
      meta: t('adminHub.cards.processMap'),
      icon: MapIcon,
      pending: false,
      open: () => go({ name: 'adminProcessMap' }),
    })
  }

  return result
})

function versionText(value: number | null): string {
  return value === null ? '—' : t('process.versionLabel', { version: value })
}

const stats = computed<GridSummaryStat[]>(() => [
  {
    label: t('process.latest'),
    value: versionText(props.definition.latestVersionNumber),
    hint: t(`process.statuses.${props.definition.latestStatus}`),
  },
  { label: t('process.approved'), value: versionText(props.definition.approvedVersionNumber) },
])

const facts = computed<GridSummaryFact[]>(() => [
  { label: t('process.name'), value: props.definition.name },
  { label: t('editor.processKey'), value: props.definition.definitionKey, mono: true },
  { label: t('process.kind'), value: t(`process.kinds.${props.definition.kind}`) },
  {
    label: t('process.uploadedBy'),
    value: [
      props.definition.createdUser,
      props.definition.createdDate ? dateTime(props.definition.createdDate) : '',
    ]
      .filter((part) => part)
      .join(', '),
  },
])

const retire = useMutation({
  mutationFn: () => processApi.retire(props.definition.id),
  onSuccess: () => {
    toasts.success(t('process.done.retire'))
    void client.invalidateQueries({ queryKey: processKey })
    emit('back')
  },
  onError: (error) => toasts.apiError(error),
})

async function askDelete(): Promise<void> {
  const proceed = await confirm.ask({
    title: t('process.deleteTitle'),
    body: t('process.deleteBody'),
    confirmLabel: t('process.retire'),
    cancelLabel: t('process.cancel'),
  })

  if (proceed) retire.mutate()
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-3" data-testid="process-detail">
    <HubDeck v-if="children.length > 0" data-testid="process-children">
      <div class="grid grid-cols-[repeat(auto-fill,minmax(17rem,1fr))] gap-2">
        <HubTile
          v-for="tile in children"
          :id="tile.id"
          :key="tile.id"
          :label="tile.label"
          :icon="tile.icon"
          :meta="tile.meta"
          :count="tile.count"
          :pending="tile.pending"
          :pill="tile.pill"
          tone="warning"
          @open="tile.open()"
        />
      </div>
    </HubDeck>

    <ProcessEditorPage
      v-if="editable"
      :key="`editor-${editorVersion}`"
      :hosted-version-id="editorVersion"
      @hold="(value) => (holding = value)"
      data-testid="process-properties"
      @saved="(_definitionId, versionId) => emit('saved', versionId)"
      @close="emit('back')"
    >
      <template #after>
        <ApprovalPanel :source="approvalSource" />
        <ProcessSubmitForm
          v-if="submitting"
          :version="submitting"
          @done="submitting = null"
          @cancel="submitting = null"
        />
      </template>
      <template #footer>
        <button
          v-if="mayApprove && canRetire(definition, caller)"
          type="button"
          class="btn btn-sm btn-error btn-outline"
          :disabled="retire.isPending.value"
          :data-testid="`process-retire-${definition.id}`"
          @click="askDelete()"
        >
          <Trash2 class="size-4" aria-hidden="true" />
          {{ t('process.retire') }}
        </button>
      </template>
    </ProcessEditorPage>

    <section
      v-else
      class="card card-border border-base-300 bg-base-100"
      :aria-label="definition.name"
      data-testid="process-properties"
    >
      <header
        class="flex flex-wrap items-center gap-3 rounded-t-box border-b-2 border-b-accent bg-primary px-5 py-3 text-primary-content"
      >
        <Workflow class="size-5" aria-hidden="true" />
        <h3 class="text-base font-semibold">{{ definition.name }}</h3>
        <span class="badge badge-sm font-mono">{{ definition.definitionKey }}</span>
      </header>
      <div class="flex flex-col gap-4 p-5">
        <GridRowSummary :stats="stats" :facts="facts" :testid="`process-facts-${definition.id}`" />
        <ApprovalPanel :source="approvalSource" />
        <ProcessSubmitForm
          v-if="submitting"
          :version="submitting"
          @done="submitting = null"
          @cancel="submitting = null"
        />
      </div>
      <footer
        class="flex flex-wrap items-center justify-end gap-2 rounded-b-box border-t border-base-300 bg-base-100 px-5 py-3"
      >
        <button
          v-if="mayApprove && canRetire(definition, caller)"
          type="button"
          class="btn btn-sm btn-error btn-outline"
          :disabled="retire.isPending.value"
          :data-testid="`process-retire-${definition.id}`"
          @click="askDelete()"
        >
          <Trash2 class="size-4" aria-hidden="true" />
          {{ t('process.retire') }}
        </button>
        <button
          type="button"
          class="btn btn-sm btn-ghost"
          data-testid="process-close"
          @click="emit('back')"
        >
          <X class="size-4" aria-hidden="true" />
          {{ t('crud.close') }}
        </button>
      </footer>
    </section>
  </div>
</template>
