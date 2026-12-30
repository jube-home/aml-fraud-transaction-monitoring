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
import { useDirtyScope } from '../composables/useDirtyScope'
import { computed, defineAsyncComponent, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import { integrityApi } from '../integrity/api'
import { analyticsPermission, type InstanceRow } from '../askJoobyAnalytics/model'
import type { TrainedModel } from '../askJoobyAnalytics/types'
import { stateOf } from '../approval/model'
import { hasPermission, meQueryOptions } from '../auth/me'
import { useApprovalState } from '../composables/useApprovalState'
import { usePendingCounts } from '../composables/usePendingCounts'
import {
  approvalKey,
  useRecordApprovals,
  type ApprovalTarget,
} from '../composables/useRecordApprovals'
import { formModelApi } from '../formModel/api'
import {
  newLevel,
  parentValueOf,
  recordName,
  type Level,
  type OpenedRecord,
} from '../formModel/hierarchy'
import { useFormModels } from '../formModel/useFormModels'
import type { FormChild, FormModel, RecordValues } from '../formModel/types'
import {
  integrityPermission,
  analyticsInstanceKind,
  awaitingByKind,
  awaitingInList,
  awaitingValuesOf,
  holdDecisionKind,
} from '../integrity/model'
import { recordFacts, type FactLabels } from '../story/facts'
import { useListFacts } from '../story/useListFacts'
import { whereOf, type Beat, type StoryFact } from '../story/model'
import {
  decodeAddress,
  encodeAddress,
  modelArea,
  type Operate,
  type RecordView,
  type StoryStep,
} from '../story/path'
import ConfirmDialog from '../components/ConfirmDialog.vue'
import CrudPanel from '../components/CrudPanel.vue'
import ModelOperateCards from './ModelOperateCards.vue'
import ModelGovernancePanel from '../governance/ModelGovernancePanel.vue'
import ModelApprovalRequirements from './ModelApprovalRequirements.vue'
import { operationPermitted } from '../permissions/areaOperations'
import ModelSample from '../sample/ModelSample.vue'
import ModelTestRequest from '../testRequest/ModelTestRequest.vue'
import ModelsTable from './ModelsTable.vue'
import ApiAlert from '../components/ApiAlert.vue'
import {
  archiveKeyRecordKey,
  archiveKeysApi,
  statusLabelKey,
  statusTone,
} from '../archiveKeys/archiveKeysApi'
import ArchiveKeyRecord from '../archiveKeys/ArchiveKeyRecord.vue'
import ArchiveKeysList from '../archiveKeys/ArchiveKeysList.vue'
import NewRecordBeat from '../components/NewRecordBeat.vue'
import RecordBeat from './RecordBeat.vue'
import { holdReadPermissions } from './holds/api'
import WorkflowProcessOverview from '../process/WorkflowProcessOverview.vue'
import StorySpine from '../components/StorySpine.vue'

const loadIntegrity = () => import('./IntegrityPanel.vue')
const loadHeldPayments = () => import('./holds/HeldPayments.vue')
const loadAnalyticsInstances = () => import('../askJoobyAnalytics/AskJoobyAnalyticsInstances.vue')
const loadAnalyticsModel = () => import('../askJoobyAnalytics/AskJoobyAnalyticsModelCanvas.vue')
const IntegrityPanel = defineAsyncComponent({ loader: loadIntegrity, onError: () => undefined })
const HeldPayments = defineAsyncComponent({ loader: loadHeldPayments, onError: () => undefined })
const AskJoobyAnalyticsInstances = defineAsyncComponent({
  loader: loadAnalyticsInstances,
  onError: () => undefined,
})
const AskJoobyAnalyticsModelCanvas = defineAsyncComponent({
  loader: loadAnalyticsModel,
  onError: () => undefined,
})

const props = defineProps<{ path?: string }>()

const emit = defineEmits<{ path: [text: string] }>()

const samplePermission = 40
const testRequestPermission = 97
const governancePermission = 6
const governedAreas = ['ExhaustiveSearchInstance', 'EntityAnalysisModelHttpAdaptation']

const { t } = useI18n()
const { models } = useFormModels()
const me = useQuery(meQueryOptions)

const model = ref<OpenedRecord>()
const operate = ref<Operate>()
const analytics = ref<{ model: TrainedModel; instance: InstanceRow }>()
const creating = ref(false)
const levels = ref<Level[]>([])
const pending = ref<StoryStep[]>([])
const wanted = ref<number>()
const wantedOperate = ref<Operate>()
const recordView = ref<RecordView>()
const governanceFocus = ref<string>()
const keyField = ref<string>()
const dirty = ref(false)
const childDirty = useDirtyScope()
const leaving = ref<(() => void) | undefined>()

const modelForm = computed(() => models.value.find((candidate) => candidate.area === modelArea))
const canSample = computed(() => hasPermission(me.data.value, samplePermission))
const canTestRequest = computed(() => hasPermission(me.data.value, testRequestPermission))
const canHolds = computed(() => hasPermission(me.data.value, ...holdReadPermissions))
const canGovern = computed(() => hasPermission(me.data.value, governancePermission))
const canApprovals = computed(() => operationPermitted(modelArea, 'update', me.data.value))
const canIntegrity = computed(() => hasPermission(me.data.value, integrityPermission.view))
const canSynchronise = computed(() => hasPermission(me.data.value, integrityPermission.synchronise))
const canAnalytics = computed(() => hasPermission(me.data.value, ...analyticsPermission.view))
const canSetActive = computed(() => hasPermission(me.data.value, analyticsPermission.setActive))
const canDeleteAnalytics = computed(() => hasPermission(me.data.value, analyticsPermission.delete))

const labels = computed<FactLabels>(() => ({
  active: t('models.active'),
  inactive: t('models.inactive'),
  locked: t('models.locked'),
  version: (version) => t('models.version', { version }),
  awaiting: (count) => t('models.awaitingFact', { count }),
}))

const modelIds = computed(() => (model.value ? [model.value.id] : []))
const awaiting = usePendingCounts(modelIds)
const approvalState = useApprovalState()

watch(
  [canIntegrity, canAnalytics],
  ([integrity, analytics]) => {
    if (!integrity && !analytics) return

    const preload = () => {
      if (integrity) void loadIntegrity().catch(() => undefined)

      if (analytics) {
        void loadAnalyticsInstances().catch(() => undefined)
        void loadAnalyticsModel().catch(() => undefined)
      }
    }

    if (typeof requestIdleCallback === 'function') requestIdleCallback(preload)
    else setTimeout(preload, 0)
  },
  { immediate: true },
)

function modelOf(area: string): FormModel | undefined {
  return models.value.find((candidate) => candidate.area === area)
}

const approvalTargets = computed<ApprovalTarget[]>(() => {
  const targets: ApprovalTarget[] = []
  const kind = modelForm.value?.approval?.kind

  if (model.value && kind !== undefined) targets.push({ kind, id: model.value.id })

  for (const level of levels.value) {
    const levelKind = modelOf(level.area)?.approval?.kind

    if (level.record && levelKind !== undefined)
      targets.push({ kind: levelKind, id: level.record.id })
  }

  return targets
})

const statuses = useRecordApprovals(approvalTargets)

const lookup = useQuery({
  queryKey: computed(() => queryKeys.formRecords(modelArea, undefined)),
  queryFn: () => formModelApi.records(modelForm.value!, undefined),
  enabled: computed(() => wanted.value !== undefined && modelForm.value !== undefined),
  retry: false,
})

function opened(values: RecordValues): OpenedRecord {
  const id = values.id as number
  const guid = typeof values.guid === 'string' ? values.guid : undefined

  return {
    id,
    guid,
    name: modelForm.value ? recordName(modelForm.value, values, id) : `#${id}`,
    values,
  }
}

function addressSteps(): StoryStep[] {
  const steps: StoryStep[] = []

  for (const level of levels.value) {
    if (level.record) {
      steps.push({ area: level.area, id: level.record.id })
    } else if (level.initialId !== undefined) {
      return [...steps, { area: level.area, id: level.initialId }, ...pending.value]
    }
  }

  return steps
}

function publish(): void {
  emit(
    'path',
    encodeAddress({
      modelId: model.value?.id,
      operate: operate.value,
      steps: addressSteps(),
      view: recordView.value,
      keyField: keyField.value,
    }),
  )
}

function approvalFacts(form: FormModel | undefined, id: number): StoryFact[] {
  const kind = form?.approval?.kind
  const status = kind === undefined ? undefined : statuses.value.get(approvalKey(kind, id))

  if (!status) return []

  const state = stateOf(status)

  return [{ text: approvalState.label(state), tone: approvalState.tone(state) }]
}

function operateTitle(which: Operate): string {
  if (which === 'holds') return t('models.holds.title')
  if (which === 'governance') return t('models.governance.title')
  if (which === 'approvals') return t('models.approvals.title')
  if (which === 'archive-keys') return t('archiveKeys.title')

  if (which === 'test-request') return t('models.testRequest.title')

  return which === 'sample'
    ? t('models.sample.title')
    : which === 'integrity'
      ? t('models.integrity.title')
      : t('models.analytics.title')
}

function recordBeatId(level: Level): string {
  return `${level.key}#record`
}

function viewBeatId(level: Level): string {
  return `${recordBeatId(level)}~processes`
}

const viewedLevel = computed(() => levels.value.at(-1))

function openProcesses(): void {
  guarded(() => {
    recordView.value = 'processes'
    publish()
  })
}

function newBeatId(level: Level): string {
  return `${level.key}#new`
}

function levelOfBeat(id: string): { index: number; part: 'list' | 'record' | 'new' } | undefined {
  const index = levels.value.findIndex(
    (level) => level.key === id || recordBeatId(level) === id || newBeatId(level) === id,
  )
  const level = levels.value[index]

  if (!level) return undefined

  return {
    index,
    part: recordBeatId(level) === id ? 'record' : newBeatId(level) === id ? 'new' : 'list',
  }
}

function levelIndex(id: string): number {
  return levelOfBeat(id)?.index ?? -1
}

function isRecordBeat(id: string): boolean {
  return levelOfBeat(id)?.part === 'record'
}

function isNewBeat(id: string): boolean {
  return levelOfBeat(id)?.part === 'new'
}

const pendingRows = useQuery({
  queryKey: computed(() => queryKeys.integrityPending(model.value?.id ?? 0)),
  queryFn: () => integrityApi.pending(model.value!.id),
  enabled: computed(() => model.value !== undefined),
  retry: false,
  staleTime: 30_000,
})

const listFacts = useListFacts(levels, modelOf, (level) => {
  const kind = modelOf(level.area)?.approval?.kind

  return kind === undefined
    ? undefined
    : awaitingInList(pendingRows.data.value ?? [], kind, level.parentValue)
})

function awaitingFacts(count: number | undefined): StoryFact[] {
  return count === undefined || count === 0
    ? []
    : [{ text: labels.value.awaiting(count), tone: 'warning' }]
}

function recordAwaitingFacts(form: FormModel | undefined, id: number): StoryFact[] {
  const kind = form?.approval?.kind

  return kind === undefined
    ? []
    : awaitingFacts(awaitingValuesOf(pendingRows.data.value ?? [], kind, id))
}

const awaitingKinds = computed(() => awaitingByKind(pendingRows.data.value ?? []))
const holdsAwaiting = computed(() => awaitingKinds.value.get(holdDecisionKind))
const analyticsAwaiting = computed(() => awaitingKinds.value.get(analyticsInstanceKind))

function operateAwaiting(which: Operate): number | undefined {
  if (which === 'holds') return holdsAwaiting.value

  return which === 'analytics' ? analyticsAwaiting.value : undefined
}

const keyFieldRecord = useQuery({
  queryKey: computed(() => archiveKeyRecordKey(keyField.value ?? '')),
  queryFn: () => archiveKeysApi.get(keyField.value ?? ''),
  enabled: false,
  retry: false,
})

function operateBeats(which: Operate): Beat[] {
  const list: Beat[] = [
    {
      id: `operate-${which}`,
      title: operateTitle(which),
      name: which === 'analytics' ? analytics.value?.instance.name : undefined,
      facts: awaitingFacts(operateAwaiting(which)),
    },
  ]

  if (which === 'analytics' && analytics.value) {
    list.push({
      id: 'operate-analytics#model',
      title: analytics.value.model.name ?? '',
      facts: [],
    })
  }

  if (which === 'archive-keys' && keyField.value) {
    const loaded = keyFieldRecord.data.value

    list.push({
      id: 'operate-archive-keys#field',
      title: t('archiveKeys.field.title'),
      name: loaded?.key,
      facts: loaded
        ? [{ text: t(statusLabelKey(loaded.statusId)), tone: statusTone(loaded.statusId) }]
        : [],
    })
  }

  return list
}

const builtBeats = computed<Beat[]>(() => {
  if (creating.value) {
    return [
      { id: 'models', title: t('models.title'), name: t('models.newTitle'), facts: [] },
      { id: 'create', title: t('models.newTitle'), facts: [] },
    ]
  }

  const current = model.value

  if (!current) return [{ id: 'models', title: t('models.title'), facts: [] }]

  const list: Beat[] = [
    { id: 'models', title: t('models.title'), facts: [] },
    {
      id: 'model',
      title: t('models.modelBeat'),
      name: current.name,
      facts: [
        ...recordFacts(modelForm.value, current.values, labels.value),
        ...approvalFacts(modelForm.value, current.id),
        ...awaitingFacts(awaiting.value.get(current.id)),
      ],
    },
  ]

  for (const level of levels.value) {
    const form = modelOf(level.area)

    if (level.record) {
      list.push({
        id: recordBeatId(level),
        title: level.label,
        name: level.record.name,
        facts: [
          ...recordFacts(form, level.record.values, labels.value),
          ...approvalFacts(form, level.record.id),
          ...recordAwaitingFacts(form, level.record.id),
        ],
      })
    } else if (level.startNew) {
      list.push({ id: newBeatId(level), title: level.label, name: t('story.newName'), facts: [] })
    } else {
      list.push({ id: level.key, title: level.label, facts: listFacts(level) })
    }
  }

  const last = levels.value.at(-1)

  if (operate.value) {
    list.push(...operateBeats(operate.value))
  } else if (recordView.value && last?.record && last.area === 'CaseWorkflow') {
    list.push({
      id: viewBeatId(last),
      title: t('caseWorkflow.processes'),
      name: undefined,
      facts: [],
    })
  }

  return list
})

const beats = computed<Beat[]>(() =>
  builtBeats.value.map((beat, index, all) =>
    index === all.length - 1 && dirty.value ? { ...beat, unsaved: true } : beat,
  ),
)

const leavingFrom = computed(() => {
  const current = beats.value[beats.value.length - 1]

  return current ? whereOf(current) : ''
})

onMounted(() => {
  const address = decodeAddress(props.path)

  wanted.value = address.modelId
  wantedOperate.value = address.operate
  keyField.value = address.keyField
  recordView.value = address.view
  pending.value = address.steps
})

function levelFor(child: FormChild, startNew: boolean, initialId?: number): Level {
  const parent = child.parentField === 'guid' ? model.value?.guid : model.value?.id

  return newLevel(child.area, child.label, {
    parentValue: parent,
    listRoute: child.listRoute,
    initialId,
    startNew,
  })
}

function settleDeepLink(): void {
  const values = lookup.data.value?.find((row) => row.id === wanted.value)

  wanted.value = undefined

  if (!values) return

  model.value = opened(values)

  if (wantedOperate.value) {
    operate.value = wantedOperate.value
    return
  }

  const next = pending.value[0]
  const child = next && modelForm.value?.children.find((candidate) => candidate.area === next.area)

  if (child && next) {
    pending.value = pending.value.slice(1)
    levels.value = [levelFor(child, next.startNew === true, next.id)]
  }
}

watch(
  () => wanted.value !== undefined && lookup.isSuccess.value,
  (ready) => {
    if (!ready) return

    settleDeepLink()
    publish()
  },
)

function guarded(action: () => void): void {
  if (!dirty.value && !childDirty.value) {
    action()
    return
  }

  leaving.value = action
}

function keepEditing(): void {
  leaving.value = undefined
}

function discard(): void {
  const action = leaving.value

  leaving.value = undefined
  dirty.value = false
  action?.()
}

function settleReopen(id: string): void {
  if (id.endsWith('~processes')) return

  recordView.value = undefined

  if (id === 'models') {
    if (!creating.value) {
      model.value = undefined
      operate.value = undefined
      analytics.value = undefined
      keyField.value = undefined
      levels.value = []
    }

    creating.value = false
  } else if (id === 'model') {
    keyField.value = undefined
    operate.value = undefined
    analytics.value = undefined
    levels.value = []
  } else if (id === 'operate-analytics') {
    analytics.value = undefined
  } else if (id === 'operate-archive-keys') {
    keyField.value = undefined
  } else {
    const found = levelOfBeat(id)

    if (found) {
      operate.value = undefined
      analytics.value = undefined
      levels.value = levels.value.slice(0, found.index + 1)
    }
  }

  publish()
}

function reopen(index: number): void {
  const id = beats.value[index]?.id

  if (id === undefined) return

  if (index < beats.value.length - 1) guarded(() => settleReopen(id))
  else settleReopen(id)
}

function openKeyField(guid: string): void {
  keyField.value = guid
  publish()
}

function goOperate(which: Operate): void {
  guarded(() => {
    governanceFocus.value = undefined
    keyField.value = undefined
    levels.value = []
    operate.value = which
    publish()
  })
}

function openGovernance(guid: string | undefined): void {
  guarded(() => {
    governanceFocus.value = guid
    analytics.value = undefined
    operate.value = 'governance'
    publish()
  })
}

function openAnalytics(trained: TrainedModel, instance: InstanceRow): void {
  analytics.value = { model: trained, instance }
}

function chooseModel(values: RecordValues): void {
  keyField.value = undefined
  recordView.value = undefined
  model.value = opened(values)
  operate.value = undefined
  analytics.value = undefined
  levels.value = []

  const next = pending.value[0]
  const child = next && modelForm.value?.children.find((candidate) => candidate.area === next.area)

  pending.value = child ? pending.value.slice(1) : []

  if (child && next) levels.value = [levelFor(child, next.startNew === true, next.id)]

  publish()
}

function glimpse(steps: StoryStep[]): void {
  pending.value = steps
}

function backToModels(): void {
  guarded(() => {
    keyField.value = undefined
    recordView.value = undefined
    model.value = undefined
    operate.value = undefined
    analytics.value = undefined
    levels.value = []
    publish()
  })
}

function fromHub(child: FormChild, startNew: boolean): void {
  guarded(() => {
    keyField.value = undefined
    recordView.value = undefined
    levels.value = [levelFor(child, startNew)]
    publish()
  })
}

function descend(index: number, child: FormChild, startNew: boolean, initialId?: number): void {
  const parent = levels.value[index]
  const form = parent && modelOf(parent.area)

  if (!parent?.record || !form) return

  recordView.value = undefined
  levels.value = [
    ...levels.value.slice(0, index + 1),
    newLevel(child.area, child.label, {
      parentValue: parentValueOf(child, form, parent.record),
      listRoute: child.listRoute,
      initialId,
      startNew,
    }),
  ]
  publish()
}

function fromRecord(index: number, child: FormChild, startNew: boolean, initialId?: number): void {
  guarded(() => descend(index, child, startNew, initialId))
}

function levelOpened(index: number, record: OpenedRecord): void {
  const current = levels.value[index]

  if (!current) return

  const same = current.record?.id === record.id

  levels.value = [
    ...levels.value.slice(0, index),
    { ...current, record, startNew: false },
    ...(same ? levels.value.slice(index + 1) : []),
  ]

  const next = pending.value[0]
  const child =
    next && modelOf(current.area)?.children.find((candidate) => candidate.area === next.area)

  if (child && next && levels.value.length === index + 1) {
    pending.value = pending.value.slice(1)
    descend(index, child, next.startNew === true, next.id)
    return
  }

  publish()
}

function levelClosed(index: number): void {
  const current = levels.value[index]

  if (!current?.record) return

  recordView.value = undefined
  levels.value = [
    ...levels.value.slice(0, index),
    { ...current, record: undefined, initialId: undefined },
  ]
  publish()
}

function startLevelNew(index: number): void {
  const current = levels.value[index]

  if (!current || current.record) return

  levels.value = [
    ...levels.value.slice(0, index),
    { ...current, startNew: true, initialId: undefined },
  ]
  publish()
}

function cancelLevelNew(index: number): void {
  guarded(() => {
    const current = levels.value[index]

    if (!current) return

    levels.value = [
      ...levels.value.slice(0, index),
      { ...current, startNew: false, record: undefined, initialId: undefined },
    ]
    publish()
  })
}

function backFromLevel(index: number): void {
  guarded(() => levelClosed(index))
}

function modelOpened(record: OpenedRecord): void {
  if (model.value?.id === record.id) model.value = record
}

function cancelCreate(): void {
  guarded(() => {
    creating.value = false
  })
}

function createdOpened(record: OpenedRecord): void {
  keyField.value = undefined
  recordView.value = undefined
  model.value = record
  creating.value = false
  operate.value = undefined
  levels.value = []
  publish()
}
</script>

<template>
  <StorySpine :beats="beats" @reopen="reopen">
    <template #default="{ beat, index }">
      <ModelsTable
        v-if="beat.id === 'models'"
        key="models"
        @glimpse="glimpse"
        @open="chooseModel"
        @create="creating = true"
      />

      <NewRecordBeat
        v-else-if="beat.id === 'create'"
        key="create"
        :area="modelArea"
        :back-label="t('models.title')"
        @opened="createdOpened"
        @back="cancelCreate"
        @dirty="(value) => (dirty = value)"
      />

      <RecordBeat
        v-else-if="beat.id === 'model' && model"
        key="model"
        :record="model"
        :model="modelForm"
        :models="models"
        :model-id="model.id"
        root
        :back-label="t('models.title')"
        @child="fromHub"
        @back="backToModels"
        @opened="modelOpened"
        @dirty="(value) => (dirty = value)"
      >
        <template #operate>
          <ModelOperateCards
            :model-id="model.id"
            :can-sample="canSample"
            :can-integrity="canIntegrity"
            :can-analytics="canAnalytics"
            :can-holds="canHolds"
            :can-govern="canGovern"
            :can-approvals="canApprovals"
            :can-test-request="canTestRequest"
            :model-guid="model.guid ?? undefined"
            :landlord="me.data.value?.landlord === true"
            :holds-awaiting="holdsAwaiting"
            @operate="goOperate"
            @archive-keys="goOperate('archive-keys')"
          />
        </template>
        <template #extra>
          <ModelOperateCards
            :model-id="model.id"
            :can-sample="canSample"
            :can-integrity="canIntegrity"
            :can-analytics="canAnalytics"
            pipeline
            :analytics-awaiting="analyticsAwaiting"
            @operate="goOperate"
          />
        </template>
      </RecordBeat>

      <ModelSample
        v-else-if="beat.id === 'operate-sample' && model"
        key="sample"
        :model-guid="model.guid ?? null"
        :allowed="canSample"
      />

      <ModelTestRequest
        v-else-if="beat.id === 'operate-test-request' && model && canTestRequest"
        key="test-request"
        :model-id="model.id"
      />

      <HeldPayments
        v-else-if="beat.id === 'operate-holds' && model && canHolds"
        key="holds"
        :model-id="model.id"
      />

      <ModelGovernancePanel
        v-else-if="beat.id === 'operate-governance' && model && canGovern"
        key="governance"
        :model-guid="model.guid ?? ''"
        :focus="governanceFocus"
        @dirty="(value) => (dirty = value)"
      />

      <ModelApprovalRequirements
        v-else-if="beat.id === 'operate-approvals' && model && modelForm && canApprovals"
        key="approvals"
        :model-id="model.id"
        :form="modelForm"
        @dirty="(value) => (dirty = value)"
      />

      <IntegrityPanel
        v-else-if="beat.id === 'operate-integrity' && model"
        key="integrity"
        :model-id="model.id"
        :model-guid="model.guid ?? ''"
        :can-synchronise="canSynchronise"
      />

      <ApiAlert
        v-else-if="beat.id.startsWith('operate-archive-keys') && me.data.value?.landlord !== true"
        key="archive-keys-denied"
        kind="denied"
        data-testid="archive-keys-denied"
      >
        {{ t('archiveKeys.denied') }}
      </ApiAlert>

      <ArchiveKeyRecord
        v-else-if="beat.id === 'operate-archive-keys#field' && keyField"
        :key="`archive-key-${keyField}`"
        :guid="keyField"
      />

      <ArchiveKeysList
        v-else-if="beat.id === 'operate-archive-keys' && model"
        key="archive-keys"
        :model-guid="model.guid ?? ''"
        @open="openKeyField"
      />

      <AskJoobyAnalyticsInstances
        v-else-if="beat.id === 'operate-analytics' && model"
        key="analytics"
        :model-id="model.id"
        :can-set-active="canSetActive"
        :can-delete="canDeleteAnalytics"
        :can-delete-allocated="canDeleteAnalytics && canSetActive"
        @open="openAnalytics"
      />

      <div
        v-else-if="beat.id === 'operate-analytics#model' && analytics"
        key="analytics-model"
        class="flex min-w-0 flex-col gap-2"
      >
        <button
          v-if="canGovern && analytics.model.guid"
          key="governance"
          type="button"
          class="btn btn-sm self-end"
          data-testid="trained-model-governance"
          @click="openGovernance(analytics.model.guid ?? undefined)"
        >
          {{ t('governance.panel') }}
        </button>
        <AskJoobyAnalyticsModelCanvas
          :model-id="analytics.model.id"
          :instance-name="analytics.instance.name"
        />
      </div>

      <WorkflowProcessOverview
        v-else-if="beat.id.endsWith('~processes') && viewedLevel?.record"
        :key="beat.id"
        :guid="viewedLevel.record.guid ?? ''"
      />

      <CrudPanel
        v-else-if="levelIndex(beat.id) >= 0 && !isRecordBeat(beat.id) && !isNewBeat(beat.id)"
        :key="`list-${beat.id}`"
        :area="levels[levelIndex(beat.id)]!.area"
        :parent-id="levels[levelIndex(beat.id)]!.parentValue"
        :list-route="levels[levelIndex(beat.id)]!.listRoute"
        :initial-id="levels[levelIndex(beat.id)]!.initialId"
        :back-label="index > 0 ? whereOf(beats[index - 1]!) : undefined"
        :pending="pendingRows.data.value"
        external-new
        @back="reopen(index - 1)"
        @opened="(record) => levelOpened(levelIndex(beat.id), record)"
        @glimpse="glimpse"
        @closed="levelClosed(levelIndex(beat.id))"
        @create="startLevelNew(levelIndex(beat.id))"
        @dirty="(value) => (dirty = value)"
      />

      <NewRecordBeat
        v-else-if="levelIndex(beat.id) >= 0 && isNewBeat(beat.id)"
        :key="`new-${beat.id}`"
        :area="levels[levelIndex(beat.id)]!.area"
        :back-label="levels[levelIndex(beat.id)]!.label"
        :parent-id="levels[levelIndex(beat.id)]!.parentValue"
        :list-route="levels[levelIndex(beat.id)]!.listRoute"
        @opened="(record) => levelOpened(levelIndex(beat.id), record)"
        @back="cancelLevelNew(levelIndex(beat.id))"
        @dirty="(value) => (dirty = value)"
      />

      <div
        v-else-if="levelIndex(beat.id) >= 0 && model && levels[levelIndex(beat.id)]!.record"
        :key="`record-${beat.id}`"
        class="flex min-w-0 flex-col gap-2"
      >
        <button
          v-if="canGovern && governedAreas.includes(levels[levelIndex(beat.id)]!.area)"
          key="governance"
          type="button"
          class="btn btn-sm self-end"
          data-testid="record-governance"
          @click="openGovernance(levels[levelIndex(beat.id)]!.record!.guid)"
        >
          {{ t('governance.panel') }}
        </button>
        <RecordBeat
          :record="levels[levelIndex(beat.id)]!.record!"
          :model="modelOf(levels[levelIndex(beat.id)]!.area)"
          :models="models"
          :model-id="model.id"
          :root="false"
          :back-label="levels[levelIndex(beat.id)]!.label"
          :parent-id="levels[levelIndex(beat.id)]!.parentValue"
          :list-route="levels[levelIndex(beat.id)]!.listRoute"
          @child="(child, startNew) => fromRecord(levelIndex(beat.id), child, startNew)"
          @back="backFromLevel(levelIndex(beat.id))"
          @opened="(record) => levelOpened(levelIndex(beat.id), record)"
          @dirty="(value) => (dirty = value)"
          @processes="openProcesses"
        />
      </div>
    </template>
  </StorySpine>

  <ConfirmDialog
    id="story-discard"
    :open="leaving !== undefined"
    :title="t('story.discard.title')"
    :body="t('story.discard.body', { where: leavingFrom })"
    :confirm-label="t('story.discard.confirm')"
    :cancel-label="t('story.discard.cancel')"
    @confirm="discard"
    @cancel="keepEditing"
  />
</template>
