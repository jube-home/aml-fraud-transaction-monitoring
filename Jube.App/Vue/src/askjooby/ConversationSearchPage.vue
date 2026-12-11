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
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { ShieldAlert } from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../auth/me'
import { useStoryPath } from '../composables/useStoryPath'
import { conversationsPermissions, emptyFilter } from './conversationSearchApi'
import type { ConversationsView } from './conversationGrid'
import ConversationStory from './ConversationStory.vue'

const { t } = useI18n()
const me = useQuery(meQueryOptions)
const { start, generation, remember } = useStoryPath()

const allowed = computed(() =>
  conversationsPermissions.some((permission) => hasPermission(me.data.value, permission)),
)

const view = ref<ConversationsView>({ applied: { ...emptyFilter }, cursors: [null] })
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminAskJoobyConversations-page">
    <h1 class="sr-only">{{ t('askJoobyConversations.title') }}</h1>

    <div
      v-if="me.isPending.value"
      key="loading"
      class="flex flex-col gap-3"
      role="status"
      data-testid="conversations-loading"
    >
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-32 w-full"></div>
      <div class="skeleton h-64 w-full"></div>
    </div>

    <div
      v-else-if="me.isSuccess.value && !allowed"
      key="denied"
      role="alert"
      class="alert alert-error"
      data-testid="conversations-denied"
    >
      <ShieldAlert class="size-5" aria-hidden="true" />
      <span>{{ t('askJoobyConversations.denied') }}</span>
    </div>

    <ConversationStory
      v-else-if="allowed"
      :key="generation"
      v-model:view="view"
      :path="start"
      @path="remember"
    />
  </section>
</template>
