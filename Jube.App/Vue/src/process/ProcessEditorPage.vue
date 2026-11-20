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
import {computed, nextTick, ref, watch} from 'vue'
import {useI18n} from 'vue-i18n'
import {RouterLink, useRoute, useRouter} from 'vue-router'
import {useMutation, useQuery, useQueryClient} from '@tanstack/vue-query'
import {ArrowLeft, ChevronDown, Workflow} from 'lucide-vue-next'
import {queryKeys} from '../api/queryKeys'
import {hasPermission, meQueryOptions} from '../auth/me'
import FieldHelp from '../components/FieldHelp.vue'
import {permissionApi} from '../permissions/api'
import {useToasts} from '../stores/toasts'
import {definitionLabel} from './definitionName'
import {downloadText} from './download'
import ElementPropertiesPanel from './editor/ElementPropertiesPanel.vue'
import TryItPanel from './editor/TryItPanel.vue'
import {blankDiagram, guardKeyPattern, keyFromName, keyPattern, namePattern, placeholderKey} from './editor/blankDiagram'
import {lintElements, mapFindings, orderFindings, processElementOf, type EditorFinding} from './editor/findings'
import {paletteTitleKeys} from './editor/paletteModule'
import {writeProcessProps, readName, processBoOf} from './editor/moddleAccess'
import {useBpmnModeler} from './editor/useBpmnModeler'
import {useNotesOverlay} from './editor/useNotesOverlay'
import {toolApi, toolsKey, triggerAddPermission} from './toolApi'
import {
  authorPermission,
  processApi,
  processKey,
  processCaseFormsKey,
  processListKey,
  processVersionKey,
  statusApproved,
  statusClass,
} from './processApi'

const {t} = useI18n()
const route = useRoute()
const router = useRouter()
const toasts = useToasts()
const client = useQueryClient()
const me = useQuery(meQueryOptions)

const allowed = computed(() => hasPermission(me.data.value, authorPermission))

const versionId = computed(() => {
  const raw = route.params.versionId
  const value = Number(Array.isArray(raw) ? raw[0] : raw)

  return Number.isInteger(value) && value > 0 ? value : null
})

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

const catalogue = computed(() => (Array.isArray(definitions.data.value) ? definitions.data.value : []))

const processes = computed(() =>
  catalogue.value
    .filter((definition) => definition.kind === 1 && definition.approvedVersionNumber !== null)
    .map((definition) => ({key: definition.definitionKey, name: definitionLabel(definition.name, definition.definitionKey)})),
)

const decisions = computed(() =>
  catalogue.value
    .filter((definition) => definition.kind === 2 && definition.approvedVersionNumber !== null)
    .map((definition) => ({key: definition.definitionKey, name: definitionLabel(definition.name, definition.definitionKey)})),
)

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
const started = ref(false)

const notBpmn = computed(() => editing.value && version.data.value !== undefined && version.data.value.kind !== 1)
const sourceReady = computed(() => !editing.value || (version.data.value !== undefined && !notBpmn.value))

async function start(): Promise<void> {
  const loaded = await handle.load(editing.value ? (version.data.value?.content ?? '') : blankDiagram(placeholderKey, ''))

  if (!loaded || !editing.value) return

  const loadedVersion = version.data.value!

  key.value = loadedVersion.definitionKey
  keyTouched.value = true

  const root = handle.root.value
  const process = root === null ? undefined : processBoOf(root)

  name.value =
    catalogue.value.find((definition) => definition.definitionKey === loadedVersion.definitionKey)?.name ??
    (typeof process?.name === 'string' ? process.name : loadedVersion.definitionKey)
}

watch(
  () => [allowed.value, container.value, sourceReady.value] as const,
  ([isAllowed, element, ready]) => {
    if (isAllowed && element !== null && ready && !started.value) {
      started.value = true
      void nextTick(start)
    }
  },
  {immediate: true, flush: 'post'},
)

watch(
  () => catalogue.value,
  (list) => {
    if (!editing.value || version.data.value === undefined || !started.value) return

    const match = list.find((definition) => definition.definitionKey === version.data.value!.definitionKey)

    if (match !== undefined && name.value === match.definitionKey) name.value = match.name
  },
)

const nameValid = computed(() => namePattern.test(name.value.trim()))
const keyValid = computed(() => (editing.value ? guardKeyPattern : keyPattern).test(key.value))

const keyTaken = computed(
  () =>
    !editing.value &&
    key.value !== '' &&
    catalogue.value.some((definition) => definition.kind === 1 && definition.definitionKey === key.value),
)

const ready = computed(() => handle.modeler.value !== null && !handle.loading.value && !handle.failed.value)

const canSave = computed(
  () => ready.value && nameValid.value && keyValid.value && !keyTaken.value,
)

function commitName(): void {
  const services = handle.services()
  const root = handle.root.value

  if (services === null || root === null) return

  if (!editing.value && !keyTouched.value) {
    key.value = keyFromName(name.value)
    commitKey()
  }

  if (nameValid.value) writeProcessProps(services, root, {name: name.value.trim()})
}

function commitKey(): void {
  const services = handle.services()
  const root = handle.root.value

  if (services === null || root === null || !keyValid.value) return

  writeProcessProps(services, root, {id: key.value})
}

const current = computed(() => handle.selected.value ?? handle.root.value)
const panelServices = computed(() => (handle.modeler.value === null ? null : handle.services()))

const localFindings = computed(() => {
  void handle.revision.value

  const root = handle.root.value

  if (root === null) return []

  const process = processElementOf(root)
  const rest = handle.elements.value.filter((element) => element.businessObject.$type !== 'bpmn:Process')

  return orderFindings(lintElements(process === null ? rest : [process, ...rest]))
})

const save = useMutation({
  mutationFn: async () => {
    const xml = await handle.exportXml()

    if (xml === null) return null

    return processApi.upload(1, name.value.trim(), xml)
  },
  onSuccess: (result) => {
    if (result === null) {
      toasts.info(t('editor.exportFailed'))

      return
    }

    guardFindings.value = orderFindings(mapFindings(result.findings, handle.exists))

    if (!result.accepted || result.version === null) return

    void client.invalidateQueries({queryKey: processKey})

    const warnings = result.findings.filter((finding) => finding.isWarning === true).length

    toasts.success(
      warnings === 0
        ? t('editor.saved', {version: result.version.versionNumber})
        : t('editor.savedWithWarnings', {version: result.version.versionNumber, count: warnings}),
    )

    void router.push({
      name: 'adminProcesses',
      query: {definition: String(result.version.processDefinitionId), version: String(result.version.id)},
    })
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
      const approved = versions.filter((item) => item.status === statusApproved).sort((a, b) => b.versionNumber - a.versionNumber)[0]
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

    writeProcessProps(services, root, {id: keyValid.value ? key.value : placeholderKey, name: name.value.trim() === '' ? '' : name.value.trim()})
  } catch {
    toasts.info(t('editor.startFromFailed'))
    startFrom.value = ''
  } finally {
    starting.value = false
  }
}

const versionLabel = computed(() =>
  version.data.value === undefined ? '' : t('editor.stateVersion', {version: version.data.value.versionNumber}),
)

const heading = computed(() => (editing.value ? t('editor.titleEdit') : t('editor.titleNew')))
const rootName = computed(() => (handle.root.value === null ? '' : readName(handle.root.value)))
</script>

<template>
  <section class="flex min-w-0 flex-col gap-3" data-testid="adminProcessEditor-page">
    <h1 class="flex flex-wrap items-center gap-2 text-lg font-semibold">
      <Workflow class="size-4" aria-hidden="true"/>
      {{ heading }}
      <FieldHelp :label="heading" :text="t('editor.hint')"/>
      <template v-if="allowed">
        <span v-if="editing && version.data.value !== undefined" class="badge badge-sm whitespace-nowrap"
              :class="statusClass(version.data.value.status)" data-testid="editor-state">
          {{ t(`process.statuses.${version.data.value.status}`) }}
        </span>
        <span v-if="editing && version.data.value !== undefined" class="text-base-content/70 text-sm font-normal">{{ versionLabel }}</span>
        <span v-else-if="!editing" class="badge badge-sm badge-ghost whitespace-nowrap" data-testid="editor-state">
          {{ t('editor.stateNew') }}
        </span>
      </template>
    </h1>

    <p v-if="me.isSuccess.value && !allowed" role="alert" class="text-sm" data-testid="editor-denied">
      {{ t('editor.denied') }}
    </p>

    <template v-else-if="allowed">
      <p v-if="notBpmn" role="alert" class="alert alert-warning text-sm" data-testid="editor-not-bpmn">{{ t('editor.notBpmn') }}</p>
      <p v-if="version.isError.value" role="alert" class="alert alert-error text-sm" data-testid="editor-load-failed">
        {{ t('editor.loadFailed') }}
      </p>
      <p v-if="handle.failed.value" role="alert" class="alert alert-error text-sm" data-testid="editor-draw-failed">
        {{ t('editor.drawFailed') }}
      </p>

      <div class="flex flex-wrap items-end gap-3">
        <label class="flex flex-col gap-1 text-sm">
          <span class="font-semibold">{{ t('editor.processName') }}</span>
          <input v-model="name" type="text" maxlength="100" class="input input-sm w-64"
                 :readonly="editing" :aria-invalid="name !== '' && !nameValid" data-testid="editor-name"
                 @change="commitName"/>
        </label>
        <label class="flex flex-col gap-1 text-sm">
          <span class="font-semibold">{{ t('editor.processKey') }}</span>
          <input v-model="key" type="text" maxlength="64" class="input input-sm w-56 font-mono"
                 :readonly="editing" :aria-invalid="key !== '' && (!keyValid || keyTaken)" data-testid="editor-key"
                 @input="keyTouched = true" @change="commitKey"/>
        </label>
        <label v-if="!editing" class="flex flex-col gap-1 text-sm">
          <span class="font-semibold">{{ t('editor.startFrom') }}</span>
          <select v-model="startFrom" class="select select-sm w-56" :disabled="!ready || starting"
                  data-testid="editor-start-from" @change="chooseStart">
            <option value="">{{ t('editor.startBlank') }}</option>
            <option v-for="process in processes" :key="process.key" :value="process.key">{{ process.name }}</option>
          </select>
        </label>
        <div role="toolbar" :aria-label="t('editor.toolbar')" class="ms-auto flex flex-wrap items-center gap-2">
          <div class="join">
            <button type="button" class="btn btn-sm join-item" :disabled="!handle.canUndo.value" data-testid="editor-undo"
                    @click="handle.undo()">{{ t('editor.undo') }}
            </button>
            <button type="button" class="btn btn-sm join-item" :disabled="!handle.canRedo.value" data-testid="editor-redo"
                    @click="handle.redo()">{{ t('editor.redo') }}
            </button>
            <button type="button" class="btn btn-sm join-item" :disabled="!ready" data-testid="editor-fit"
                    @click="handle.fit()">{{ t('editor.fit') }}
            </button>
            <button type="button" class="btn btn-sm join-item" :class="{'btn-active': showNotes}" :disabled="!ready"
                    :aria-pressed="showNotes" data-testid="editor-notes" @click="showNotes = !showNotes">
              {{ showNotes ? t('editor.docs.hideNotes') : t('editor.docs.showNotes') }}
            </button>
          </div>
          <button type="button" class="btn btn-sm btn-outline" :class="{'btn-active': tryOpen}" :disabled="!ready"
                  :aria-pressed="tryOpen" data-testid="editor-try-it-open" @click="tryOpen = !tryOpen">
            {{ t('editor.tryIt.button') }}
          </button>
          <button type="button" class="btn btn-sm btn-primary" :disabled="!canSave || save.isPending.value"
                  data-testid="editor-save" @click="save.mutate()">{{ t('editor.save') }}
          </button>
          <button type="button" class="btn btn-sm" popovertarget="editor-more-menu" style="anchor-name:--editor-more"
                  data-testid="editor-more">
            {{ t('editor.more') }}
            <ChevronDown class="size-4" aria-hidden="true"/>
          </button>
          <ul id="editor-more-menu" class="dropdown dropdown-end menu bg-base-100 rounded-box z-10 w-60 p-2 shadow-sm" popover
              style="position-anchor:--editor-more">
            <li>
              <button type="button" :disabled="!ready" data-testid="editor-download" @click="download">
                {{ t('editor.download') }}
              </button>
            </li>
            <li>
              <RouterLink :to="{name: 'adminProcesses'}" data-testid="editor-back">
                <ArrowLeft class="size-4 rtl:rotate-180" aria-hidden="true"/>
                {{ t('editor.back') }}
              </RouterLink>
            </li>
          </ul>
        </div>
      </div>

      <p v-if="editing" class="text-base-content/70 text-xs" data-testid="editor-locked">
        {{ t('editor.lockedNote', {key}) }}
      </p>
      <p v-else-if="keyTaken" role="alert" class="text-error text-xs" data-testid="editor-key-taken">
        {{ t('editor.keyTaken') }}
      </p>
      <p v-else-if="key !== '' && !keyValid" role="alert" class="text-error text-xs" data-testid="editor-key-invalid">
        {{ t('editor.keyInvalid') }}
      </p>
      <p v-if="name !== '' && !nameValid" role="alert" class="text-error text-xs" data-testid="editor-name-invalid">
        {{ t('editor.nameInvalid') }}
      </p>

      <div class="grid min-w-0 gap-3 lg:grid-cols-[minmax(0,1fr)_22rem]">
        <div class="flex min-w-0 flex-col gap-3">
          <div class="flex min-w-0 flex-col gap-1">
            <p v-if="handle.loading.value" class="text-base-content/70 text-sm" role="status">{{ t('editor.loading') }}</p>
            <div
              ref="container"
              class="border-base-300 bg-base-100 h-[min(34rem,65vh)] min-h-80 min-w-0 overflow-hidden rounded border"
              role="application"
              :aria-label="t('editor.canvas', {name: rootName})"
              data-testid="editor-canvas"
            ></div>
            <p class="text-base-content/60 text-xs">{{ t('editor.canvasHint') }}</p>
          </div>

          <section class="flex min-w-0 flex-col gap-2" :aria-label="t('editor.findings')" data-testid="editor-findings">
            <div role="tablist" class="tabs tabs-border">
              <button type="button" role="tab" class="tab" :class="{'tab-active': !tryOpen}" :aria-selected="!tryOpen"
                      data-testid="editor-tab-checks" @click="tryOpen = false">
                {{ t('editor.findings') }}
                <span v-if="localFindings.length + guardFindings.length > 0" class="badge badge-sm badge-warning ms-2">
                  {{ localFindings.length + guardFindings.length }}
                </span>
              </button>
              <button type="button" role="tab" class="tab" :class="{'tab-active': tryOpen}" :aria-selected="tryOpen"
                      :disabled="!ready" data-testid="editor-tab-try" @click="tryOpen = true">
                {{ t('editor.tryIt.button') }}
              </button>
            </div>

            <TryItPanel v-if="tryOpen && ready" :handle="handle" @close="tryOpen = false"/>

            <template v-else>
              <p v-if="localFindings.length === 0" class="text-base-content/70 text-sm" data-testid="editor-findings-none">
                {{ t('editor.findingsNone') }}
              </p>
              <ul v-else class="flex flex-col gap-1 text-sm" data-testid="editor-local-findings">
                <li v-for="finding in localFindings" :key="finding.id" class="flex items-start gap-2">
                  <span class="badge badge-sm whitespace-nowrap" :class="finding.isWarning ? 'badge-warning' : 'badge-error'">
                    {{ finding.isWarning ? t('editor.warning') : t('editor.error') }}
                  </span>
                  <button v-if="finding.elementId !== null" type="button" class="link text-start"
                          :data-testid="`editor-finding-${finding.id}`" @click="show(finding)">{{ findingText(finding) }}
                  </button>
                  <span v-else>{{ findingText(finding) }}</span>
                </li>
              </ul>

              <div v-if="guardFindings.length > 0" role="alert" class="alert alert-error alert-soft flex-col items-start text-sm"
                   data-testid="editor-guard-findings">
                <p class="font-semibold">{{ t('editor.guardSaid') }}</p>
                <ul class="flex flex-col gap-1">
                  <li v-for="finding in guardFindings" :key="finding.id" class="flex items-start gap-2">
                    <span class="badge badge-sm whitespace-nowrap" :class="finding.isWarning ? 'badge-warning' : 'badge-error'">
                      {{ finding.isWarning ? t('editor.warning') : t('editor.error') }}
                    </span>
                    <button v-if="finding.elementId !== null" type="button" class="link text-start"
                            :data-testid="`editor-finding-${finding.id}`" @click="show(finding)">
                      <code>{{ finding.code }}</code> {{ findingText(finding) }}
                    </button>
                    <span v-else><code>{{ finding.code }}</code> {{ findingText(finding) }}</span>
                  </li>
                </ul>
              </div>
            </template>
          </section>
        </div>

        <aside class="border-base-300 min-w-0 self-start overflow-auto rounded border p-3 lg:max-h-[calc(100vh-12rem)]" data-testid="editor-aside">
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
          />
        </aside>
      </div>
    </template>
  </section>
</template>
