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
import { useQuery } from '@tanstack/vue-query'
import { useRoute, useRouter } from 'vue-router'
import { meQueryOptions } from '../auth/me'
import ApiAlert from '../components/ApiAlert.vue'
import LoadingBlock from '../components/LoadingBlock.vue'
import StorySpine from '../components/StorySpine.vue'
import TabStrip from '../components/TabStrip.vue'
import { joinHubPath, splitHubPath } from '../composables/hubStoryKey'
import { useDirtyScope } from '../composables/useDirtyScope'
import { useDiscardAsk } from '../composables/useDiscardAsk'
import { useStoryPath } from '../composables/useStoryPath'
import type { Beat } from '../story/model'
import BenchmarkCompare from './BenchmarkCompare.vue'
import ModelProfilesStory from './ModelProfilesStory.vue'
import { pageTabs, tabKeys } from '../layout/pageTabs'

const keys = tabKeys(pageTabs.adminAskJoobyModelBenchmark)

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const me = useQuery(meQueryOptions)
const childDirty = useDirtyScope()
const discard = useDiscardAsk()
const { start, generation, remember } = useStoryPath()

const tabs = computed(() =>
  pageTabs.adminAskJoobyModelBenchmark.tabs.map((tab) => ({
    key: tab.key,
    label: t(tab.labelKey),
  })),
)

const compareBeats = computed<Beat[]>(() => [
  { id: 'compare', title: t('askJoobyBenchmark.title'), facts: [] },
])

const rawPath = computed(() =>
  typeof route.query.path === 'string' ? route.query.path : undefined,
)

const inStory = computed(() => {
  const hub = splitHubPath(rawPath.value)

  return (hub.section === undefined ? rawPath.value : hub.inner) !== undefined
})

const current = computed(() => keys.find((key) => key === route.query.tab) ?? keys[0])

function pathFor(inner: string | undefined): string | undefined {
  const section = splitHubPath(rawPath.value).section

  return section === undefined ? inner : joinHubPath(section, inner)
}

async function choose(key: string): Promise<void> {
  if (key === current.value) return

  if (!inStory.value && childDirty.value && !(await discard())) return

  void router.replace({ query: { ...route.query, path: pathFor(undefined), tab: key } })
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminAskJoobyModelBenchmark-page">
    <h1 class="sr-only">{{ t('askJoobyBenchmark.title') }}</h1>

    <LoadingBlock
      v-if="me.isPending.value"
      key="loading"
      :label="t('crud.loading')"
      data-testid="model-benchmark-loading"
    />

    <ApiAlert
      v-else-if="me.isError.value || !me.data.value?.landlord"
      key="denied"
      kind="denied"
      data-testid="model-benchmark-denied"
    >
      {{ t('askJoobyBenchmark.denied') }}
    </ApiAlert>

    <template v-else>
      <ModelProfilesStory
        v-if="current === 'models'"
        :key="`models-${generation}`"
        :path="start"
        @path="remember"
      >
        <template #tabs>
          <TabStrip
            :label="t('askJoobyBenchmark.title')"
            :current="current"
            :tabs="tabs"
            data-testid="model-benchmark-tabs"
            @choose="choose"
          />
        </template>
      </ModelProfilesStory>
      <StorySpine v-else :key="`compare-${generation}`" :beats="compareBeats">
        <TabStrip
          :label="t('askJoobyBenchmark.title')"
          :current="current"
          :tabs="tabs"
          data-testid="model-benchmark-tabs"
          @choose="choose"
        />
        <BenchmarkCompare />
      </StorySpine>
    </template>
  </section>
</template>
