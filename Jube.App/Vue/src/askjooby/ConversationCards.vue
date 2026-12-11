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
import { useI18n } from 'vue-i18n'
import { RouterLink } from 'vue-router'
import StatCard from '../components/StatCard.vue'
import { originClass, type ConversationRow } from './conversationSearchApi'
import { conversationWhen } from './conversationWhen'

defineProps<{ summary: ConversationRow; own?: boolean }>()

const { t, locale } = useI18n()

const when = (value: string | null | undefined): string => conversationWhen(value, locale.value)
</script>

<template>
  <div
    class="grid w-full gap-3 sm:grid-cols-2"
    :class="own ? 'lg:grid-cols-3' : 'xl:grid-cols-4'"
    data-testid="conversation-cards"
  >
    <StatCard v-if="!own" key="user" :title="t('askJoobyConversations.filters.user')" small>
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
</template>
