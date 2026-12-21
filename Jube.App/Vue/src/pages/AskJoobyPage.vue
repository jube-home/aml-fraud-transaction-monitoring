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
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { useRoute, useRouter } from 'vue-router'
import { PanelRightClose, PanelRightOpen, Plus } from 'lucide-vue-next'
import { useHotkey } from '../hotkeys/useHotkey'
import PanelCard from '../components/PanelCard.vue'
import { joobyApi } from '../askjooby/api'
import { welcomeFor } from '../askjooby/welcome'
import { pickUnpermittedWelcome } from '../askjooby/offlineWelcome'
import { useJoobyContextStore } from '../stores/joobyContext'
import { usePanes } from '../composables/usePanes'
import ConversationMenu from '../askjooby/ConversationMenu.vue'
import ConversationMeta from '../askjooby/ConversationMeta.vue'
import ConversationList from '../askjooby/ConversationList.vue'
import JoobyChat from '../askjooby/JoobyChat.vue'
import { conversationTitlesKey, useJooby } from '../askjooby/useJooby'

const { t } = useI18n()
const context = useJoobyContextStore()

context.set({ pageName: 'AskJooby' })

const { controller, offline, unpermitted, landlord, guard } = useJooby(() => '', 'static')

const { data: stats } = useQuery({
  queryKey: ['askjooby', 'startupStats'],
  queryFn: () => joobyApi.startupStats(),
  staleTime: 5 * 60_000,
  retry: false,
  enabled: !unpermitted,
})

const welcome = computed(() =>
  unpermitted ? pickUnpermittedWelcome() : welcomeFor(stats.value, offline),
)
const state = controller.state

const panes = usePanes('askJooby', { left: false, right: false })
const picked = ref<{ id: number; title: string | null }>()
const canCreate = computed(() => state.conversationId !== null && !state.empty)

const { data: recent } = useQuery({
  queryKey: conversationTitlesKey,
  queryFn: () => joobyApi.list(''),
  retry: false,
  enabled: !unpermitted,
})

const { data: summary } = useQuery({
  queryKey: computed(() => [...conversationTitlesKey, 'summary', state.conversationId] as const),
  queryFn: () => joobyApi.summary(state.conversationId!),
  retry: false,
  enabled: computed(() => !unpermitted && state.conversationId !== null && !state.empty),
})
const shown = computed(() =>
  summary.value?.id === state.conversationId && !state.empty ? summary.value : undefined,
)

const title = computed(() => {
  const id = state.conversationId
  const listed = recent.value?.rows.find((row) => row.id === id)
  const remembered = picked.value?.id === id ? picked.value?.title : null

  return listed?.title || remembered || t('askJooby.untitled')
})

const open = (id: number, chosen: string | null): Promise<void> => {
  picked.value = { id, title: chosen }

  return guard(() => controller.openConversation(id))
}
const create = (): Promise<void> => guard(() => controller.newConversation(true))
const remove = (id: number): Promise<void> => guard(() => controller.removeConversation(id))

const route = useRoute()
const router = useRouter()
const page = ref<HTMLElement>()

async function followAddress(): Promise<void> {
  const id = Number(route.query.conversation)

  if (!Number.isInteger(id) || id <= 0) return

  await router.replace({ query: { ...route.query, conversation: undefined } })
  await open(id, null)
}

onMounted(followAddress)
watch(() => route.query.conversation, followAddress)

const paneLabel = computed(() =>
  t(panes.right.value ? 'panes.hide' : 'panes.show', { name: t('askJooby.conversations') }),
)
const newTooltip = computed(() => (canCreate.value ? '' : 'tooltip tooltip-bottom tooltip-end'))

useHotkey({
  id: 'askJooby.newConversation',
  spec: 'n',
  labelKey: 'hotkeys.askJooby.newConversation',
  groupKey: 'hotkeys.group.askJooby',
  enabled: () => canCreate.value,
  handler: () => void create(),
})
useHotkey({
  id: 'askJooby.conversations',
  spec: ']',
  labelKey: 'hotkeys.askJooby.conversations',
  groupKey: 'hotkeys.group.askJooby',
  handler: () => panes.toggleRight(),
})
useHotkey({
  id: 'askJooby.message',
  spec: '/',
  labelKey: 'hotkeys.askJooby.message',
  groupKey: 'hotkeys.group.askJooby',
  handler: () =>
    page.value?.querySelector<HTMLTextAreaElement>('[data-testid="composer-text"]')?.focus(),
})
</script>

<template>
  <section ref="page" class="flex h-full min-h-0 flex-col gap-2">
    <h1 class="sr-only">{{ t('nav.askJooby') }}</h1>
    <p
      v-if="unpermitted"
      role="note"
      class="alert alert-warning alert-soft"
      data-testid="no-permission"
    >
      {{ t('askJooby.noPermission') }}
    </p>
    <p v-else-if="offline" role="note" class="alert alert-info alert-soft" data-testid="offline">
      {{ t('askJooby.offline') }}
    </p>
    <div
      class="grid min-h-0 flex-1 gap-4"
      :class="
        panes.right.value
          ? 'grid-rows-[minmax(0,1fr)_16rem] lg:grid-cols-[minmax(0,1fr)_20rem] lg:grid-rows-[minmax(0,1fr)]'
          : 'grid-rows-[minmax(0,1fr)]'
      "
    >
      <PanelCard title="" compact fill class="min-w-0">
        <template #actions>
          <h2
            class="min-w-0 flex-1 basis-40 truncate text-sm heading-title"
            data-testid="conversation-title"
          >
            {{ title }}
          </h2>
          <span
            :class="newTooltip"
            :data-tip="canCreate ? undefined : t('askJooby.newConversationUnavailable')"
          >
            <button
              type="button"
              class="btn btn-ghost btn-sm gap-2"
              :disabled="!canCreate"
              :aria-label="t('askJooby.newConversation')"
              data-testid="new-conversation"
              @click="create"
            >
              <Plus aria-hidden="true" class="size-4" />
              <span class="hidden sm:inline">{{ t('askJooby.newConversation') }}</span>
            </button>
          </span>
          <button
            type="button"
            class="btn btn-ghost btn-sm gap-2"
            :aria-expanded="panes.right.value"
            :aria-label="paneLabel"
            data-testid="pane-toggle-right"
            @click="panes.toggleRight"
          >
            <PanelRightClose
              v-if="panes.right.value"
              key="close"
              aria-hidden="true"
              class="size-4"
            />
            <PanelRightOpen v-else key="open" aria-hidden="true" class="size-4" />
            <span class="hidden sm:inline">{{ paneLabel }}</span>
          </button>
          <ConversationMenu
            :conversation-id="state.conversationId"
            :landlord="landlord"
            :visible="state.hasExchange"
          />
        </template>
        <ConversationMeta v-if="shown" key="meta" :summary="shown" />
        <JoobyChat
          class="min-h-0 flex-1"
          :controller="controller"
          :offline="offline"
          :attachments="true"
          :welcome="welcome"
        />
      </PanelCard>
      <PanelCard
        v-if="panes.right.value"
        key="conversations"
        :title="t('askJooby.conversations')"
        :level="2"
        compact
        fill
        data-testid="conversation-pane"
      >
        <ConversationList
          class="min-h-0 flex-1"
          :selected-id="state.conversationId"
          :disabled="unpermitted"
          @select="open"
          @remove="remove"
        />
      </PanelCard>
    </div>
  </section>
</template>
