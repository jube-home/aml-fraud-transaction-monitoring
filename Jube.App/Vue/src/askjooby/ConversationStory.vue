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
import type { Beat, FactTone } from '../story/model'
import { runKey, runMonitorApi, runStateNames } from './askJoobyRunMonitorApi'
import type { ConversationsView } from './conversationGrid'
import ConversationRecord from './ConversationRecord.vue'
import type { ConversationRow } from './conversationSearchApi'
import { decodeConversationAddress, encodeConversationAddress } from './conversationStoryPath'
import ConversationsTable from './ConversationsTable.vue'
import RunDetailPage from './RunDetailPage.vue'

const props = defineProps<{ path?: string }>()

const emit = defineEmits<{ path: [text: string] }>()

const view = defineModel<ConversationsView>('view', { required: true })

const { t } = useI18n()
const childDirty = useDirtyScope()
const discard = useDiscardAsk()

const conversationId = ref<number | undefined>(undefined)
const rootRunId = ref<number | undefined>(undefined)
const shown = ref<number | undefined>(undefined)
const opened = ref<ConversationRow | undefined>(undefined)

onMounted(() => {
  const address = decodeConversationAddress(props.path)

  conversationId.value = address?.conversationId
  rootRunId.value = address?.rootRunId
})

const run = useQuery({
  queryKey: computed(() => runKey(rootRunId.value ?? 0)),
  queryFn: () => runMonitorApi.get(rootRunId.value ?? 0),
  enabled: false,
  retry: false,
})

const stateTones: Record<number, FactTone> = {
  1: 'info',
  2: 'success',
  3: 'warning',
  4: 'neutral',
  5: 'error',
  6: 'neutral',
}

const beats = computed<Beat[]>(() => {
  const result: Beat[] = [
    {
      id: 'conversations',
      title: t('askJoobyConversations.title'),
      facts:
        shown.value === undefined ? [] : [{ text: t('hierarchy.shown', { count: shown.value }) }],
    },
  ]

  if (conversationId.value === undefined) return result

  const summary = opened.value?.id === conversationId.value ? opened.value : undefined

  result.push({
    id: 'conversation',
    title: t('askJoobyConversations.record.title'),
    name: summary?.title || String(conversationId.value),
    facts: summary
      ? [
          { text: t(`askJoobyConversations.origins.${summary.origin}`) },
          ...(summary.deleted
            ? [{ text: t('askJoobyConversations.marks.deleted'), tone: 'error' as const }]
            : []),
        ]
      : [],
  })

  if (rootRunId.value === undefined) return result

  const stateId = run.data.value?.summary.stateId

  result.push({
    id: 'run',
    title: t('askJoobyConversations.runs.one'),
    name: String(rootRunId.value),
    facts: stateId
      ? [{ text: t(`askJoobyRuns.states.${runStateNames[stateId]}`), tone: stateTones[stateId] }]
      : [],
  })

  return result
})

function show(id: number | undefined, run?: number): void {
  conversationId.value = id
  rootRunId.value = id === undefined ? undefined : run
  emit('path', encodeConversationAddress(id, rootRunId.value))
}

async function reopen(index: number): Promise<void> {
  if (index < beats.value.length - 1 && childDirty.value && !(await discard())) return

  const beat = beats.value[index]?.id

  if (beat === 'conversations') show(undefined)
  else if (beat === 'conversation') show(conversationId.value)
}
</script>

<template>
  <StorySpine :beats="beats" @reopen="reopen">
    <template #default="{ beat }">
      <ConversationsTable
        v-if="beat.id === 'conversations'"
        key="conversations"
        v-model:view="view"
        @open="(id) => show(id)"
        @shown="(count) => (shown = count)"
      />

      <ConversationRecord
        v-else-if="beat.id === 'conversation' && conversationId !== undefined"
        :key="`conversation-${conversationId}`"
        :conversation-id="conversationId"
        :filter="view.applied"
        @back="show(undefined)"
        @loaded="(summary) => (opened = summary)"
        @turn="(run) => show(conversationId, run)"
      />

      <RunDetailPage
        v-else-if="beat.id === 'run' && rootRunId !== undefined"
        :key="`run-${rootRunId}`"
        :root-run-id="rootRunId"
        @back="show(conversationId)"
      />
    </template>
  </StorySpine>
</template>
