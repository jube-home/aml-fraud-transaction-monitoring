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
import GridRowSummary from '../../components/GridRowSummary.vue'
import { useFormat } from '../../composables/useFormat'
import {
  processApi,
  processVersionKey,
  processVersionsKey,
  statusApproved,
  type ProcessDefinition,
} from '../processApi'
import BpmnPreview from '../BpmnPreview.vue'

const props = defineProps<{ definition: ProcessDefinition }>()

const { t } = useI18n()
const { dateTime } = useFormat()

const isBpmn = computed(() => props.definition.kind === 1)

const versions = useQuery({
  queryKey: computed(() => processVersionsKey(props.definition.id)),
  queryFn: () => processApi.versions(props.definition.id),
  retry: false,
})

const shown = computed(() => {
  const list = Array.isArray(versions.data.value) ? versions.data.value : []

  return (
    list.find((version) => version.versionNumber === props.definition.approvedVersionNumber) ??
    list.find((version) => version.status === statusApproved) ??
    list.reduce<(typeof list)[number] | undefined>(
      (found, version) =>
        found === undefined || version.versionNumber > found.versionNumber ? version : found,
      undefined,
    )
  )
})

const viewed = useQuery({
  queryKey: computed(() => processVersionKey(shown.value?.id ?? 0)),
  queryFn: () => processApi.version(shown.value!.id),
  enabled: computed(() => isBpmn.value && shown.value !== undefined),
  retry: false,
})

interface Fact {
  label: string
  value: string
  mono?: boolean
}

const facts = computed<Fact[]>(() => {
  const definition = props.definition
  const version = shown.value

  return [
    {
      label: t('process.uploadedBy'),
      value:
        [definition.createdUser, definition.createdDate ? dateTime(definition.createdDate) : '']
          .filter((part) => part)
          .join(' · ') || '—',
    },
    ...(version
      ? [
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
        ]
      : []),
  ]
})
</script>

<template>
  <GridRowSummary
    :loading="versions.isPending.value"
    :failed="versions.isError.value"
    :testid="`process-summary-${definition.id}`"
  >
    <dl class="grid gap-x-8 sm:grid-cols-2">
      <div
        v-for="fact in facts"
        :key="fact.label"
        class="grid min-w-0 grid-cols-[minmax(0,16rem)_minmax(0,1fr)] items-center gap-4 py-1"
        :class="fact.value.length > 24 ? 'sm:col-span-2' : ''"
      >
        <dt class="truncate text-secondary" :title="fact.label">{{ fact.label }}</dt>
        <dd
          dir="auto"
          class="min-w-0 truncate font-medium"
          :class="fact.mono ? 'font-mono tabular-nums' : ''"
          :title="fact.value"
        >
          {{ fact.value }}
        </dd>
      </div>
    </dl>
    <BpmnPreview
      v-if="isBpmn && viewed.data.value?.content"
      :key="viewed.data.value.id"
      :xml="viewed.data.value.content"
      quiet
    />
  </GridRowSummary>
</template>
