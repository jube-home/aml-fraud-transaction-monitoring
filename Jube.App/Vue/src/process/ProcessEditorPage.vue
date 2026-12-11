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
import { computed, nextTick, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import {
  Download,
  FilePenLine,
  FilePlus,
  FlaskConical,
  Redo2,
  Save,
  ShieldAlert,
  StickyNote,
  Undo2,
  X,
} from 'lucide-vue-next'
import { queryKeys } from '../api/queryKeys'
import { hasPermission, meQueryOptions } from '../auth/me'
import DiagramZoom from '../components/DiagramZoom.vue'
import FieldHelp from '../components/FieldHelp.vue'
import PanelCard from '../components/PanelCard.vue'
import { useDirtyGuard } from '../composables/useDirtyGuard'
import { useDiscardAsk } from '../composables/useDiscardAsk'
import { permissionApi } from '../permissions/api'
import { useToasts } from '../stores/toasts'
import { definitionLabel } from './definitionName'
import { downloadText } from './download'
import ElementPropertiesPanel from './editor/ElementPropertiesPanel.vue'
import TryItPanel from './editor/TryItPanel.vue'
import type { TryItSaved, TryItTarget } from './editor/tryItApi'
import {
  blankDiagram,
  guardKeyPattern,
  keyFromName,
  keyPattern,
  namePattern,
  placeholderKey,
} from './editor/blankDiagram'
import {
  lintElements,
  mapFindings,
  orderFindings,
  processElementOf,
  type EditorFinding,
} from './editor/findings'
import { paletteTitleKeys } from './editor/paletteModule'
import { caseType, processTypes } from './editor/processType'
import {
  writeProcessProps,
  writeProcessProperties,
  readProcessProperties,
  readName,
  processBoOf,
} from './editor/moddleAccess'
import { hasTemplateDelimiter } from './editor/delimiters'
import {
  parseVariables,
  serialiseVariables,
  undeclaredVariableIn,
  variablesProperty,
} from './editor/processVariables'
import { useBpmnModeler } from './editor/useBpmnModeler'
import { useNotesOverlay } from './editor/useNotesOverlay'
import { toolApi, toolsKey, triggerAddPermission } from './toolApi'
import {
  authorPermission,
  processApi,
  processKey,
  processCaseFormsKey,
  processListKey,
  processVersionKey,
  statusApproved,
  statusClass,
  type ProcessVersion,
} from './processApi'

const props = defineProps<{ hostedVersionId?: number }>()

const emit = defineEmits<{
  saved: [definitionId: number, versionId: number]
  close: []
  hold: [holding: boolean]
}>()

defineSlots<{ footer?(): unknown; after?(): unknown }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()
const me = useQuery(meQueryOptions)

const allowed = computed(() => hasPermission(me.data.value, authorPermission))

const versionId = computed(() => props.hostedVersionId ?? null)

const editing = computed(() => versionId.value !== null)

const version = useQuery({
  queryKey: computed(() => processVersionKey(versionId.value ?? 0)),
  queryFn: () => processApi.version(versionId.value!),
  enabled: computed(() => allowed.value && editing.value),
  retry: false,
})

const definitions = useQuery({
  queryKey: processListKey,
  queryFn: () => processApi.list(),
  enabled: allowed,
  staleTime: 10_000,
  retry: false,
})

const roleQuery = useQuery({
  queryKey: queryKeys.permissionRoles(),
  queryFn: () => permissionApi.roles(),
  enabled: allowed,
  staleTime: 60_000,
  retry: false,
})

const formQuery = useQuery({
  queryKey: processCaseFormsKey,
  queryFn: () => processApi.caseForms(),
  enabled: allowed,
  staleTime: 60_000,
  retry: false,
})

const toolQuery = useQuery({
  queryKey: toolsKey,
  queryFn: () => toolApi.list(),
  enabled: allowed,
  staleTime: 60_000,
  retry: false,
})

const tools = computed(() => (Array.isArray(toolQuery.data.value) ? toolQuery.data.value : []))
const canAddTriggers = computed(() => hasPermission(me.data.value, triggerAddPermission))

const caseForms = computed(() => (Array.isArray(formQuery.data.value) ? formQuery.data.value : []))

const roles = computed(() =>
  (Array.isArray(roleQuery.data.value) ? roleQuery.data.value : [])
    .filter((role) => role.active)
    .map((role) => role.name),
)

const catalogue = computed(() =>
  Array.isArray(definitions.data.value) ? definitions.data.value : [],
)

const processes = computed(() =>
  catalogue.value
    .filter((definition) => definition.kind === 1 && definition.approvedVersionNumber !== null)
    .map((definition) => ({
      key: definition.definitionKey,
      name: definitionLabel(definition.name, definition.definitionKey),
    })),
)

const decisions = computed(() =>
  catalogue.value
    .filter((definition) => definition.kind === 2 && definition.approvedVersionNumber !== null)
    .map((definition) => ({
      key: definition.definitionKey,
      name: definitionLabel(definition.name, definition.definitionKey),
    })),
)

const chosenType = ref<number | null>(null)

const storedType = computed(() => {
  const key = version.data.value?.definitionKey

  return (
    catalogue.value.find((definition) => definition.kind === 1 && definition.definitionKey === key)
      ?.processTypeId ?? null
  )
})

const typeKnown = computed(
  () => !editing.value || (version.data.value !== undefined && definitions.isSuccess.value),
)

const processType = computed(() =>
  editing.value ? (storedType.value ?? chosenType.value) : (chosenType.value ?? caseType),
)

const typeChoosable = computed(() => typeKnown.value && storedType.value === null)

const container = ref<HTMLElement | null>(null)

function titles(): Record<string, string> {
  return Object.fromEntries(paletteTitleKeys.map((key) => [key, t(`editor.palette.${key}`)]))
}

const handle = useBpmnModeler(container, titles)
const showNotes = ref(false)
const tryOpen = ref(false)

useNotesOverlay(handle, showNotes)

const name = ref('')
const key = ref('')
const keyTouched = ref(false)
const guardFindings = ref<EditorFinding[]>([])
const held = ref<ProcessVersion | null>(null)
const cleanRevision = ref<number | null>(null)
const dirty = computed(() => handle.revision.value !== cleanRevision.value)
const started = ref(false)
const discard = useDiscardAsk()
const unsaved = computed(() => {
  if (cleanRevision.value !== null && !dirty.value) return false
  if (editing.value) return cleanRevision.value !== null && handle.canUndo.value

  return name.value.trim() !== '' || key.value !== '' || handle.canUndo.value
})

useDirtyGuard(unsaved, () => t('crud.leave'))

const notBpmn = computed(
  () => editing.value && version.data.value !== undefined && version.data.value.kind !== 1,
)
const sourceReady = computed(
  () => !editing.value || (version.data.value !== undefined && !notBpmn.value),
)

async function start(): Promise<void> {
  const loaded = await handle.load(
    editing.value ? (version.data.value?.content ?? '') : blankDiagram(placeholderKey, ''),
  )

  if (!loaded || !editing.value) return

  cleanRevision.value = handle.revision.value

  const loadedVersion = version.data.value!

  key.value = loadedVersion.definitionKey
  keyTouched.value = true

  const root = handle.root.value
  const process = root === null ? undefined : processBoOf(root)

  name.value =
    catalogue.value.find((definition) => definition.definitionKey === loadedVersion.definitionKey)
      ?.name ?? (typeof process?.name === 'string' ? process.name : loadedVersion.definitionKey)
}

watch(
  () => [allowed.value, container.value, sourceReady.value] as const,
  ([isAllowed, element, ready]) => {
    if (isAllowed && element !== null && ready && !started.value) {
      started.value = true
      void nextTick(start)
    }
  },
  { immediate: true, flush: 'post' },
)

watch(
  () => catalogue.value,
  (list) => {
    if (!editing.value || version.data.value === undefined || !started.value) return

    const match = list.find(
      (definition) => definition.definitionKey === version.data.value!.definitionKey,
    )

    if (match !== undefined && name.value === match.definitionKey) name.value = match.name
  },
)

const nameValid = computed(() => namePattern.test(name.value.trim()))
const keyValid = computed(() => (editing.value ? guardKeyPattern : keyPattern).test(key.value))

const keyTaken = computed(
  () =>
    !editing.value &&
    key.value !== '' &&
    held.value?.definitionKey !== key.value &&
    catalogue.value.some(
      (definition) => definition.kind === 1 && definition.definitionKey === key.value,
    ),
)

const ready = computed(
  () => handle.modeler.value !== null && !handle.loading.value && !handle.failed.value,
)

const canSave = computed(() => ready.value && nameValid.value && keyValid.value && !keyTaken.value)

function commitName(): void {
  const services = handle.services()
  const root = handle.root.value

  if (services === null || root === null) return

  if (!editing.value && !keyTouched.value) {
    key.value = keyFromName(name.value)
    commitKey()
  }

  if (nameValid.value) writeProcessProps(services, root, { name: name.value.trim() })
}

function commitKey(): void {
  const services = handle.services()
  const root = handle.root.value

  if (services === null || root === null || !keyValid.value) return

  writeProcessProps(services, root, { id: key.value })
}

const current = computed(() => handle.selected.value ?? handle.root.value)
const panelServices = computed(() => (handle.modeler.value === null ? null : handle.services()))

const localFindings = computed(() => {
  void handle.revision.value

  const root = handle.root.value

  if (root === null) return []

  const process = processElementOf(root)
  const rest = handle.elements.value.filter(
    (element) => element.businessObject.$type !== 'bpmn:Process',
  )

  return orderFindings(lintElements(process === null ? rest : [process, ...rest]))
})

async function uploadDraft() {
  const xml = await handle.exportXml()

  if (xml === null) return null

  if (hasTemplateDelimiter(xml))
    return {
      accepted: false,
      version: null,
      findings: [
        {
          code: 'DelimiterNotAllowed',
          message: t('editor.lint.DelimiterInDocument'),
          line: null,
          column: null,
        },
      ],
    }

  return processApi.upload(
    1,
    name.value.trim(),
    xml,
    typeChoosable.value ? processType.value : null,
  )
}

async function saveForTryIt(): Promise<TryItSaved | null> {
  emit('hold', true)

  const revision = handle.revision.value
  const result = await uploadDraft()

  if (result === null) {
    toasts.info(t('editor.exportFailed'))

    return null
  }

  guardFindings.value = orderFindings(mapFindings(result.findings, handle.exists))

  if (!result.accepted || result.version === null)
    return { versionId: null, findings: result.findings }

  held.value = result.version
  cleanRevision.value = revision

  return { versionId: result.version.id, findings: result.findings }
}

function release(): void {
  if (held.value !== null) void client.invalidateQueries({ queryKey: processKey })

  emit('hold', false)
}

watch(tryOpen, (open) => {
  if (!open && (held.value === null || !dirty.value)) release()
})

async function closeEditor(): Promise<void> {
  if (unsaved.value) {
    if (!(await discard())) return

    cleanRevision.value = handle.revision.value
  }

  release()
  emit('close')
}

const tryTarget = computed<TryItTarget>(() => {
  const target = held.value?.id ?? versionId.value

  return {
    versionId: target,
    dirty: dirty.value,
    blocked: canSave.value ? null : t('editor.tryIt.saveBlocked'),
    save: saveForTryIt,
  }
})

const save = useMutation({
  mutationFn: async () => {
    if (held.value !== null && !dirty.value)
      return { accepted: true, version: held.value, findings: [] }

    return uploadDraft()
  },
  onSuccess: (result) => {
    if (result === null) {
      toasts.info(t('editor.exportFailed'))

      return
    }

    guardFindings.value = orderFindings(mapFindings(result.findings, handle.exists))

    if (!result.accepted || result.version === null) return

    held.value = null
    cleanRevision.value = handle.revision.value
    emit('hold', false)
    void client.invalidateQueries({ queryKey: processKey })

    const warnings = result.findings.filter((finding) => finding.isWarning === true).length

    toasts.success(
      warnings === 0
        ? t('editor.saved', { version: result.version.versionNumber })
        : t('editor.savedWithWarnings', { version: result.version.versionNumber, count: warnings }),
    )

    emit('saved', result.version.processDefinitionId, result.version.id)
  },
  onError: (error) => toasts.apiError(error),
})

async function download(): Promise<void> {
  const xml = await handle.exportXml()

  if (xml === null) {
    toasts.info(t('editor.exportFailed'))

    return
  }

  downloadText(`${keyValid.value ? key.value : placeholderKey}.bpmn`, xml)
}

function findingText(finding: EditorFinding): string {
  return finding.message ?? t(`editor.lint.${finding.code}`, finding.params)
}

function declare(finding: EditorFinding): void {
  const services = handle.services()
  const root = handle.root.value
  const name = undeclaredVariableIn(finding.message ?? '')

  if (services === null || root === null || name === null) return

  const declared = parseVariables(readProcessProperties(root)[variablesProperty])

  writeProcessProperties(services, root, {
    [variablesProperty]: serialiseVariables([...new Set([...declared, name])]),
  })
  guardFindings.value = guardFindings.value.filter((other) => other.id !== finding.id)
}

function show(finding: EditorFinding): void {
  if (finding.elementId !== null) handle.focus(finding.elementId)
}

const startFrom = ref('')
const starting = ref(false)

async function chooseStart(): Promise<void> {
  if (editing.value || starting.value) return

  starting.value = true

  try {
    let xml = blankDiagram(placeholderKey, '')

    if (startFrom.value !== '') {
      const definition = catalogue.value.find((item) => item.definitionKey === startFrom.value)
      const versions = definition === undefined ? [] : await processApi.versions(definition.id)
      const approved = versions
        .filter((item) => item.status === statusApproved)
        .sort((a, b) => b.versionNumber - a.versionNumber)[0]
      const full = approved === undefined ? undefined : await processApi.version(approved.id)

      if (full?.content === null || full?.content === undefined) {
        toasts.info(t('editor.startFromFailed'))
        startFrom.value = ''

        return
      }

      xml = full.content
    }

    if (!(await handle.load(xml))) return

    const services = handle.services()
    const root = handle.root.value

    if (services === null || root === null) return

    writeProcessProps(services, root, {
      id: keyValid.value ? key.value : placeholderKey,
      name: name.value.trim() === '' ? '' : name.value.trim(),
    })
  } catch {
    toasts.info(t('editor.startFromFailed'))
    startFrom.value = ''
  } finally {
    starting.value = false
  }
}

const versionLabel = computed(() =>
  version.data.value === undefined
    ? ''
    : t('editor.stateVersion', { version: version.data.value.versionNumber }),
)

const heading = computed(() => (editing.value ? t('editor.titleEdit') : t('editor.titleNew')))
const rootName = computed(() => (handle.root.value === null ? '' : readName(handle.root.value)))
</script>

<template>
  <section
    class="card card-border min-w-0 border-base-300 bg-base-100"
    data-testid="adminProcessEditor-page"
  >
    <header
      key="record-header"
      class="flex flex-wrap items-center gap-3 rounded-t-box border-b-2 border-b-accent bg-primary px-5 py-3 text-primary-content"
    >
      <FilePenLine v-if="editing" key="edit" class="size-5" aria-hidden="true" />
      <FilePlus v-else key="new" class="size-5" aria-hidden="true" />
      <h3 class="text-base font-semibold">{{ editing ? rootName : heading }}</h3>
      <span v-if="editing && version.data.value !== undefined" class="badge badge-sm font-mono">{{
        versionLabel
      }}</span>
      <span
        v-if="editing && version.data.value !== undefined"
        class="badge badge-sm whitespace-nowrap"
        :class="statusClass(version.data.value.status)"
        data-testid="editor-state"
      >
        {{ t(`process.statuses.${version.data.value.status}`) }}
      </span>
      <span
        v-else-if="!editing"
        class="badge badge-accent badge-sm whitespace-nowrap"
        data-testid="editor-state"
      >
        {{ t('editor.stateNew') }}
      </span>
      <span
        v-if="editing && storedType !== null"
        class="badge badge-sm whitespace-nowrap"
        data-testid="editor-type-fact"
      >
        {{ t(`process.types.${storedType}`) }}
      </span>
      <FieldHelp :label="heading" :text="t('editor.hint')" />
    </header>

    <div class="flex min-w-0 flex-col gap-3 p-5">
      <div
        v-if="me.isSuccess.value && !allowed"
        key="denied"
        role="alert"
        class="alert alert-error"
        data-testid="editor-denied"
      >
        <ShieldAlert class="size-5" aria-hidden="true" />
        <span>{{ t('editor.denied') }}</span>
      </div>

      <div
        v-else-if="me.isPending.value"
        key="checking"
        class="flex flex-col gap-3"
        role="status"
        data-testid="editor-checking"
      >
        <span class="sr-only">{{ t('crud.loading') }}</span>
        <div class="skeleton h-10 w-full"></div>
        <div class="skeleton h-80 w-full"></div>
      </div>

      <template v-else-if="allowed">
        <p
          v-if="notBpmn"
          role="alert"
          class="alert alert-warning text-sm"
          data-testid="editor-not-bpmn"
        >
          {{ t('editor.notBpmn') }}
        </p>
        <p
          v-if="version.isError.value"
          role="alert"
          class="alert alert-error text-sm"
          data-testid="editor-load-failed"
        >
          {{ t('editor.loadFailed') }}
        </p>
        <p
          v-if="handle.failed.value"
          role="alert"
          class="alert alert-error text-sm"
          data-testid="editor-draw-failed"
        >
          {{ t('editor.drawFailed') }}
        </p>

        <PanelCard :step="1" :title="t('editor.processName')" compact data-testid="editor-identity">
          <div class="flex flex-wrap items-end gap-3">
            <label class="flex flex-col gap-1">
              <span class="label text-xs">{{ t('editor.processName') }}</span>
              <input
                v-model="name"
                type="text"
                maxlength="100"
                class="input input-sm w-72"
                :readonly="editing"
                :aria-invalid="name !== '' && !nameValid"
                data-testid="editor-name"
                @change="commitName"
              />
            </label>
            <label class="flex flex-col gap-1">
              <span class="label text-xs">{{ t('editor.processKey') }}</span>
              <input
                v-model="key"
                type="text"
                maxlength="64"
                class="input input-sm w-64 font-mono"
                :readonly="editing"
                :aria-invalid="key !== '' && (!keyValid || keyTaken)"
                data-testid="editor-key"
                @input="keyTouched = true"
                @change="commitKey"
              />
            </label>
            <label v-if="!editing" class="flex flex-col gap-1">
              <span class="label text-xs">{{ t('editor.startFrom') }}</span>
              <select
                v-model="startFrom"
                class="select select-sm w-64"
                :disabled="!ready || starting"
                data-testid="editor-start-from"
                @change="chooseStart"
              >
                <option value="">{{ t('editor.startBlank') }}</option>
                <option v-for="process in processes" :key="process.key" :value="process.key">
                  {{ process.name }}
                </option>
              </select>
            </label>
          </div>

          <div v-if="typeChoosable" class="flex flex-col gap-1" data-testid="editor-type">
            <span class="label text-xs">{{ t('process.type') }}</span>
            <div class="join flex-wrap" role="radiogroup" :aria-label="t('process.type')">
              <input
                v-for="type in processTypes"
                :key="type"
                type="radio"
                name="editor-process-type"
                class="btn btn-sm join-item"
                :aria-label="t(`process.types.${type}`)"
                :value="type"
                :checked="processType === type"
                :data-testid="`editor-type-${type}`"
                @change="chosenType = type"
              />
            </div>
            <p v-if="processType !== null" class="text-xs text-secondary">
              {{ t(`process.typeHints.${processType}`) }}
            </p>
            <p v-if="editing" class="text-xs text-secondary" data-testid="editor-type-permanent">
              {{ t('process.typePermanent') }}
            </p>
          </div>

          <p
            v-if="!editing && keyTaken"
            key="taken"
            role="alert"
            class="text-xs text-error"
            data-testid="editor-key-taken"
          >
            {{ t('editor.keyTaken') }}
          </p>
          <p
            v-else-if="!editing && key !== '' && !keyValid"
            key="invalid"
            role="alert"
            class="text-xs text-error"
            data-testid="editor-key-invalid"
          >
            {{ t('editor.keyInvalid') }}
          </p>
          <p
            v-if="name !== '' && !nameValid"
            role="alert"
            class="text-xs text-error"
            data-testid="editor-name-invalid"
          >
            {{ t('editor.nameInvalid') }}
          </p>
        </PanelCard>

        <PanelCard
          :step="2"
          :title="t('processInstances.diagram')"
          compact
          data-testid="editor-diagram"
        >
          <template #actions>
            <div
              role="toolbar"
              :aria-label="t('editor.toolbar')"
              class="ms-auto flex flex-wrap items-center gap-2"
            >
              <div class="join">
                <button
                  type="button"
                  class="btn btn-sm join-item"
                  :disabled="!handle.canUndo.value"
                  data-testid="editor-undo"
                  @click="handle.undo()"
                >
                  <Undo2 class="size-4" aria-hidden="true" />
                  {{ t('editor.undo') }}
                </button>
                <button
                  type="button"
                  class="btn btn-sm join-item"
                  :disabled="!handle.canRedo.value"
                  data-testid="editor-redo"
                  @click="handle.redo()"
                >
                  <Redo2 class="size-4" aria-hidden="true" />
                  {{ t('editor.redo') }}
                </button>
                <button
                  type="button"
                  class="btn btn-sm join-item"
                  :class="{ 'btn-active': showNotes }"
                  :disabled="!ready"
                  :aria-pressed="showNotes"
                  data-testid="editor-notes"
                  @click="showNotes = !showNotes"
                >
                  <StickyNote class="size-4" aria-hidden="true" />
                  {{ showNotes ? t('editor.docs.hideNotes') : t('editor.docs.showNotes') }}
                </button>
              </div>
              <DiagramZoom
                testid="editor-zoom"
                @zoom-out="handle.zoomOut()"
                @fit="handle.fit()"
                @zoom-in="handle.zoomIn()"
              />
              <button
                type="button"
                class="btn btn-sm"
                :class="{ 'btn-active': tryOpen }"
                :disabled="!ready"
                :aria-pressed="tryOpen"
                data-testid="editor-try-it-open"
                @click="tryOpen = !tryOpen"
              >
                <FlaskConical class="size-4" aria-hidden="true" />
                {{ t('editor.tryIt.button') }}
              </button>
              <button
                type="button"
                class="btn btn-sm"
                :disabled="!ready"
                data-testid="editor-download"
                @click="download"
              >
                <Download class="size-4" aria-hidden="true" />
                {{ t('editor.download') }}
              </button>
            </div>
          </template>

          <div class="grid min-w-0 gap-4 xl:grid-cols-[minmax(0,1fr)_24rem]">
            <div class="flex min-w-0 flex-col gap-1">
              <div
                v-if="handle.loading.value"
                class="flex items-center gap-2 text-sm text-secondary"
                role="status"
              >
                <span class="loading loading-spinner loading-sm" aria-hidden="true"></span>
                {{ t('editor.loading') }}
              </div>
              <div
                ref="container"
                class="h-[min(36rem,65vh)] min-h-80 min-w-0 overflow-hidden rounded-box border border-base-300 bg-base-100"
                role="application"
                :aria-label="t('editor.canvas', { name: rootName })"
                data-testid="editor-canvas"
              ></div>
              <p class="text-xs text-secondary">{{ t('editor.canvasHint') }}</p>
            </div>

            <aside
              class="min-w-0 self-start overflow-auto rounded-box border border-base-300 bg-base-200/40 p-4 xl:max-h-[min(38rem,70vh)]"
              data-testid="editor-aside"
            >
              <ElementPropertiesPanel
                v-if="panelServices !== null && current !== null"
                :key="current.id"
                :services="panelServices"
                :element="current"
                :revision="handle.revision.value"
                :roles="roles"
                :processes="processes.filter((process) => process.key !== key)"
                :decisions="decisions"
                :elements="handle.elements.value"
                :forms="caseForms"
                :tools="tools"
                :tools-loading="toolQuery.isLoading.value"
                :tools-failed="toolQuery.isError.value"
                :definition-key="key"
                :saved="editing"
                :can-add-triggers="canAddTriggers"
                :process-type="processType"
              />
            </aside>
          </div>
        </PanelCard>

        <PanelCard
          :step="3"
          :title="t('editor.findings')"
          compact
          :aria-label="t('editor.findings')"
          data-testid="editor-findings"
        >
          <template #actions>
            <span
              v-if="localFindings.length + guardFindings.length > 0"
              key="count"
              class="badge badge-sm badge-warning font-mono tabular-nums"
            >
              {{ localFindings.length + guardFindings.length }}
            </span>
            <span v-else key="clear" class="badge badge-sm badge-success">{{
              t('editor.findingsNone')
            }}</span>
          </template>
          <p
            v-if="localFindings.length === 0"
            class="text-sm text-secondary"
            data-testid="editor-findings-none"
          >
            {{ t('editor.findingsNone') }}
          </p>
          <ul v-else class="flex flex-col gap-1 text-sm" data-testid="editor-local-findings">
            <li v-for="finding in localFindings" :key="finding.id" class="flex items-start gap-2">
              <span
                class="badge badge-sm whitespace-nowrap"
                :class="finding.isWarning ? 'badge-warning' : 'badge-error'"
              >
                {{ finding.isWarning ? t('editor.warning') : t('editor.error') }}
              </span>
              <button
                v-if="finding.elementId !== null"
                type="button"
                class="link text-start"
                :data-testid="`editor-finding-${finding.id}`"
                @click="show(finding)"
              >
                {{ findingText(finding) }}
              </button>
              <span v-else>{{ findingText(finding) }}</span>
            </li>
          </ul>

          <div
            v-if="guardFindings.length > 0"
            role="alert"
            class="alert alert-error alert-soft flex-col items-start text-sm"
            data-testid="editor-guard-findings"
          >
            <p class="font-semibold">{{ t('editor.guardSaid') }}</p>
            <ul class="flex flex-col gap-1">
              <li v-for="finding in guardFindings" :key="finding.id" class="flex items-start gap-2">
                <span
                  class="badge badge-sm whitespace-nowrap"
                  :class="finding.isWarning ? 'badge-warning' : 'badge-error'"
                >
                  {{ finding.isWarning ? t('editor.warning') : t('editor.error') }}
                </span>
                <button
                  v-if="finding.elementId !== null"
                  type="button"
                  class="link text-start"
                  :data-testid="`editor-finding-${finding.id}`"
                  @click="show(finding)"
                >
                  <code>{{ finding.code }}</code> {{ findingText(finding) }}
                </button>
                <span v-else
                  ><code>{{ finding.code }}</code> {{ findingText(finding) }}</span
                >
                <button
                  v-if="finding.code === 'VariableNotDeclared'"
                  type="button"
                  class="btn btn-xs"
                  :data-testid="`editor-declare-${finding.id}`"
                  @click="declare(finding)"
                >
                  {{ t('editor.declareVariable') }}
                </button>
              </li>
            </ul>
          </div>
        </PanelCard>

        <TryItPanel
          v-if="tryOpen && ready"
          :handle="handle"
          :target="tryTarget"
          @close="tryOpen = false"
        />
        <slot name="after" />
      </template>
    </div>

    <footer
      key="record-footer"
      class="sticky bottom-0 z-10 flex flex-wrap items-center gap-2 rounded-b-box border-t border-base-300 bg-base-100 px-5 py-3"
    >
      <span
        v-if="handle.canUndo.value && dirty"
        key="dirty"
        class="flex items-center gap-2 text-sm font-medium"
        data-testid="editor-dirty"
      >
        <span class="status status-warning" aria-hidden="true"></span>
        {{ t('crud.unsaved') }}
      </span>
      <span v-else-if="editing" key="clean" class="flex items-center gap-2 text-sm text-secondary">
        <span class="status status-success" aria-hidden="true"></span>
        {{ t('crud.upToDate') }}
      </span>
      <div class="ms-auto flex flex-wrap items-center gap-2">
        <slot name="footer" />
        <button
          type="button"
          class="btn btn-sm btn-ghost"
          data-testid="editor-close"
          @click="closeEditor"
        >
          <X class="size-4" aria-hidden="true" />
          {{ t('crud.close') }}
        </button>
        <button
          v-if="allowed"
          type="button"
          class="btn btn-sm btn-primary"
          :disabled="!canSave || save.isPending.value"
          data-testid="editor-save"
          @click="save.mutate()"
        >
          <Save class="size-4" aria-hidden="true" />
          {{ editing ? t('crud.save') : t('crud.create') }}
        </button>
      </div>
    </footer>
  </section>
</template>
