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
import { originClass, type ConversationRow } from './conversationSearchApi'
import { conversationWhen } from './conversationWhen'

defineProps<{ summary: ConversationRow }>()

const { t, locale } = useI18n()

const when = (value: string | null | undefined): string => conversationWhen(value, locale.value)
</script>

<template>
  <div
    class="flex min-w-0 flex-wrap items-center gap-x-4 gap-y-1 text-xs"
    data-testid="conversation-meta"
  >
    <span
      v-if="summary.origin !== 'User' || !summary.createdUser"
      class="badge badge-sm whitespace-nowrap"
      :class="originClass(summary.origin)"
      data-testid="conversation-origin"
      >{{ t(`askJoobyConversations.origins.${summary.origin}`) }}</span
    >
    <span data-testid="conversation-started">{{
      summary.origin === 'User' && summary.createdUser
        ? t('askJooby.startedByUser', {
            user: summary.createdUser,
            time: when(summary.createdDate),
          })
        : t('askJooby.started', { time: when(summary.createdDate) })
    }}</span>
    <span>{{
      t('askJoobyConversations.record.lastActivity', { when: when(summary.lastActivityDate) })
    }}</span>
    <span>
      {{ t('askJoobyConversations.col.messages') }}
      <span class="font-mono tabular-nums">{{ summary.messages }}</span>
    </span>
    <span>{{ t('askJoobyConversations.record.turns', { count: summary.turns }) }}</span>
    <RouterLink
      v-if="summary.caseId !== null"
      key="case"
      class="link"
      :to="{ name: 'caseDetail', params: { caseId: summary.caseId } }"
      data-testid="conversation-case"
    >
      {{ t('askJoobyConversations.record.case', { id: summary.caseId }) }}
    </RouterLink>
    <RouterLink
      v-if="summary.processInstanceId !== null"
      key="process"
      class="link"
      :to="{ name: 'adminProcessInstance', params: { id: summary.processInstanceId } }"
      data-testid="conversation-process"
    >
      {{ t('askJoobyConversations.record.process', { id: summary.processInstanceId }) }}
    </RouterLink>
  </div>
</template>
