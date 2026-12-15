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
import { Bookmark, FolderOpen, Trash2 } from 'lucide-vue-next'
import EmptyState from '../components/EmptyState.vue'
import { parseGraphAddressText } from './address'
import type { GraphExploration } from './types'

withDefaults(
  defineProps<{ explorations?: GraphExploration[]; pending?: boolean; failed?: boolean }>(),
  { explorations: undefined, pending: false, failed: false },
)

const emit = defineEmits<{
  open: [exploration: GraphExploration]
  remove: [exploration: GraphExploration]
  retry: []
}>()

const { t } = useI18n()

function seedOf(exploration: GraphExploration): { key: string; value: string } | null {
  const address = parseGraphAddressText(exploration.address ?? '')

  return address.seedKey !== '' && address.seedValue !== ''
    ? { key: address.seedKey, value: address.seedValue }
    : null
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-3" data-testid="graph-exploration-list">
    <div
      v-if="pending && !explorations"
      key="loading"
      class="skeleton h-24 w-full"
      role="status"
      :aria-label="t('graph.findings.loading')"
    ></div>
    <div
      v-else-if="failed && !explorations"
      key="failed"
      role="alert"
      class="alert alert-error alert-soft text-sm"
      data-testid="graph-explorations-failed"
    >
      <span>{{ t('graph.findings.explorationsFailed') }}</span>
      <button type="button" class="btn btn-sm" @click="emit('retry')">
        {{ t('graph.findings.retry') }}
      </button>
    </div>
    <EmptyState
      v-else-if="!explorations || explorations.length === 0"
      key="empty"
      data-testid="graph-explorations-empty"
    >
      {{ t('graph.findings.explorationsEmpty') }}
    </EmptyState>
    <ul
      v-else
      key="list"
      class="grid min-w-0 gap-3 @3xl:grid-cols-2 @6xl:grid-cols-3"
      data-testid="graph-explorations"
    >
      <li v-for="exploration in explorations" :key="exploration.id" class="flex min-w-0">
        <article
          class="card card-border card-sm w-full min-w-0 border-base-300 bg-base-100"
          :data-testid="`graph-exploration-${exploration.id}`"
        >
          <div class="card-body gap-3">
            <header class="flex min-w-0 items-start gap-3">
              <span
                class="grid size-8 shrink-0 place-items-center rounded-field bg-base-200"
                aria-hidden="true"
              >
                <Bookmark class="size-4" />
              </span>
              <div class="flex min-w-0 flex-1 flex-col">
                <h3 class="heading-title text-sm">
                  <bdi>{{ exploration.name }}</bdi>
                </h3>
                <p v-if="seedOf(exploration)" key="seed" class="flex flex-wrap gap-x-2 text-xs">
                  <span class="text-base-content/70">{{ seedOf(exploration)!.key }}</span>
                  <span dir="ltr" class="font-mono font-semibold break-all">{{
                    seedOf(exploration)!.value
                  }}</span>
                </p>
              </div>
            </header>
            <p class="text-xs text-base-content/70">
              {{ t('graph.findings.exploration.restores') }}
            </p>
            <div class="card-actions">
              <button
                type="button"
                class="btn btn-sm"
                :data-testid="`graph-exploration-open-${exploration.id}`"
                @click="emit('open', exploration)"
              >
                <FolderOpen class="size-4" aria-hidden="true" />
                {{ t('graph.findings.open') }}
              </button>
              <button
                type="button"
                class="btn btn-sm btn-ghost"
                :aria-label="
                  t('graph.findings.exploration.delete', { name: exploration.name ?? '' })
                "
                :data-testid="`graph-exploration-delete-${exploration.id}`"
                @click="emit('remove', exploration)"
              >
                <Trash2 class="size-4" aria-hidden="true" />
                {{ t('graph.findings.exploration.deleteShort') }}
              </button>
            </div>
          </div>
        </article>
      </li>
    </ul>
  </section>
</template>
