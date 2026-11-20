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
import {computed, ref, watch} from 'vue'
import {useI18n} from 'vue-i18n'
import {RouterLink, useRoute} from 'vue-router'
import {useMutation, useQuery, useQueryClient} from '@tanstack/vue-query'
import {Workflow} from 'lucide-vue-next'
import {hasPermission, meQueryOptions} from '../auth/me'
import FieldHelp from '../components/FieldHelp.vue'
import BpmnPreview from './BpmnPreview.vue'
import {definitionLabel} from './definitionName'
import {definitionFileName, downloadText} from './download'
import {useConfirmStore} from '../stores/confirm'
import {useToasts} from '../stores/toasts'
import {
  approvePermission,
  authorPermission,
  availableActions,
  canRetire,
  maximumReason,
  parsePermissionIds,
  processApi,
  processKey,
  processListKey,
  processVersionKey,
  processVersionsKey,
  statusClass,
  type GuardFinding,
  type ProcessDefinition,
  type ProcessVersion,
  type VersionAction,
} from './processApi'

const {t} = useI18n()
const route = useRoute()
const toasts = useToasts()
const client = useQueryClient()
const me = useQuery(meQueryOptions)

const caller = computed(() => ({
  userName: me.data.value?.userName ?? '',
  permissions: me.data.value?.permissions ?? [],
}))
const allowed = computed(() => hasPermission(me.data.value, authorPermission, approvePermission))
const mayAuthor = computed(() => hasPermission(me.data.value, authorPermission))

const definitions = useQuery({
  queryKey: processListKey,
  queryFn: () => processApi.list(),
  enabled: allowed,
  staleTime: 10_000,
  retry: false,
})

const selected = ref<ProcessDefinition | null>(null)
const viewing = ref<number | null>(null)
const showSource = ref(false)

const versions = useQuery({
  queryKey: computed(() => processVersionsKey(selected.value?.id ?? 0)),
  queryFn: () => processApi.versions(selected.value!.id),
  enabled: computed(() => selected.value !== null),
  retry: false,
})

const viewed = useQuery({
  queryKey: computed(() => processVersionKey(viewing.value ?? 0)),
  queryFn: () => processApi.version(viewing.value!),
  enabled: computed(() => viewing.value !== null),
  retry: false,
})

watch(
  () => [definitions.data.value, route.query.definition, route.query.version] as const,
  ([list, definitionQuery, versionQuery]) => {
    if (!Array.isArray(list) || typeof definitionQuery !== 'string' || selected.value !== null) return

    const match = list.find((definition) => String(definition.id) === definitionQuery)

    if (match === undefined) return

    selected.value = match

    if (typeof versionQuery === 'string' && /^\d+$/.test(versionQuery)) viewing.value = Number(versionQuery)
  },
  {immediate: true},
)

const pendingCount = computed(
  () => (definitions.data.value ?? []).filter((d) => d.latestStatus === 2).length,
)

function invalidate(): void {
  void client.invalidateQueries({queryKey: processKey})
}

const kind = ref(1)
const name = ref('')
const content = ref('')
const findings = ref<GuardFinding[]>([])

const uploadReady = computed(() => name.value.trim().length > 0 && content.value.trim().length > 0)

async function pickFile(event: Event): Promise<void> {
  const file = (event.target as HTMLInputElement).files?.[0]

  if (!file) return

  content.value = await file.text()

  if (!name.value.trim()) name.value = file.name.replace(/\.[^.]+$/, '').slice(0, 100)
}

const upload = useMutation({
  mutationFn: () => processApi.upload(kind.value, name.value.trim(), content.value),
  onSuccess: (result) => {
    findings.value = result.findings

    if (!result.accepted) return

    toasts.success(t('process.uploaded'))
    content.value = ''
    invalidate()

    if (result.version) {
      viewing.value = result.version.id
      void definitions.refetch().then(() => {
        selected.value =
          (definitions.data.value ?? []).find((d) => d.id === result.version!.processDefinitionId) ?? null
      })
    }
  },
  onError: (error) => toasts.apiError(error),
})

const submitting = ref<ProcessVersion | null>(null)
const runAs = ref('')
const permissionsText = ref('')
const rejecting = ref<ProcessVersion | null>(null)
const reason = ref('')

const parsed = computed(() => parsePermissionIds(permissionsText.value))
const submitReady = computed(
  () =>
    parsed.value.valid && (submitting.value?.kind === 2 || runAs.value.trim().length > 0),
)
const rejectReady = computed(
  () => reason.value.trim().length > 0 && reason.value.length <= maximumReason,
)

const act = useMutation({
  mutationFn: (request: { action: VersionAction; version: ProcessVersion }) => {
    switch (request.action) {
      case 'submit':
        return processApi.submit(request.version.id, {
          runAsUser: request.version.kind === 1 ? runAs.value.trim() : null,
          requiredPermissions: parsed.value.ids,
        })
      case 'retract':
        return processApi.retract(request.version.id)
      case 'approve':
        return processApi.approve(request.version.id)
      default:
        return processApi.reject(request.version.id, reason.value.trim())
    }
  },
  onSuccess: (_result, request) => {
    toasts.success(t(`process.done.${request.action}`))
    submitting.value = null
    rejecting.value = null
    reason.value = ''
    runAs.value = ''
    permissionsText.value = ''
    invalidate()
  },
  onError: (error) => toasts.apiError(error),
})

const confirm = useConfirmStore()

const deleteDefinition = useMutation({
  mutationFn: (definition: ProcessDefinition) => processApi.retire(definition.id),
  onSuccess: () => {
    toasts.success(t('process.done.retire'))
    invalidate()
  },
  onError: (error) => toasts.apiError(error),
})

async function askDelete(definition: ProcessDefinition): Promise<void> {
  const proceed = await confirm.ask({
    title: t('process.deleteTitle'),
    body: t('process.deleteBody'),
    confirmLabel: t('process.retire'),
    cancelLabel: t('process.cancel'),
  })

  if (proceed) deleteDefinition.mutate(definition)
}

function startAction(action: VersionAction, version: ProcessVersion): void {
  if (action === 'submit') {
    submitting.value = version
    rejecting.value = null
  } else if (action === 'reject') {
    rejecting.value = version
    submitting.value = null
  } else {
    act.mutate({action, version})
  }
}

function openVersion(version: ProcessVersion): void {
  viewing.value = version.id
  showSource.value = false
}

const isBpmn = computed(() => viewed.data.value?.kind === 1)

async function download(version: ProcessVersion): Promise<void> {
  try {
    const full = await client.fetchQuery({
      queryKey: processVersionKey(version.id),
      queryFn: () => processApi.version(version.id),
      staleTime: 10_000,
    })

    if (full.content === null) return

    downloadText(definitionFileName(full.definitionKey, full.versionNumber, full.kind), full.content)
  } catch (error) {
    toasts.apiError(error)
  }
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminProcesses-page">
    <h1 class="flex items-center gap-2 text-lg font-semibold">
      <Workflow class="size-4" aria-hidden="true"/>
      {{ t('process.title') }}
      <FieldHelp :label="t('process.title')" :text="t('process.hint')"/>
    </h1>

    <p v-if="me.isSuccess.value && !allowed" role="alert" class="text-sm" data-testid="process-denied">
      {{ t('process.denied') }}
    </p>

    <template v-else-if="allowed">
      <p v-if="definitions.isError.value" role="alert" class="alert alert-error text-sm" data-testid="process-failed">
        {{ t('process.failed') }}
      </p>

      <p v-if="pendingCount > 0" class="text-sm" role="status" data-testid="process-pending">
        {{ t('process.pending', {count: pendingCount}) }}
      </p>

      <p
        v-else-if="(definitions.data.value ?? []).length === 0 && !definitions.isPending.value"
        class="text-base-content/70 text-sm"
        data-testid="process-empty"
      >
        {{ t('process.none') }}
      </p>

      <div v-if="(definitions.data.value ?? []).length > 0" class="max-w-full min-w-0 overflow-x-auto">
        <table class="table table-sm" data-testid="process-table">
          <thead class="text-base-content">
          <tr>
            <th>{{ t('process.name') }}</th>
            <th class="max-sm:hidden">{{ t('process.kind') }}</th>
            <th>{{ t('process.latest') }}</th>
            <th class="max-sm:hidden">{{ t('process.approved') }}</th>
            <th><span class="sr-only">{{ t('process.open') }}</span></th>
          </tr>
          </thead>
          <tbody>
          <tr v-for="row in definitions.data.value" :key="row.id">
            <td>
              {{ definitionLabel(row.name, row.definitionKey) }}
              <span class="text-base-content/60 block text-xs">{{ row.definitionKey }}</span>
            </td>
            <td class="max-sm:hidden">{{ t(`process.kinds.${row.kind}`) }}</td>
            <td>
              {{ row.latestVersionNumber }}
              <span class="badge badge-sm" :class="statusClass(row.latestStatus)">{{
                  t(`process.statuses.${row.latestStatus}`)
                }}</span>
            </td>
            <td class="max-sm:hidden">{{ row.approvedVersionNumber ?? '' }}</td>
            <td>
              <div class="flex justify-end gap-1">
              <button
                type="button"
                class="btn btn-xs"
                :data-testid="`process-open-${row.id}`"
                @click="selected = row"
              >
                {{ t('process.open') }}
              </button>
              <button
                v-if="canRetire(row, caller)"
                type="button"
                class="btn btn-xs btn-error btn-outline"
                :disabled="deleteDefinition.isPending.value"
                :data-testid="`process-retire-${row.id}`"
                @click="askDelete(row)"
              >
                {{ t('process.retire') }}
              </button>
              </div>
            </td>
          </tr>
          </tbody>
        </table>
      </div>

      <div v-if="mayAuthor">
        <RouterLink class="btn btn-sm btn-primary" :to="{name: 'adminProcessEditor'}" data-testid="process-new">
          {{ t('editor.newProcess') }}
        </RouterLink>
      </div>

      <details v-if="mayAuthor" class="collapse collapse-arrow border-base-300 bg-base-100 border" data-testid="process-upload-section">
        <summary class="collapse-title text-sm font-semibold">{{ t('process.upload') }}</summary>
      <fieldset class="fieldset collapse-content" data-testid="process-upload">
        <div class="flex flex-wrap items-end gap-2">
          <select v-model.number="kind" class="select select-sm" :aria-label="t('process.kind')"
                  data-testid="process-upload-kind">
            <option :value="1">{{ t('process.kinds.1') }}</option>
            <option :value="2">{{ t('process.kinds.2') }}</option>
          </select>
          <input
            v-model="name"
            type="text"
            class="input input-sm"
            maxlength="100"
            :placeholder="t('process.name')"
            :aria-label="t('process.name')"
            data-testid="process-upload-name"
          />
          <input
            type="file"
            class="file-input file-input-sm"
            accept=".bpmn,.dmn,.xml"
            :aria-label="t('process.file')"
            data-testid="process-upload-file"
            @change="pickFile"
          />
          <a
            class="btn btn-sm"
            :href="processApi.templatesUrl()"
            download="jube-element-templates.json"
            data-testid="process-templates"
          >{{ t('process.templates') }}</a>
        </div>
        <textarea
          v-model="content"
          class="textarea textarea-sm w-full font-mono"
          rows="8"
          :placeholder="t('process.content')"
          :aria-label="t('process.content')"
          data-testid="process-upload-content"
        ></textarea>
        <div>
          <button
            type="button"
            class="btn btn-sm btn-primary"
            :disabled="!uploadReady || upload.isPending.value"
            data-testid="process-upload-submit"
            @click="upload.mutate()"
          >
            {{ t('process.uploadAction') }}
          </button>
        </div>
        <div v-if="findings.length > 0" role="alert" class="border-error rounded border p-2 text-sm"
             data-testid="process-findings">
          <p class="font-semibold">{{ t('process.refused') }}</p>
          <ul class="list-disc ps-5">
            <li v-for="(finding, index) in findings" :key="index">
              <code>{{ finding.code }}</code>
              <span v-if="finding.line !== null"> ({{ finding.line }}:{{ finding.column }})</span>
              {{ finding.message }}
            </li>
          </ul>
        </div>
      </fieldset>
      </details>

      <section v-if="selected" class="flex min-w-0 flex-col gap-2" data-testid="process-detail">
        <h2 class="text-base font-semibold">{{ definitionLabel(selected.name, selected.definitionKey) }}: {{ t('process.versions') }}</h2>

        <div class="max-w-full min-w-0 overflow-x-auto">
          <table class="table table-sm" data-testid="process-versions">
            <thead class="text-base-content">
            <tr>
              <th>{{ t('process.version') }}</th>
              <th>{{ t('process.status') }}</th>
              <th>{{ t('process.uploadedBy') }}</th>
              <th>{{ t('process.submittedBy') }}</th>
              <th>{{ t('process.decidedBy') }}</th>
              <th>{{ t('process.runAs') }}</th>
              <th><span class="sr-only">{{ t('process.actions') }}</span></th>
            </tr>
            </thead>
            <tbody>
            <tr v-for="version in versions.data.value ?? []" :key="version.id">
              <td>{{ version.versionNumber }}</td>
              <td>
                <span class="badge badge-sm" :class="statusClass(version.status)"
                      :data-testid="`process-status-${version.id}`">{{ t(`process.statuses.${version.status}`) }}</span>
              </td>
              <td>{{ version.createdUser ?? '' }}</td>
              <td>{{ version.submittedUser ?? '' }}</td>
              <td>{{ version.decidedUser ?? '' }}</td>
              <td>{{ version.runAsUser ?? '' }}</td>
              <td class="flex flex-wrap gap-1">
                <button type="button" class="btn btn-xs" :data-testid="`process-view-${version.id}`"
                        @click="openVersion(version)">{{ t('process.view') }}
                </button>
                <button type="button" class="btn btn-xs" :data-testid="`process-download-${version.id}`"
                        @click="download(version)">
                  {{ version.kind === 2 ? t('editor.downloadDmn') : t('editor.downloadBpmn') }}
                </button>
                <RouterLink
                  v-if="mayAuthor && version.kind === 1"
                  class="btn btn-xs"
                  :to="{name: 'adminProcessEditor', params: {versionId: String(version.id)}}"
                  :data-testid="`process-edit-${version.id}`"
                >
                  {{ t('editor.editInJube') }}
                </RouterLink>
                <button
                  v-for="action in availableActions(version, caller)"
                  :key="action"
                  type="button"
                  class="btn btn-xs"
                  :class="action === 'approve' ? 'btn-primary' : action === 'reject' ? 'btn-error' : ''"
                  :disabled="act.isPending.value"
                  :data-testid="`process-${action}-${version.id}`"
                  @click="startAction(action, version)"
                >
                  {{ t(`process.do.${action}`) }}
                </button>
              </td>
            </tr>
            </tbody>
          </table>
        </div>

        <fieldset v-if="submitting" class="fieldset" data-testid="process-submit-form">
          <legend class="fieldset-legend">{{ t('process.submitTitle', {version: submitting.versionNumber}) }}</legend>
          <input
            v-if="submitting.kind === 1"
            v-model="runAs"
            type="text"
            class="input input-sm w-full"
            :placeholder="t('process.runAs')"
            :aria-label="t('process.runAs')"
            data-testid="process-runas"
          />
          <input
            v-model="permissionsText"
            type="text"
            class="input input-sm w-full"
            :placeholder="t('process.requiredPermissions')"
            :aria-label="t('process.requiredPermissions')"
            :aria-invalid="!parsed.valid"
            data-testid="process-permissions"
          />
          <p class="text-base-content/70 text-xs">{{ t('process.authorityNote') }}</p>
          <div class="flex gap-2">
            <button type="button" class="btn btn-sm btn-primary"
                    :disabled="!submitReady || act.isPending.value" data-testid="process-submit-confirm"
                    @click="act.mutate({action: 'submit', version: submitting})">
              {{ t('process.do.submit') }}
            </button>
            <button type="button" class="btn btn-sm" @click="submitting = null">{{ t('process.cancel') }}</button>
          </div>
        </fieldset>

        <fieldset v-if="rejecting" class="fieldset" data-testid="process-reject-form">
          <legend class="fieldset-legend">{{ t('process.rejectTitle', {version: rejecting.versionNumber}) }}</legend>
          <textarea v-model="reason" class="textarea textarea-sm w-full" rows="3" :maxlength="maximumReason"
                    :placeholder="t('process.reason')" :aria-label="t('process.reason')"
                    data-testid="process-reason"></textarea>
          <div class="flex gap-2">
            <button type="button" class="btn btn-sm btn-error" :disabled="!rejectReady || act.isPending.value"
                    data-testid="process-reject-confirm" @click="act.mutate({action: 'reject', version: rejecting})">
              {{ t('process.do.reject') }}
            </button>
            <button type="button" class="btn btn-sm" @click="rejecting = null">{{ t('process.cancel') }}</button>
          </div>
        </fieldset>
      </section>

      <section v-if="viewed.data.value" class="flex min-w-0 flex-col gap-2" data-testid="process-viewer">
        <h2 class="text-base font-semibold">
          {{ definitionLabel(selected?.name, viewed.data.value.definitionKey) }} {{ t('process.versionLabel', {version: viewed.data.value.versionNumber}) }}
        </h2>
        <dl class="grid grid-cols-[max-content_1fr] gap-x-3 gap-y-1 text-sm">
          <dt>{{ t('process.topics') }}</dt>
          <dd>{{ viewed.data.value.topics.join(', ') || '—' }}</dd>
          <dt>{{ t('process.calls') }}</dt>
          <dd>{{ [...viewed.data.value.calledDefinitionKeys, ...viewed.data.value.decisionKeys].join(', ') || '—' }}
          </dd>
          <dt>{{ t('process.requiredPermissions') }}</dt>
          <dd>{{ viewed.data.value.requiredPermissions.join(', ') || '—' }}</dd>
          <dt>{{ t('process.historyDays') }}</dt>
          <dd>{{ viewed.data.value.historyTimeToLiveDays ?? '—' }}</dd>
          <dt v-if="viewed.data.value.decisionReason">{{ t('process.reason') }}</dt>
          <dd v-if="viewed.data.value.decisionReason">{{ viewed.data.value.decisionReason }}</dd>
        </dl>

        <div class="flex flex-wrap gap-2">
          <button type="button" class="btn btn-sm" data-testid="process-viewer-download"
                  @click="download(viewed.data.value)">
            {{ viewed.data.value.kind === 2 ? t('editor.downloadDmn') : t('editor.downloadBpmn') }}
          </button>
          <RouterLink
            v-if="mayAuthor && isBpmn"
            class="btn btn-sm"
            :to="{name: 'adminProcessEditor', params: {versionId: String(viewed.data.value.id)}}"
            data-testid="process-viewer-edit"
          >
            {{ t('editor.editInJube') }}
          </RouterLink>
        </div>

        <BpmnPreview v-if="isBpmn && viewed.data.value.content" :xml="viewed.data.value.content"/>

        <label class="flex items-center gap-2 text-sm">
          <input v-model="showSource" type="checkbox" class="checkbox checkbox-sm" data-testid="process-source-toggle"/>
          {{ t('process.showSource') }}
        </label>
        <pre v-if="showSource" class="bg-base-200 max-h-96 overflow-auto rounded p-2 text-xs"
             data-testid="process-source">{{ viewed.data.value.content }}</pre>
      </section>
    </template>
  </section>
</template>
