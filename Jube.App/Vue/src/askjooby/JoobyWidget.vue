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
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { storeToRefs } from 'pinia'
import { useI18n } from 'vue-i18n'
import { RouterLink } from 'vue-router'
import { Maximize2, Plus, X } from 'lucide-vue-next'
import PanelCard from '../components/PanelCard.vue'
import { useJoobyContextStore } from '../stores/joobyContext'
import { useJoobyWidgetStore } from './widgetState'
import ConversationMenu from './ConversationMenu.vue'
import JoobyChat from './JoobyChat.vue'
import { useJooby } from './useJooby'

const { t } = useI18n()
const context = useJoobyContextStore()
const { controller, offline, landlord, guard } = useJooby(() => context.serialised())
const state = controller.state
const viewing = computed(() => context.context.location.title || context.context.pageName)

const widget = useJoobyWidgetStore()
const { open } = storeToRefs(widget)
let loaded = false
const panel = ref<HTMLElement>()

function remember(id: number | null): void {
  try {
    if (id === null) localStorage.removeItem(context.storageKey())
    else localStorage.setItem(context.storageKey(), String(id))
  } catch {
    return
  }
}

function recall(): number | null {
  try {
    const stored = localStorage.getItem(context.storageKey())

    return stored ? Number(stored) : null
  } catch {
    return null
  }
}

watch(
  () => state.conversationId,
  (id) => {
    if (id !== null) remember(id)
  },
)

async function restart(): Promise<void> {
  remember(null)
  await guard(() => controller.newConversation(true))
}

async function load(): Promise<void> {
  if (loaded) return

  loaded = true

  const stored = recall()

  if (stored === null) {
    await guard(() => controller.newConversation(true))
    return
  }

  try {
    await controller.openConversation(stored, true)
  } catch {
    await restart()
  }
}

watch(
  open,
  async (isOpen) => {
    if (!isOpen) return

    void load()
    await nextTick()
    panel.value?.focus()
  },
  { immediate: true },
)

async function close(): Promise<void> {
  widget.close()
  await nextTick()
  document.getElementById('jooby-launcher')?.focus()
}

function onKeydown(event: KeyboardEvent): void {
  if (event.key === 'Escape' && open.value) void close()
}

onMounted(() => document.addEventListener('keydown', onKeydown))
onBeforeUnmount(() => document.removeEventListener('keydown', onKeydown))
</script>

<template>
  <aside
    v-show="open"
    id="jooby-widget-panel"
    ref="panel"
    tabindex="-1"
    :aria-label="t('askJooby.widgetTitle')"
    class="absolute inset-y-2 end-2 z-40 flex w-[min(32rem,calc(100%-1rem))] flex-col overflow-hidden outline-none"
    data-testid="widget-panel"
  >
    <PanelCard
      :title="t('askJooby.widgetTitle')"
      :level="2"
      compact
      fill
      flush
      class="h-full shadow-lg"
    >
      <template #actions>
        <span
          class="badge badge-ghost badge-sm min-w-0 flex-1 basis-24 justify-start truncate"
          data-testid="widget-viewing"
          >{{ t('askJooby.viewing', { page: viewing }) }}</span
        >
        <div class="ms-auto flex items-center">
          <button
            type="button"
            class="btn btn-ghost btn-sm btn-square"
            :aria-label="t('askJooby.newConversation')"
            @click="restart"
          >
            <Plus aria-hidden="true" class="size-4" />
          </button>
          <RouterLink
            v-if="state.conversationId !== null"
            key="full"
            class="btn btn-ghost btn-sm btn-square"
            :to="{ name: 'askJooby', query: { conversation: state.conversationId } }"
            :aria-label="t('askJooby.openInAskJooby')"
            data-testid="widget-open-page"
            @click="widget.close()"
          >
            <Maximize2 aria-hidden="true" class="size-4" />
          </RouterLink>
          <ConversationMenu
            :conversation-id="state.conversationId"
            :landlord="landlord"
            :visible="state.hasExchange"
          />
          <button
            type="button"
            class="btn btn-ghost btn-sm btn-square"
            :aria-label="t('askJooby.closeChat')"
            data-testid="widget-close"
            @click="close"
          >
            <X aria-hidden="true" class="size-4" />
          </button>
        </div>
      </template>
      <JoobyChat :controller="controller" :offline="offline" :attachments="false" compact />
    </PanelCard>
  </aside>
</template>
