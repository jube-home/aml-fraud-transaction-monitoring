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
import { RouterLink } from 'vue-router'
import { useQuery } from '@tanstack/vue-query'
import { Download, ExternalLink } from 'lucide-vue-next'
import GridRowSummary from '../components/GridRowSummary.vue'
import PanelCard from '../components/PanelCard.vue'
import {
  conversationPeek,
  peekFacts,
  peekStats,
  type ConversationPeekContext,
} from './conversationPeek'
import {
  conversationKey,
  conversationSearchApi,
  type ConversationRow,
} from './conversationSearchApi'
import { conversationWhen } from './conversationWhen'

const props = defineProps<{ row: ConversationRow }>()

const emit = defineEmits<{ open: [conversationId: number] }>()

const { t, locale } = useI18n()

const loaded = useQuery({
  queryKey: computed(() => conversationKey(props.row.id)),
  queryFn: () => conversationSearchApi.get(props.row.id),
  retry: false,
  staleTime: 60_000,
})

const context = computed<ConversationPeekContext>(() => ({
  t,
  when: (value) => conversationWhen(value, locale.value),
}))

const peek = computed(() => conversationPeek(loaded.data.value?.entries ?? []))
const stats = computed(() =>
  loaded.data.value?.canReadTranscript ? peekStats(peek.value, context.value) : [],
)
const facts = computed(() => peekFacts(props.row, context.value))
</script>

<template>
  <GridRowSummary
    :stats="stats"
    :facts="facts"
    :loading="loaded.isPending.value"
    :failed="loaded.isError.value"
    :testid="`conversations-summary-${row.id}`"
  >
    <div
      v-if="loaded.data.value?.canReadTranscript"
      key="said"
      class="grid min-w-0 items-start gap-3 *:min-w-0 lg:grid-cols-2"
    >
      <PanelCard :title="t('askJoobyConversations.peek.asked')" compact>
        <p
          dir="auto"
          class="line-clamp-6 text-sm break-words whitespace-pre-line"
          data-testid="conversations-peek-asked"
        >
          {{ peek.asked || '—' }}
        </p>
      </PanelCard>
      <PanelCard :title="t('askJoobyConversations.peek.answered')" compact>
        <p
          v-if="peek.answered"
          key="answered"
          dir="auto"
          class="line-clamp-6 text-sm break-words whitespace-pre-line"
          data-testid="conversations-peek-answered"
        >
          {{ peek.answered }}
        </p>
        <p
          v-else
          key="none"
          class="text-sm text-base-content/70"
          data-testid="conversations-peek-none"
        >
          {{ t('askJoobyConversations.peek.noAnswer') }}
        </p>
      </PanelCard>
    </div>

    <div class="flex flex-wrap items-center gap-3">
      <RouterLink
        v-if="row.caseId !== null"
        key="case"
        class="link"
        :to="{ name: 'caseDetail', params: { caseId: row.caseId } }"
        data-testid="conversations-peek-case"
      >
        {{ t('askJoobyConversations.record.case', { id: row.caseId }) }}
      </RouterLink>
      <RouterLink
        v-if="row.processInstanceId !== null"
        key="process"
        class="link"
        :to="{ name: 'adminProcessInstance', params: { id: row.processInstanceId } }"
        data-testid="conversations-peek-process"
      >
        {{ t('askJoobyConversations.record.process', { id: row.processInstanceId }) }}
      </RouterLink>
      <div class="ms-auto flex flex-wrap items-center gap-3">
        <a
          v-if="loaded.data.value?.canReadTranscript"
          key="download"
          class="btn btn-sm"
          :href="conversationSearchApi.transcriptUrl(row.id)"
          data-testid="conversations-peek-download"
        >
          <Download class="size-4" aria-hidden="true" />
          {{ t('askJooby.downloadTranscript') }}
        </a>
        <button
          type="button"
          class="btn btn-sm btn-primary"
          data-testid="conversations-peek-open"
          @click="emit('open', row.id)"
        >
          <ExternalLink class="size-4" aria-hidden="true" />
          {{ t('crud.open') }}
        </button>
      </div>
    </div>
  </GridRowSummary>
</template>
