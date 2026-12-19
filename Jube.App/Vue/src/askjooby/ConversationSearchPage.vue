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
import { hasPermission, meQueryOptions } from '../auth/me'
import { useStoryPath } from '../composables/useStoryPath'
import { conversationsPermissions, emptyFilter } from './conversationSearchApi'
import type { ConversationsView } from './conversationGrid'
import ConversationStory from './ConversationStory.vue'
import LoadingBlock from '../components/LoadingBlock.vue'
import ApiAlert from '../components/ApiAlert.vue'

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

    <LoadingBlock
      v-if="me.isPending.value"
      key="loading"
      :blocks="['h-32', 'h-64']"
      :label="t('crud.loading')"
      data-testid="conversations-loading"
    />

    <ApiAlert
      v-else-if="me.isSuccess.value && !allowed"
      key="denied"
      kind="denied"
      data-testid="conversations-denied"
    >
      {{ t('askJoobyConversations.denied') }}
    </ApiAlert>

    <ConversationStory
      v-else-if="allowed"
      :key="generation"
      v-model:view="view"
      :path="start"
      @path="remember"
    />
  </section>
</template>
