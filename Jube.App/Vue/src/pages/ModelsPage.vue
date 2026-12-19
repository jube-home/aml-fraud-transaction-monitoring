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
import { hasPermission, meQueryOptions } from '../auth/me'
import UnlinkedTrainedModels from '../governance/UnlinkedTrainedModels.vue'
import TabStrip from '../components/TabStrip.vue'
import { menuTree } from '../layout/menuTree'
import ModelsWaitingPanel from '../models/ModelsWaitingPanel.vue'
import ModelStory from '../models/ModelStory.vue'
import { overridePermission } from '../overrides/address'
import OverridesTab from '../overrides/OverridesTab.vue'
import { useOverridesAwaiting } from '../overrides/useOverridesAwaiting'
import { awaitingOverrides } from '../overrides/pendingScope'
import { useStoryPath } from '../composables/useStoryPath'
import { pageTabs } from '../layout/pageTabs'

const modelsPermissions = (
  menuTree.find((node) => node.key === 'models')?.permissions ?? []
).filter((permission) => permission !== overridePermission)

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const me = useQuery(meQueryOptions)
const { start, generation, remember } = useStoryPath()

const opened = computed(() => typeof route.query.path === 'string' && route.query.path !== '')
const canModels = computed(() => hasPermission(me.data.value, ...modelsPermissions))
const canOverride = computed(() => hasPermission(me.data.value, overridePermission))
const { rows: pendingOverrides } = useOverridesAwaiting(
  () => canOverride.value && hasPermission(me.data.value, 44, 45),
)

const current = computed(() => {
  if (!canOverride.value) return 'models'

  return route.query.tab === 'overrides' || !canModels.value ? 'overrides' : 'models'
})

const [modelsTab, overridesTab] = pageTabs.models.tabs

const tabs = computed(() => {
  const waiting = awaitingOverrides(pendingOverrides.value)

  return [
    ...(canModels.value ? [{ key: modelsTab.key, label: t(modelsTab.labelKey) }] : []),
    ...(canOverride.value
      ? [
          {
            key: overridesTab!.key,
            label:
              waiting > 0
                ? t('models.tabs.overridesWaiting', { count: waiting })
                : t(overridesTab!.labelKey),
          },
        ]
      : []),
  ]
})

function choose(key: string): void {
  void router.push({ name: 'models', query: key === 'overrides' ? { tab: 'overrides' } : {} })
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="models-page">
    <h1 class="sr-only">{{ t('nav.models') }}</h1>
    <ModelsWaitingPanel v-if="!opened" key="waiting" />
    <TabStrip
      v-if="!opened && tabs.length > 1"
      key="tabs"
      :label="t('nav.models')"
      :current="current"
      :tabs="tabs"
      @choose="choose"
    />
    <OverridesTab v-if="!opened && current === 'overrides'" key="overrides" />
    <ModelStory v-else-if="canModels || opened" :key="generation" :path="start" @path="remember" />
    <UnlinkedTrainedModels v-if="!opened && current === 'models'" key="unlinked" />
  </section>
</template>
