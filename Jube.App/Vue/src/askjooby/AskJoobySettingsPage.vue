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
import { hasPermission, meQueryOptions } from '../auth/me'
import ApiAlert from '../components/ApiAlert.vue'
import LoadingBlock from '../components/LoadingBlock.vue'
import TabStrip from '../components/TabStrip.vue'
import { useDirtyScope } from '../composables/useDirtyScope'
import { useDiscardAsk } from '../composables/useDiscardAsk'
import { joinHubPath, splitHubPath } from '../composables/hubStoryKey'
import { useStoryPath } from '../composables/useStoryPath'
import AskJoobySettingsStory from './AskJoobySettingsStory.vue'
import { readSettingsPermission, writeSettingsPermission } from './askJoobySettingsApi'
import PromptAdditionsStory from './PromptAdditionsStory.vue'
import { pageTabs, tabKeys } from '../layout/pageTabs'

const keys = tabKeys(pageTabs.adminAskJoobySettings)

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const me = useQuery(meQueryOptions)
const childDirty = useDirtyScope()
const discard = useDiscardAsk()
const { start, generation, remember } = useStoryPath()

const allowed = computed(
  () =>
    hasPermission(me.data.value, readSettingsPermission) ||
    hasPermission(me.data.value, writeSettingsPermission),
)

const tabs = computed(() =>
  pageTabs.adminAskJoobySettings.tabs.map((tab) => ({ key: tab.key, label: t(tab.labelKey) })),
)

const inStory = computed(() => {
  const raw = typeof route.query.path === 'string' ? route.query.path : undefined
  const hub = splitHubPath(raw)

  return (hub.section === undefined ? raw : hub.inner) !== undefined
})

const current = computed(() => keys.find((key) => key === route.query.tab) ?? keys[0])

async function choose(key: string): Promise<void> {
  if (key === current.value) return

  if (!inStory.value && childDirty.value && !(await discard())) return

  const raw = typeof route.query.path === 'string' ? route.query.path : undefined
  const section = splitHubPath(raw).section
  const path = section === undefined ? undefined : joinHubPath(section, undefined)

  void router.replace({ query: { ...route.query, path, tab: key } })
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminAskJoobySettings-page">
    <h1 class="sr-only">{{ t('askJoobySettings.title') }}</h1>

    <LoadingBlock
      v-if="me.isPending.value"
      key="loading"
      :label="t('crud.loading')"
      data-testid="settings-loading"
    />

    <ApiAlert v-else-if="!allowed" key="denied" kind="denied" data-testid="settings-denied">
      {{ t('askJoobySettings.denied') }}
    </ApiAlert>

    <template v-else>
      <AskJoobySettingsStory
        v-if="current === 'settings'"
        :key="`settings-${generation}`"
        :path="start"
        @path="remember"
      >
        <template #tabs>
          <TabStrip
            :label="t('askJoobySettings.title')"
            :current="current"
            :tabs="tabs"
            data-testid="settings-tabs"
            @choose="choose"
          />
        </template>
      </AskJoobySettingsStory>
      <PromptAdditionsStory v-else :key="`additions-${generation}`" :path="start" @path="remember">
        <template #tabs>
          <TabStrip
            :label="t('askJoobySettings.title')"
            :current="current"
            :tabs="tabs"
            data-testid="settings-tabs"
            @choose="choose"
          />
        </template>
      </PromptAdditionsStory>
    </template>
  </section>
</template>
