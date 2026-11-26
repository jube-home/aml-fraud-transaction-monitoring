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
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import StorySpine from '../../components/StorySpine.vue'
import type { Beat, StoryFact } from '../../story/model'
import { definitionLabel } from '../definitionName'
import {
  processApi,
  processListKey,
  processVersionsKey,
  statusPending,
  type ProcessDefinition,
} from '../processApi'
import ProcessEditorPage from '../ProcessEditorPage.vue'
import ProcessInstancePage from '../ProcessInstancePage.vue'
import ProcessDefinitionBeat from './ProcessDefinitionBeat.vue'
import ProcessDefinitionsTable from './ProcessDefinitionsTable.vue'
import ProcessInstancesBeat from './ProcessInstancesBeat.vue'
import { decodeProcessAddress, encodeProcessAddress, type ProcessBranch } from './processStoryPath'
import ProcessVersionBeat from './ProcessVersionBeat.vue'
import { statusTone } from './statusTone'

const props = defineProps<{ path?: string }>()

const emit = defineEmits<{ path: [text: string] }>()

const { t } = useI18n()

const definitionId = ref<number | undefined>(undefined)
const branch = ref<ProcessBranch | undefined>(undefined)
const versionId = ref<number | undefined>(undefined)
const instanceId = ref<number | undefined>(undefined)
const creating = ref(false)

onMounted(() => {
  const address = decodeProcessAddress(props.path)

  definitionId.value = address.definitionId
  branch.value = address.branch
  versionId.value = address.versionId
  instanceId.value = address.instanceId
})

const definitions = useQuery({
  queryKey: processListKey,
  queryFn: () => processApi.list(),
  staleTime: 10_000,
  retry: false,
})

const list = computed<ProcessDefinition[]>(() =>
  Array.isArray(definitions.data.value) ? definitions.data.value : [],
)
const definition = computed(() =>
  list.value.find((candidate) => candidate.id === definitionId.value),
)

const versions = useQuery({
  queryKey: computed(() => processVersionsKey(definitionId.value ?? 0)),
  queryFn: () => processApi.versions(definitionId.value!),
  enabled: computed(() => definitionId.value !== undefined && branch.value === 'versions'),
  retry: false,
})

const version = computed(() =>
  (Array.isArray(versions.data.value) ? versions.data.value : []).find(
    (candidate) => candidate.id === versionId.value,
  ),
)

const branchTitles = computed(() => ({
  instances: t('nav.adminProcessInstances'),
}))

const beats = computed<Beat[]>(() => {
  const pending = list.value.filter((candidate) => candidate.latestStatus === statusPending).length
  const listFacts: StoryFact[] = definitions.isSuccess.value
    ? [
        { text: t('hierarchy.total', { count: list.value.length }) },
        ...(pending > 0
          ? [{ text: t('process.pending', { count: pending }), tone: 'warning' as const }]
          : []),
      ]
    : []
  const result: Beat[] = [{ id: 'definitions', title: t('process.title'), facts: listFacts }]

  if (creating.value) {
    result.push({
      id: 'create',
      title: t('editor.newProcess'),
      name: t('story.newName'),
      facts: [],
    })

    return result
  }

  const chosen = definition.value

  if (chosen === undefined) return result

  result.push({
    id: 'definition',
    title: t(`process.kinds.${chosen.kind}`),
    name: definitionLabel(chosen.name, chosen.definitionKey),
    facts: [
      { text: chosen.definitionKey },
      {
        text: `${t('process.versionLabel', { version: chosen.latestVersionNumber })} ${t(`process.statuses.${chosen.latestStatus}`)}`,
        tone: statusTone(chosen.latestStatus),
      },
    ],
  })

  if (branch.value === undefined) return result

  if (branch.value === 'instances')
    result.push({ id: 'instances', title: branchTitles.value.instances, facts: [] })

  if (branch.value === 'instances' && instanceId.value !== undefined) {
    result.push({
      id: 'instance',
      title: t('processInstances.detailTitle'),
      name: String(instanceId.value),
      facts: [],
    })

    return result
  }

  if (branch.value !== 'versions' || versionId.value === undefined) return result

  result.push({
    id: 'version',
    title: t('process.version'),
    name: version.value
      ? t('process.versionLabel', { version: version.value.versionNumber })
      : undefined,
    facts: version.value
      ? [
          {
            text: t(`process.statuses.${version.value.status}`),
            tone: statusTone(version.value.status),
          },
        ]
      : [],
  })

  return result
})

function startNew(): void {
  show(undefined)
  creating.value = true
}

function publish(): void {
  emit(
    'path',
    encodeProcessAddress({
      definitionId: definitionId.value,
      branch: branch.value,
      versionId: versionId.value,
      instanceId: instanceId.value,
    }),
  )
}

function show(id: number | undefined, which?: ProcessBranch, leaf?: number): void {
  creating.value = false
  definitionId.value = id
  branch.value = which === 'versions' && leaf === undefined ? undefined : which
  versionId.value = which === 'versions' ? leaf : undefined
  instanceId.value = which === 'instances' ? leaf : undefined
  publish()
}

function reopen(index: number): void {
  const id = beats.value[index]?.id

  if (id === 'definitions') show(undefined)
  else if (id === 'definition') show(definitionId.value)
  else if (id === 'instances') show(definitionId.value, 'instances')
}
</script>

<template>
  <StorySpine :beats="beats" @reopen="reopen">
    <template #default="{ beat }">
      <ProcessDefinitionsTable
        v-if="beat.id === 'definitions'"
        key="definitions"
        @open="(id) => show(id)"
        @create="startNew"
        @uploaded="(id, viewing) => show(id, 'versions', viewing)"
      />

      <ProcessDefinitionBeat
        v-else-if="beat.id === 'definition' && definition"
        key="definition"
        :definition="definition"
        @branch="(which) => show(definitionId, which)"
        @version="(viewing) => show(definitionId, 'versions', viewing)"
        @saved="show(definitionId)"
        @back="show(undefined)"
      />

      <ProcessEditorPage
        v-else-if="beat.id === 'create'"
        key="create"
        @saved="(createdId) => show(createdId)"
        @close="show(undefined)"
      />

      <ProcessVersionBeat
        v-else-if="beat.id === 'version' && versionId !== undefined"
        :key="`version-${versionId}`"
        :version-id="versionId"
        :back-label="
          definition
            ? definitionLabel(definition.name, definition.definitionKey)
            : t('process.title')
        "
        @saved="(saved) => show(definitionId, 'versions', saved)"
        @back="show(definitionId)"
      />

      <ProcessInstancesBeat
        v-else-if="beat.id === 'instances' && definition"
        key="instances"
        :definition="definition"
        @open="(opened) => show(definitionId, 'instances', opened)"
        @back="show(definitionId)"
      />

      <ProcessInstancePage
        v-else-if="beat.id === 'instance' && instanceId !== undefined"
        :key="`instance-${instanceId}`"
        :instance-id="instanceId"
        hosted
        @back="show(definitionId, 'instances')"
      />
    </template>
  </StorySpine>
</template>
