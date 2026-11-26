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
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useInfiniteQuery } from '@tanstack/vue-query'
import { Plus, Search, Trash2 } from 'lucide-vue-next'
import { joobyApi } from './api'
import { relativeTime } from './format'
import { conversationsKey } from './useJooby'

const props = defineProps<{ selectedId: number | null; canCreate: boolean; disabled?: boolean }>()
const emit = defineEmits<{ select: [id: number]; create: []; remove: [id: number] }>()

const { t, locale } = useI18n()
const search = ref('')
const debounced = ref('')
const pendingDelete = ref<number>()
const dialog = ref<HTMLDialogElement>()
const list = ref<HTMLElement>()
const sentinel = ref<HTMLElement>()

let timer: ReturnType<typeof setTimeout> | undefined
let observer: IntersectionObserver | undefined

watch(search, (value) => {
  clearTimeout(timer)
  timer = setTimeout(() => {
    debounced.value = value.trim()
  }, 250)
})

const loaded = useInfiniteQuery({
  queryKey: computed(() => [...conversationsKey, debounced.value] as const),
  queryFn: ({ pageParam }) => joobyApi.list(debounced.value, pageParam),
  initialPageParam: '',
  getNextPageParam: (last) => (last.hasMore && last.nextCursor ? last.nextCursor : undefined),
  staleTime: 0,
  enabled: !props.disabled,
})

const conversations = computed(() => (loaded.data.value?.pages ?? []).flatMap((page) => page.rows))

function older(): void {
  if (loaded.hasNextPage.value && !loaded.isFetchingNextPage.value) void loaded.fetchNextPage()
}

watch(sentinel, (element) => {
  observer?.disconnect()
  observer = undefined

  if (!element || typeof IntersectionObserver === 'undefined') return

  observer = new IntersectionObserver(
    (entries) => {
      if (entries.some((entry) => entry.isIntersecting)) older()
    },
    { root: list.value, rootMargin: '200px' },
  )
  observer.observe(element)
})

watch(
  () => loaded.data.value?.pages.length,
  () => {
    const element = sentinel.value
    const root = list.value

    if (!element || !root || root.clientHeight === 0) return

    if (element.getBoundingClientRect().top <= root.getBoundingClientRect().bottom + 200) older()
  },
  { flush: 'post' },
)

onBeforeUnmount(() => {
  clearTimeout(timer)
  observer?.disconnect()
})

function askDelete(id: number): void {
  pendingDelete.value = id
  dialog.value?.showModal()
}

function confirmDelete(): void {
  if (pendingDelete.value !== undefined) emit('remove', pendingDelete.value)

  dialog.value?.close()
}
</script>

<template>
  <section
    :aria-label="t('askJooby.conversations')"
    class="flex h-full min-h-0 flex-col gap-3 rounded-box border border-base-300 bg-base-100 p-3"
  >
    <button
      type="button"
      class="btn btn-primary btn-sm"
      :disabled="!props.canCreate"
      data-testid="new-conversation"
      @click="emit('create')"
    >
      <Plus aria-hidden="true" class="size-4" />
      {{ t('askJooby.newConversation') }}
    </button>
    <label class="input input-sm w-full">
      <Search aria-hidden="true" class="size-4 opacity-70" />
      <input
        v-model="search"
        type="search"
        class="grow"
        :placeholder="t('askJooby.searchConversations')"
        :aria-label="t('askJooby.searchConversations')"
      />
    </label>
    <ul
      ref="list"
      class="menu min-h-0 w-full flex-1 flex-nowrap overflow-y-auto p-0"
      data-testid="conversations"
    >
      <li v-for="conversation in conversations" :key="conversation.id">
        <div class="flex items-center gap-1 p-0">
          <button
            type="button"
            class="flex min-w-0 flex-1 flex-col items-start gap-0 px-3 py-2 text-start"
            :class="{
              'menu-active bg-base-200! font-semibold text-base-content!':
                conversation.id === props.selectedId,
            }"
            :aria-current="conversation.id === props.selectedId ? 'true' : undefined"
            @click="emit('select', conversation.id)"
          >
            <span class="w-full truncate">{{ conversation.title || t('askJooby.untitled') }}</span>
            <span class="badge badge-ghost badge-xs font-mono">{{
              relativeTime(conversation.updatedDate ?? conversation.createdDate, Date.now(), locale)
            }}</span>
          </button>
          <button
            type="button"
            class="btn btn-ghost btn-xs btn-square"
            :aria-label="t('askJooby.deleteConversation')"
            @click="askDelete(conversation.id)"
          >
            <Trash2 aria-hidden="true" class="size-4" />
          </button>
        </div>
      </li>
      <li
        v-if="loaded.isSuccess.value && conversations.length === 0 && debounced !== ''"
        key="none"
        class="px-3 py-2 text-sm text-base-content/70"
        data-testid="conversations-none"
      >
        {{ t('askJooby.noConversationsFound') }}
      </li>
      <li
        v-if="loaded.hasNextPage.value"
        key="older"
        ref="sentinel"
        data-testid="conversations-older"
      >
        <button
          type="button"
          class="btn btn-ghost btn-sm w-full"
          :disabled="loaded.isFetchingNextPage.value"
          @click="older"
        >
          <span
            v-if="loaded.isFetchingNextPage.value"
            class="loading loading-spinner loading-xs"
            aria-hidden="true"
          ></span>
          {{ t('askJooby.olderConversations') }}
        </button>
      </li>
    </ul>
    <dialog ref="dialog" class="modal">
      <div class="modal-box">
        <h2 class="text-lg font-semibold">{{ t('askJooby.deleteTitle') }}</h2>
        <p class="py-4">{{ t('askJooby.deleteBody') }}</p>
        <div class="modal-action">
          <form method="dialog" class="flex gap-2">
            <button class="btn btn-sm">{{ t('askJooby.cancel') }}</button>
            <button
              type="button"
              class="btn btn-error btn-sm"
              data-testid="confirm-delete"
              @click="confirmDelete"
            >
              {{ t('askJooby.delete') }}
            </button>
          </form>
        </div>
      </div>
      <form method="dialog" class="modal-backdrop">
        <button>{{ t('askJooby.cancel') }}</button>
      </form>
    </dialog>
  </section>
</template>
