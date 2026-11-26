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
import StorySpine from '../components/StorySpine.vue'
import type { Beat } from '../story/model'
import type { ConversationsView } from './conversationGrid'
import ConversationRecord from './ConversationRecord.vue'
import type { ConversationRow } from './conversationSearchApi'
import { decodeConversationAddress, encodeConversationAddress } from './conversationStoryPath'
import ConversationsTable from './ConversationsTable.vue'

const props = defineProps<{ path?: string }>()

const emit = defineEmits<{ path: [text: string] }>()

const view = defineModel<ConversationsView>('view', { required: true })

const { t } = useI18n()

const conversationId = ref<number | undefined>(undefined)
const shown = ref<number | undefined>(undefined)
const opened = ref<ConversationRow | undefined>(undefined)

onMounted(() => {
  conversationId.value = decodeConversationAddress(props.path)
})

const beats = computed<Beat[]>(() => {
  const result: Beat[] = [
    {
      id: 'conversations',
      title: t('askJoobyConversations.title'),
      facts:
        shown.value === undefined ? [] : [{ text: t('hierarchy.total', { count: shown.value }) }],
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

  return result
})

function show(id: number | undefined): void {
  conversationId.value = id
  emit('path', encodeConversationAddress(id))
}

function reopen(index: number): void {
  if (beats.value[index]?.id === 'conversations') show(undefined)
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
        @back="show(undefined)"
        @loaded="(summary) => (opened = summary)"
      />
    </template>
  </StorySpine>
</template>
