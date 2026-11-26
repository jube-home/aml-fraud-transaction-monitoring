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
import { useRoute, useRouter } from 'vue-router'
import { useQuery } from '@tanstack/vue-query'
import { ShieldAlert } from 'lucide-vue-next'
import { meQueryOptions } from '../auth/me'
import HubDeck from '../components/HubDeck.vue'
import HubTile from '../components/HubTile.vue'
import { adminCardKinds, adminHubs } from '../layout/adminHubs'
import { visibleCards } from '../layout/menu'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const me = useQuery(meQueryOptions)

const hub = computed(() => adminHubs.find((candidate) => candidate.key === route.meta.hub))
const cards = computed(() => (hub.value ? visibleCards(hub.value, me.data.value) : []))
const groups = computed(() =>
  adminCardKinds
    .map((kind) => ({ kind, cards: cards.value.filter((card) => card.kind === kind) }))
    .filter((group) => group.cards.length > 0),
)

function open(routeName: string): void {
  void router.push({ name: routeName })
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminHub-page">
    <h1 v-if="hub" class="flex items-center gap-2 text-lg font-semibold">
      <component :is="hub.icon" class="size-5" aria-hidden="true" />
      {{ t(hub.labelKey) }}
    </h1>
    <p v-if="hub" class="text-sm text-secondary">{{ t(hub.hintKey) }}</p>

    <div
      v-if="me.isPending.value"
      key="loading"
      class="flex flex-col gap-2"
      role="status"
      data-testid="adminHub-loading"
    >
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-12 w-full"></div>
      <div class="skeleton h-12 w-full"></div>
    </div>

    <div
      v-else-if="cards.length === 0"
      key="denied"
      role="alert"
      class="alert alert-error"
      data-testid="adminHub-denied"
    >
      <ShieldAlert class="size-5" aria-hidden="true" />
      <span>{{ t('adminHub.denied') }}</span>
    </div>

    <HubDeck v-else key="deck">
      <div class="flex flex-col gap-4">
        <section
          v-for="group in groups"
          :key="group.kind"
          :aria-labelledby="`adminHub-kind-${group.kind}`"
          :data-testid="`adminHub-group-${group.kind}`"
        >
          <h2 :id="`adminHub-kind-${group.kind}`" class="mb-2 text-sm font-semibold text-secondary">
            {{ t(`adminHub.kinds.${group.kind}`) }}
          </h2>
          <div class="grid grid-cols-[repeat(auto-fill,minmax(17rem,1fr))] gap-2">
            <HubTile
              v-for="card in group.cards"
              :key="card.key"
              :id="card.key"
              :label="t(card.labelKey)"
              :meta="t(card.hintKey)"
              :icon="card.icon"
              @open="open(card.routeName)"
            />
          </div>
        </section>
      </div>
    </HubDeck>
  </section>
</template>
