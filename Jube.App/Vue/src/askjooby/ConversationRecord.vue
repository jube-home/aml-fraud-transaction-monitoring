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
import { computed, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { Download, FileArchive, MessagesSquare } from 'lucide-vue-next'
import { meQueryOptions } from '../auth/me'
import ApiAlert from '../components/ApiAlert.vue'
import PanelCard from '../components/PanelCard.vue'
import { useBeatBack } from '../story/beatBack'
import ConversationCards from './ConversationCards.vue'
import ConversationHealthStrip from './ConversationHealthStrip.vue'
import ConversationTurns from './ConversationTurns.vue'
import { conversationWhen } from './conversationWhen'
import JoobyTranscript from './JoobyTranscript.vue'
import {
  conversationKey,
  conversationSearchApi,
  matchingTurns,
  type ConversationFilter,
  type ConversationRow,
} from './conversationSearchApi'
import { livePollMilliseconds, runStateIds } from './askJoobyRunMonitorApi'

const props = defineProps<{ conversationId: number; filter?: ConversationFilter }>()

const fileUrl = (fileId: number): string =>
  conversationSearchApi.fileUrl(props.conversationId, fileId)
const fileText = (fileId: number): Promise<string> =>
  conversationSearchApi.fileText(props.conversationId, fileId)

const emit = defineEmits<{
  back: []
  loaded: [summary: ConversationRow]
  turn: [rootRunId: number]
}>()

const { t, locale } = useI18n()

useBeatBack(() => ({
  label: t('askJoobyConversations.title'),
  testid: 'conversation-story-back',
  run: () => emit('back'),
}))

const loaded = useQuery({
  queryKey: computed(() => conversationKey(props.conversationId)),
  queryFn: () => conversationSearchApi.get(props.conversationId),
  refetchInterval: (query) =>
    query.state.data?.turns.some((turn) => turn.stateId === runStateIds.Live)
      ? livePollMilliseconds
      : false,
  retry: false,
  staleTime: 0,
})

const detail = computed(() => loaded.data.value)
const summary = computed(() => detail.value?.summary)
const matching = computed(() => matchingTurns(detail.value?.turns ?? [], props.filter))

watch(
  summary,
  (value) => {
    if (value) emit('loaded', value)
  },
  { immediate: true },
)

const me = useQuery(meQueryOptions)
const landlord = computed(() => me.data.value?.landlord === true)

const when = (value: string | null | undefined): string => conversationWhen(value, locale.value)
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminAskJoobyConversation-record">
    <ApiAlert v-if="loaded.isError.value" key="failed" data-testid="conversation-failed">
      {{ t('askJoobyConversations.record.failed') }}
    </ApiAlert>

    <div
      v-else-if="loaded.isLoading.value"
      key="loading"
      class="flex flex-col gap-3"
      role="status"
      data-testid="conversation-loading"
    >
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-24 w-full"></div>
      <div class="skeleton h-64 w-full"></div>
    </div>

    <div v-else-if="detail && summary" key="detail" class="flex min-w-0 flex-col gap-4">
      <div
        v-if="summary.deleted"
        key="deleted"
        role="status"
        class="alert alert-warning"
        data-testid="conversation-deleted"
      >
        <span>{{
          t('askJoobyConversations.deletedBy', {
            user: summary.deletedUser ?? '—',
            when: when(summary.deletedDate),
          })
        }}</span>
      </div>

      <ConversationCards :summary="summary" />

      <template v-if="detail.canReadTurns">
        <ConversationHealthStrip v-if="detail.turns.length > 0" key="strip" :turns="detail.turns" />

        <ConversationTurns
          :conversation-id="summary.id"
          :turns="detail.turns"
          :total="summary.turns"
          :matching="matching"
          @open="(rootRunId) => emit('turn', rootRunId)"
        />
      </template>

      <p
        v-if="!detail.canReadTranscript"
        key="withheld"
        role="note"
        class="text-sm text-base-content/70"
        data-testid="conversation-no-transcript"
      >
        {{ t('askJoobyConversations.record.noTranscript') }}
      </p>

      <PanelCard
        v-else
        key="transcript"
        :title="t('askJoobyConversations.record.transcript')"
        :level="2"
        :hint="t('askJoobyConversations.record.hint')"
      >
        <template #icon>
          <MessagesSquare class="size-4" />
        </template>
        <template #actions>
          <a
            class="btn btn-sm"
            :href="conversationSearchApi.transcriptUrl(summary.id)"
            data-testid="conversation-download"
          >
            <Download class="size-4" aria-hidden="true" />
            {{ t('askJooby.downloadTranscript') }}
          </a>
          <a
            v-if="landlord"
            key="audit"
            class="btn btn-sm"
            :href="conversationSearchApi.auditUrl(summary.id)"
            data-testid="conversation-audit"
          >
            <FileArchive class="size-4" aria-hidden="true" />
            {{ t('askJooby.downloadAudit') }}
          </a>
        </template>

        <p
          v-if="detail.entries.length === 0"
          key="empty"
          class="text-sm text-base-content/70"
          data-testid="conversation-empty"
        >
          {{ t('askJoobyConversations.record.empty') }}
        </p>

        <div v-else key="entries" data-testid="conversation-entries">
          <JoobyTranscript :entries="detail.entries" :file-url="fileUrl" :file-text="fileText" />
        </div>
      </PanelCard>
    </div>
  </section>
</template>
