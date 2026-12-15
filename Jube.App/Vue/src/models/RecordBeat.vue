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
import { computed, onBeforeUnmount, ref, useSlots, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { ArrowLeft, LockOpen, Workflow } from 'lucide-vue-next'
import { queryKeys } from '../api/queryKeys'
import { useDirtyScope } from '../composables/useDirtyScope'
import { describeApiError } from '../api/problems'
import { hasPermission, meQueryOptions } from '../auth/me'
import type { OpenedRecord } from '../formModel/hierarchy'
import type { FormChild, FormModel } from '../formModel/types'
import { integrityApi } from '../integrity/api'
import { awaitingByKind } from '../integrity/model'
import { useBeatBack } from '../story/beatBack'
import { modelArea } from '../story/path'
import { modelUnlockPermission, storyApi } from '../story/api'
import {
  hiddenProcessChildren,
  referenceRecordChildren,
  operateProcessChildren,
  recordProcessHost,
} from '../process/recordProcessHost'
import { bindingPermission } from '../process/bindingApi'
import { mapPermission } from '../process/mapApi'
import ProcessOfferPanel from '../process/ProcessOfferPanel.vue'
import { useProcessEngine } from '../process/useProcessEngine'
import HubTile from '../components/HubTile.vue'
import ChildHubs from '../components/ChildHubs.vue'
import CrudPanel from '../components/CrudPanel.vue'

const props = defineProps<{
  record: OpenedRecord
  model: FormModel | undefined
  models: FormModel[]
  modelId: number
  root: boolean
  backLabel: string
  parentId?: number | string
  listRoute?: string
}>()

const emit = defineEmits<{
  child: [child: FormChild, startNew: boolean]
  back: []
  opened: [record: OpenedRecord]
  dirty: [dirty: boolean]
  processes: []
}>()

defineSlots<{ operate?(): unknown; extra?(): unknown }>()

const slots = useSlots()
const { t } = useI18n()
const hosted = useBeatBack(() => ({
  label: props.backLabel,
  testid: 'record-back',
  run: () => emit('back'),
}))
const queryClient = useQueryClient()
const me = useQuery(meQueryOptions)

const canUnlock = computed(
  () =>
    props.root &&
    props.record.values.locked === true &&
    hasPermission(me.data.value, modelUnlockPermission),
)

const reloads = ref(0)

const childDirty = useDirtyScope()
const panelDirty = ref(false)
const unsaved = computed(() => panelDirty.value || childDirty.value)

watch(unsaved, (dirty) => emit('dirty', dirty))
onBeforeUnmount(() => {
  if (unsaved.value) emit('dirty', false)
})

const engine = useProcessEngine()
const processHost = computed(() => recordProcessHost(props.model?.area))
const mayBind = computed(() => hasPermission(me.data.value, bindingPermission))
const offered = computed(() =>
  engine.on.value && mayBind.value && props.record.guid !== undefined
    ? processHost.value
    : undefined,
)
const processTile = computed(
  () =>
    props.model?.area === 'CaseWorkflow' &&
    props.record.guid !== undefined &&
    engine.on.value &&
    hasPermission(me.data.value, mapPermission),
)
const pipelineTitle = computed(() =>
  props.model?.area === 'EntityAnalysisModel'
    ? t('models.pipeline')
    : props.model?.area === 'CaseWorkflow'
      ? t('caseWorkflow.cards')
      : undefined,
)

const unlock = useMutation({
  mutationFn: () => storyApi.unlock(props.record.id),
  onSuccess: async () => {
    await queryClient.invalidateQueries({ queryKey: queryKeys.formRecords(modelArea, undefined) })
    reloads.value += 1
  },
})

const unlockFailure = computed(() =>
  unlock.error.value
    ? describeApiError(unlock.error.value, {
        failed: t('models.unlockFailed'),
        refused: t('models.refused'),
      })
    : undefined,
)

const pending = useQuery({
  queryKey: computed(() => queryKeys.integrityPending(props.modelId)),
  queryFn: () => integrityApi.pending(props.modelId),
  retry: false,
  staleTime: 30_000,
})

const ownPending = computed(() =>
  (pending.data.value ?? []).filter((row) => props.root || row.parentId === props.record.id),
)

const awaiting = computed(() => awaitingByKind(ownPending.value))
</script>

<template>
  <div class="flex flex-col gap-3" data-testid="record-beat">
    <div>
      <button
        v-if="!hosted"
        type="button"
        class="btn btn-sm"
        data-testid="record-back"
        @click="emit('back')"
      >
        <ArrowLeft class="size-4 rtl:rotate-180" aria-hidden="true" />
        {{ t('story.backTo', { label: backLabel }) }}
      </button>
      <button
        v-if="canUnlock"
        key="unlock"
        type="button"
        class="btn btn-sm ms-2"
        :disabled="unlock.isPending.value"
        :title="t('models.unlockHint')"
        data-testid="record-unlock"
        @click="unlock.mutate()"
      >
        <LockOpen class="size-4" aria-hidden="true" />
        {{ t('models.unlock') }}
      </button>
      <ul
        v-if="unlockFailure"
        class="mt-2 text-sm text-error"
        role="alert"
        data-testid="unlock-failed"
      >
        <li v-for="reason in unlockFailure" :key="reason">{{ reason }}</li>
      </ul>
    </div>

    <ChildHubs
      :model="model"
      :record="record"
      :models="models"
      :awaiting="awaiting"
      :hidden="hiddenProcessChildren(model?.area, engine.off.value || !mayBind)"
      :operate="operateProcessChildren(model?.area)"
      :references="referenceRecordChildren(model?.area)"
      :pipeline-title="pipelineTitle"
      @open="(child) => emit('child', child, false)"
      @add="(child) => emit('child', child, true)"
    >
      <template v-if="slots.operate || processTile" #operate>
        <slot name="operate" />
        <HubTile
          v-if="processTile"
          id="recordProcesses"
          key="processes"
          :label="t('caseWorkflow.processes')"
          :icon="Workflow"
          :meta="t('caseWorkflow.processesMeta')"
          tone="warning"
          :order="950"
          @open="emit('processes')"
        />
      </template>
      <template v-if="slots.extra" #extra>
        <slot name="extra" />
      </template>
    </ChildHubs>

    <section data-testid="record-properties">
      <CrudPanel
        v-if="model"
        :key="reloads"
        :area="model.area"
        :parent-id="parentId"
        :list-route="listRoute"
        :initial-id="record.id"
        form-only
        @opened="(opened) => emit('opened', opened)"
        @closed="emit('back')"
        @deleted="emit('back')"
        @dirty="(value) => (panelDirty = value)"
      >
      </CrudPanel>
    </section>

    <ProcessOfferPanel v-if="offered" key="offers" :kind="offered.kind" :guid="record.guid ?? ''" />
  </div>
</template>
