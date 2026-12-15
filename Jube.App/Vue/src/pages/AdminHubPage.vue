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
import { computed, defineAsyncComponent, ref, watch, type Component } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { useQuery } from '@tanstack/vue-query'
import { ShieldAlert } from 'lucide-vue-next'
import { meQueryOptions } from '../auth/me'
import HubDeck from '../components/HubDeck.vue'
import HubSection from '../components/HubSection.vue'
import HubTile from '../components/HubTile.vue'
import StorySpine from '../components/StorySpine.vue'
import { joinHubPath, splitHubPath, type HubStory } from '../composables/hubStoryKey'
import { useDirtyScope } from '../composables/useDirtyScope'
import { useDiscardAsk } from '../composables/useDiscardAsk'
import { useStoryPath } from '../composables/useStoryPath'
import { adminCardKinds, adminHubs } from '../layout/adminHubs'
import { visibleCards } from '../layout/menu'
import type { Beat } from '../story/model'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const me = useQuery(meQueryOptions)
const childDirty = useDirtyScope()
const discard = useDiscardAsk()
const { start, generation, remember } = useStoryPath()

const pages: Record<string, Component> = {
  preservation: defineAsyncComponent(() => import('./AdminPreservationPage.vue')),
  erasure: defineAsyncComponent(() => import('../erasure/ErasurePage.vue')),
  entityRisk: defineAsyncComponent(() => import('../entityRisk/EntityRiskPage.vue')),
  queue: defineAsyncComponent(() => import('../queue/QueuePage.vue')),
  sanctionsLoader: defineAsyncComponent(() => import('./AdminSanctionsLoaderPage.vue')),
  platformHold: defineAsyncComponent(() => import('../platformHold/PlatformHoldPage.vue')),
  telemetry: defineAsyncComponent(() => import('./AdminTelemetryPage.vue')),
}

const stories: Record<string, Component> = {
  tenants: defineAsyncComponent(() => import('./AdminTenantsPage.vue')),
  security: defineAsyncComponent(() => import('./AdminSecurityPage.vue')),
  environmentSettings: defineAsyncComponent(
    () => import('../environmentSettings/EnvironmentSettingsPage.vue'),
  ),
  firstResponder: defineAsyncComponent(() => import('../firstResponder/FirstResponderPage.vue')),
  askJoobyModelBenchmark: defineAsyncComponent(
    () => import('../askJoobyBenchmark/ModelBenchmarkPage.vue'),
  ),
  performance: defineAsyncComponent(() => import('./AdminPerformancePage.vue')),
  graphs: defineAsyncComponent(() => import('./AdminGraphsPage.vue')),
  replay: defineAsyncComponent(() => import('../replay/ReplayPage.vue')),
  askJoobySettings: defineAsyncComponent(() => import('../askjooby/AskJoobySettingsPage.vue')),
  askJoobyConversations: defineAsyncComponent(
    () => import('../askjooby/ConversationSearchPage.vue'),
  ),
}

const hub = computed(() => adminHubs.find((candidate) => candidate.key === route.meta.hub))
const cards = computed(() => (hub.value ? visibleCards(hub.value, me.data.value) : []))
const groups = computed(() =>
  adminCardKinds
    .map((kind) => ({ kind, cards: cards.value.filter((card) => card.kind === kind) }))
    .filter((group) => group.cards.length > 0),
)

const ordered = computed(() => groups.value.flatMap((group) => group.cards))

const headed = computed(() => cards.value.length > 5 && groups.value.length > 1)

function known(key: string | undefined): string | undefined {
  return key !== undefined && (key in pages || key in stories) ? key : undefined
}

const section = ref<string | undefined>(known(splitHubPath(start.value).section))
const inner = computed(
  () => splitHubPath(typeof route.query.path === 'string' ? route.query.path : undefined).inner,
)

watch(generation, () => {
  section.value = known(splitHubPath(start.value).section)
})

const card = computed(() => hub.value?.cards.find((candidate) => candidate.key === section.value))
const story = computed(() => (card.value ? stories[card.value.key] : undefined))
const page = computed(() => (card.value ? pages[card.value.key] : undefined))

const entry = computed<Beat>(() => ({
  id: 'hub',
  title: hub.value ? t(hub.value.labelKey) : '',
  facts: [],
}))

const beats = computed<Beat[]>(() =>
  card.value
    ? [entry.value, { id: `section:${card.value.key}`, title: t(card.value.labelKey), facts: [] }]
    : [entry.value],
)

function toTiles(): void {
  section.value = undefined
  remember('')
}

async function leave(): Promise<void> {
  if (childDirty.value && !(await discard())) return

  toTiles()
}

const hosted: HubStory = {
  lead: () => [entry.value],
  reopen: (index) => {
    if (index === 0) void leave()
  },
  inner: () => inner.value,
  write: (text) => {
    if (section.value !== undefined) remember(joinHubPath(section.value, text))
  },
}

function open(key: string, routeName: string): void {
  if (known(key) !== undefined) {
    section.value = key
    remember(joinHubPath(key, undefined))

    return
  }

  void router.push({ name: routeName })
}

function reopen(index: number): void {
  if (index === 0) void leave()
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminHub-page">
    <h1 v-if="hub && !card" class="sr-only">{{ t(hub.labelKey) }}</h1>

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
      v-else-if="cards.length === 0 && !card"
      key="denied"
      role="alert"
      class="alert alert-error"
      data-testid="adminHub-denied"
    >
      <ShieldAlert class="size-5" aria-hidden="true" />
      <span>{{ t('adminHub.denied') }}</span>
    </div>

    <HubSection v-else-if="card && story" :key="card.key" :story="hosted">
      <component :is="story" />
    </HubSection>

    <StorySpine v-else :key="generation" :beats="beats" @reopen="reopen">
      <template #default>
        <component :is="page" v-if="card && page" />

        <HubDeck v-else key="deck">
          <div
            v-if="!headed"
            class="grid grid-cols-[repeat(auto-fill,minmax(17rem,1fr))] gap-2"
            data-testid="adminHub-tiles"
          >
            <HubTile
              v-for="item in ordered"
              :key="item.key"
              :id="item.key"
              :label="t(item.labelKey)"
              :meta="t(item.hintKey)"
              :icon="item.icon"
              @open="open(item.key, item.routeName)"
            />
          </div>

          <div v-else class="flex flex-col gap-4">
            <section
              v-for="group in groups"
              :key="group.kind"
              :aria-labelledby="headed ? `adminHub-kind-${group.kind}` : undefined"
              :data-testid="`adminHub-group-${group.kind}`"
            >
              <h2
                v-if="headed"
                :id="`adminHub-kind-${group.kind}`"
                class="mb-2 text-sm font-semibold text-secondary"
              >
                {{ t(`adminHub.kinds.${group.kind}`) }}
              </h2>
              <div class="grid grid-cols-[repeat(auto-fill,minmax(17rem,1fr))] gap-2">
                <HubTile
                  v-for="item in group.cards"
                  :key="item.key"
                  :id="item.key"
                  :label="t(item.labelKey)"
                  :meta="t(item.hintKey)"
                  :icon="item.icon"
                  @open="open(item.key, item.routeName)"
                />
              </div>
            </section>
          </div>
        </HubDeck>
      </template>
    </StorySpine>
  </section>
</template>
