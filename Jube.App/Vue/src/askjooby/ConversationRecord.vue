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
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterLink } from 'vue-router'
import { useQuery } from '@tanstack/vue-query'
import { Download, MessagesSquare } from 'lucide-vue-next'
import ApiAlert from '../components/ApiAlert.vue'
import PanelCard from '../components/PanelCard.vue'
import StatCard from '../components/StatCard.vue'
import { useBeatBack } from '../story/beatBack'
import {
  conversationKey,
  conversationSearchApi,
  originClass,
  type ConversationRow,
} from './conversationSearchApi'

const props = defineProps<{ conversationId: number }>()

const emit = defineEmits<{ back: []; loaded: [summary: ConversationRow] }>()

const { t, locale } = useI18n()

useBeatBack(() => ({
  label: t('askJoobyConversations.title'),
  testid: 'conversation-story-back',
  run: () => emit('back'),
}))

const working = ref(false)

const loaded = useQuery({
  queryKey: computed(() => conversationKey(props.conversationId)),
  queryFn: () => conversationSearchApi.get(props.conversationId),
  retry: false,
  staleTime: 0,
})

const detail = computed(() => loaded.data.value)
const summary = computed(() => detail.value?.summary)

watch(
  summary,
  (value) => {
    if (value) emit('loaded', value)
  },
  { immediate: true },
)

const entries = computed(() =>
  (detail.value?.entries ?? []).filter((entry) => working.value || entry.kind === 'Message'),
)

const hidden = computed(
  () => (detail.value?.entries ?? []).filter((entry) => entry.kind !== 'Message').length,
)

function when(value: string | null | undefined): string {
  if (!value) return ''

  const date = new Date(/[zZ]|[+-]\d\d:?\d\d$/.test(value) ? value : `${value}Z`)

  return Number.isNaN(date.getTime())
    ? value
    : new Intl.DateTimeFormat(locale.value, {
        year: 'numeric',
        month: 'short',
        day: 'numeric',
        hour: '2-digit',
        minute: '2-digit',
        second: '2-digit',
      }).format(date)
}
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

      <div class="grid w-full gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard :title="t('askJoobyConversations.filters.user')" small>
          <span class="break-all" data-testid="conversation-user">{{
            summary.createdUser ?? '—'
          }}</span>
          <template #more>
            <div
              v-if="summary.runAsUser"
              key="runAs"
              class="stat-desc"
              data-testid="conversation-run-as"
            >
              {{ t('askJoobyConversations.runAs', { user: summary.runAsUser }) }}
            </div>
            <div v-if="summary.tenantName" key="tenant" class="stat-desc">
              {{ summary.tenantName }}
            </div>
          </template>
        </StatCard>
        <StatCard :title="t('askJoobyConversations.col.origin')" small>
          <span
            class="badge whitespace-nowrap"
            :class="originClass(summary.origin)"
            data-testid="conversation-origin"
            >{{ t(`askJoobyConversations.origins.${summary.origin}`) }}</span
          >
          <template #more>
            <div v-if="summary.caseId !== null" key="case" class="stat-desc">
              <RouterLink
                class="link"
                :to="{ name: 'caseDetail', params: { caseId: summary.caseId } }"
                data-testid="conversation-case"
              >
                {{ t('askJoobyConversations.record.case', { id: summary.caseId }) }}
              </RouterLink>
            </div>
            <div v-if="summary.processInstanceId !== null" key="process" class="stat-desc">
              <RouterLink
                class="link"
                :to="{ name: 'adminProcessInstance', params: { id: summary.processInstanceId } }"
                data-testid="conversation-process"
              >
                {{ t('askJoobyConversations.record.process', { id: summary.processInstanceId }) }}
              </RouterLink>
            </div>
          </template>
        </StatCard>
        <StatCard :title="t('askJoobyConversations.col.started')" small>
          <span class="text-base">{{ when(summary.createdDate) }}</span>
          <template #more>
            <div class="stat-desc">
              {{
                t('askJoobyConversations.record.lastActivity', {
                  when: when(summary.lastActivityDate),
                })
              }}
            </div>
          </template>
        </StatCard>
        <StatCard :title="t('askJoobyConversations.col.messages')" small>
          {{ summary.messages }}
          <template #more>
            <div class="stat-desc">
              {{ t('askJoobyConversations.record.turns', { count: summary.turns }) }}
            </div>
          </template>
        </StatCard>
      </div>

      <PanelCard
        :title="t('askJoobyConversations.record.transcript')"
        :level="2"
        :hint="t('askJoobyConversations.record.hint')"
      >
        <template #icon>
          <MessagesSquare class="size-4" />
        </template>
        <template #actions>
          <label v-if="hidden > 0" key="working" class="label cursor-pointer gap-2 text-sm">
            <input
              v-model="working"
              type="checkbox"
              class="toggle toggle-sm"
              data-testid="conversation-working"
            />
            {{ t('askJoobyConversations.record.working', { count: hidden }) }}
          </label>
          <a
            class="btn btn-sm"
            :href="conversationSearchApi.transcriptUrl(summary.id)"
            data-testid="conversation-download"
          >
            <Download class="size-4" aria-hidden="true" />
            {{ t('askJooby.downloadTranscript') }}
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

        <ol v-else key="entries" class="flex flex-col gap-1" data-testid="conversation-entries">
          <li v-for="(entry, index) in entries" :key="index">
            <div
              v-if="entry.kind === 'Message'"
              class="chat"
              :class="entry.role === 'User' ? 'chat-end' : 'chat-start'"
              :data-testid="`conversation-message-${entry.id}`"
            >
              <div class="chat-header">
                {{
                  entry.role === 'User'
                    ? (summary.createdUser ?? t('askJoobyConversations.record.person'))
                    : t('askJoobyConversations.record.jooby')
                }}
                <time class="text-xs opacity-70" :datetime="entry.createdDate">{{
                  when(entry.createdDate)
                }}</time>
              </div>
              <div
                class="chat-bubble max-w-[min(48rem,90%)] break-words whitespace-pre-wrap"
                dir="auto"
              >
                {{ entry.text }}
              </div>
            </div>
            <div
              v-else
              class="flex flex-wrap items-baseline gap-2 px-3 text-xs text-base-content/70"
              data-testid="conversation-activity"
            >
              <span class="badge badge-ghost badge-xs whitespace-nowrap">{{
                t(`askJoobyConversations.record.kinds.${entry.kind}`)
              }}</span>
              <span class="min-w-0 break-words whitespace-pre-wrap" dir="auto">{{
                entry.text
              }}</span>
            </div>
          </li>
        </ol>
      </PanelCard>
    </div>
  </section>
</template>
