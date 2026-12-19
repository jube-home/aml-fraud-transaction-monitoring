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
import StorySpine from '../components/StorySpine.vue'
import { useFormat } from '../composables/useFormat'
import type { Beat } from '../story/model'
import {
  decodeFirstResponderAddress,
  encodeFirstResponderAddress,
  firstResponderApi,
  firstResponderInstanceKey,
  firstResponderResultsKey,
  severityLabelKey,
  severityTone,
  statusLabelKey,
  statusTone,
  type FirstResponderAddress,
} from './firstResponderApi'
import FirstResponderRecord from './FirstResponderRecord.vue'
import FirstResponderResultRecord from './FirstResponderResultRecord.vue'
import FirstResponderStartForm from './FirstResponderStartForm.vue'
import FirstRespondersTable from './FirstRespondersTable.vue'

const props = defineProps<{ path?: string }>()

const emit = defineEmits<{ path: [text: string]; threshold: [key: string] }>()

const { t } = useI18n()
const format = useFormat()

const address = ref<FirstResponderAddress>({ kind: 'list' })
const shown = ref<number | undefined>(undefined)

onMounted(() => {
  address.value = decodeFirstResponderAddress(props.path)
})

const instanceGuid = computed(() =>
  address.value.kind === 'instance' || address.value.kind === 'result'
    ? address.value.guid
    : undefined,
)

const instance = useQuery({
  queryKey: computed(() => firstResponderInstanceKey(instanceGuid.value ?? '')),
  queryFn: () => firstResponderApi.get(instanceGuid.value ?? ''),
  enabled: false,
  retry: false,
})

const results = useQuery({
  queryKey: computed(() => firstResponderResultsKey(instanceGuid.value ?? '')),
  queryFn: () => firstResponderApi.results(instanceGuid.value ?? ''),
  enabled: false,
  retry: false,
})

const beats = computed<Beat[]>(() => {
  const now = address.value

  const result: Beat[] = [
    {
      id: 'instances',
      title: t('firstResponder.title'),
      facts:
        shown.value === undefined ? [] : [{ text: t('hierarchy.shown', { count: shown.value }) }],
    },
  ]

  if (now.kind === 'start')
    result.push({ id: 'start', title: t('firstResponder.run'), facts: [], unsaved: true })
  if (now.kind !== 'instance' && now.kind !== 'result') return result

  const loaded = instance.data.value

  result.push({
    id: 'instance',
    title: t('firstResponder.one'),
    name: loaded ? format.dateTime(loaded.createdDate) : undefined,
    facts: loaded
      ? [{ text: t(statusLabelKey(loaded.statusId)), tone: statusTone(loaded.statusId) }]
      : [],
  })

  if (now.kind !== 'result') return result

  const row = results.data.value?.find((candidate) => candidate.id === now.id)

  result.push({
    id: 'result',
    title: t('firstResponder.result.title'),
    name: row?.title ?? String(now.id),
    facts: row
      ? [{ text: t(severityLabelKey(row.severityId)), tone: severityTone(row.severityId) }]
      : [],
  })

  return result
})

function show(next: FirstResponderAddress): void {
  address.value = next
  emit('path', encodeFirstResponderAddress(next))
}

function reopen(index: number): void {
  const beat = beats.value[index]

  if (beat?.id === 'instances') show({ kind: 'list' })
  if (beat?.id === 'instance' && instanceGuid.value !== undefined)
    show({ kind: 'instance', guid: instanceGuid.value })
}
</script>

<template>
  <StorySpine :beats="beats" @reopen="reopen">
    <template #default="{ beat }">
      <slot v-if="beat.id === 'instances'" name="tabs" />

      <FirstRespondersTable
        v-if="beat.id === 'instances'"
        key="instances"
        @open="(guid) => show({ kind: 'instance', guid })"
        @start="show({ kind: 'start' })"
        @shown="(count) => (shown = count)"
      />

      <FirstResponderStartForm
        v-else-if="beat.id === 'start'"
        key="start"
        @started="(guid) => show({ kind: 'instance', guid })"
        @cancel="show({ kind: 'list' })"
      />

      <FirstResponderRecord
        v-else-if="beat.id === 'instance' && instanceGuid !== undefined"
        :key="`instance-${instanceGuid}`"
        :guid="instanceGuid"
        @open="(id) => show({ kind: 'result', guid: instanceGuid ?? '', id })"
        @deleted="show({ kind: 'list' })"
      />

      <FirstResponderResultRecord
        v-else-if="beat.id === 'result' && address.kind === 'result'"
        :key="`result-${address.id}`"
        :guid="address.guid"
        :result-id="address.id"
        @back="show({ kind: 'instance', guid: instanceGuid ?? '' })"
        @threshold="(key) => emit('threshold', key)"
      />
    </template>
  </StorySpine>
</template>
