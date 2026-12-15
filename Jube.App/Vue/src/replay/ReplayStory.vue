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
import { useDirtyScope } from '../composables/useDirtyScope'
import { useDiscardAsk } from '../composables/useDiscardAsk'
import { useFormat } from '../composables/useFormat'
import type { Beat } from '../story/model'
import {
  decodeReplayAddress,
  encodeReplayAddress,
  replayApi,
  replayResultsKey,
  stateTone,
  verdictTone,
  type ReplayAddress,
} from './replayApi'
import ReplayCompare from './ReplayCompare.vue'
import ReplayRecord from './ReplayRecord.vue'
import ReplayResultRecord from './ReplayResultRecord.vue'
import ReplayStartForm from './ReplayStartForm.vue'
import ReplaysTable from './ReplaysTable.vue'

const props = defineProps<{ path?: string }>()

const emit = defineEmits<{ path: [text: string] }>()

const { t } = useI18n()
const childDirty = useDirtyScope()
const discard = useDiscardAsk()
const format = useFormat()

const address = ref<ReplayAddress>({ kind: 'list' })
const shown = ref<number | undefined>(undefined)

onMounted(() => {
  address.value = decodeReplayAddress(props.path)
})

const replayGuid = computed(() =>
  address.value.kind === 'replay' || address.value.kind === 'result'
    ? address.value.guid
    : undefined,
)

const loaded = useQuery({
  queryKey: computed(() => replayResultsKey(replayGuid.value ?? '')),
  queryFn: () => replayApi.results(replayGuid.value ?? ''),
  enabled: false,
  retry: false,
})

const beats = computed<Beat[]>(() => {
  const now = address.value

  const result: Beat[] = [
    {
      id: 'replays',
      title: t('replay.title'),
      facts:
        shown.value === undefined ? [] : [{ text: t('hierarchy.shown', { count: shown.value }) }],
    },
  ]

  if (now.kind === 'start')
    result.push({ id: 'start', title: t('replay.start'), facts: [], unsaved: true })
  if (now.kind === 'compare')
    result.push({ id: 'compare', title: t('replay.comparing'), facts: [] })
  if (now.kind !== 'replay' && now.kind !== 'result') return result

  const replay = loaded.data.value?.replay

  result.push({
    id: 'replay',
    title: t('replay.one'),
    name: replay ? format.dateTime(replay.createdDate) : undefined,
    facts: replay
      ? [{ text: t(`replay.states.${replay.statusId}`), tone: stateTone(replay.statusId) }]
      : [],
  })

  if (now.kind !== 'result') return result

  const row = loaded.data.value?.results.find((candidate) => candidate.id === now.id)

  result.push({
    id: 'result',
    title: t('replay.result.title'),
    name: row?.caseKeyValue ?? String(now.id),
    facts: row
      ? [{ text: t(`replay.verdicts.${row.verdictId}`), tone: verdictTone(row.verdictId) }]
      : [],
  })

  return result
})

function show(next: ReplayAddress): void {
  address.value = next
  emit('path', encodeReplayAddress(next))
}

async function reopen(index: number): Promise<void> {
  if (index < beats.value.length - 1 && childDirty.value && !(await discard())) return

  const beat = beats.value[index]

  if (beat?.id === 'replays') show({ kind: 'list' })
  if (beat?.id === 'replay' && replayGuid.value !== undefined)
    show({ kind: 'replay', guid: replayGuid.value })
}
</script>

<template>
  <StorySpine :beats="beats" @reopen="reopen">
    <template #default="{ beat }">
      <ReplaysTable
        v-if="beat.id === 'replays'"
        key="replays"
        @open="(guid) => show({ kind: 'replay', guid })"
        @start="show({ kind: 'start' })"
        @compare="(first, second) => show({ kind: 'compare', first, second })"
        @shown="(count) => (shown = count)"
      />

      <ReplayStartForm
        v-else-if="beat.id === 'start'"
        key="start"
        @started="show({ kind: 'list' })"
        @cancel="show({ kind: 'list' })"
      />

      <ReplayCompare
        v-else-if="beat.id === 'compare' && address.kind === 'compare'"
        :key="`compare-${address.first}-${address.second}`"
        :first="address.first"
        :second="address.second"
        @open="(guid, id) => show({ kind: 'result', guid, id })"
      />

      <ReplayRecord
        v-else-if="beat.id === 'replay' && replayGuid !== undefined"
        :key="`replay-${replayGuid}`"
        :guid="replayGuid"
        @open="(id) => show({ kind: 'result', guid: replayGuid ?? '', id })"
      />

      <ReplayResultRecord
        v-else-if="beat.id === 'result' && address.kind === 'result'"
        :key="`result-${address.id}`"
        :guid="address.guid"
        :result-id="address.id"
        @open="(id) => show({ kind: 'result', guid: replayGuid ?? '', id })"
        @back="show({ kind: 'replay', guid: replayGuid ?? '' })"
      />
    </template>
  </StorySpine>
</template>
