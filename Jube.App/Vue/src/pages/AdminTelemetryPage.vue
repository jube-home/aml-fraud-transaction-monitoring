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
import { onBeforeRouteUpdate, useRoute, useRouter } from 'vue-router'
import { useQuery } from '@tanstack/vue-query'
import { meQueryOptions } from '../auth/me'
import CrudPanel from '../components/CrudPanel.vue'
import TabStrip from '../components/TabStrip.vue'
import LoadingBlock from '../components/LoadingBlock.vue'
import ApiAlert from '../components/ApiAlert.vue'
import { useDirtyScope } from '../composables/useDirtyScope'
import { useDiscardAsk } from '../composables/useDiscardAsk'
import { pageTabs, tabKeys } from '../layout/pageTabs'

const areas = tabKeys(pageTabs.adminTelemetry)

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const me = useQuery(meQueryOptions)

const allowed = computed(() => me.data.value?.landlord === true)

const tabs = computed(() =>
  pageTabs.adminTelemetry.tabs.map((tab) => ({ key: tab.key, label: t(tab.labelKey) })),
)

const areaOf = (value: unknown) => areas.find((area) => area === value) ?? areas[0]

const current = computed(() => areaOf(route.query.area))

const childDirty = useDirtyScope()
const discard = useDiscardAsk()

onBeforeRouteUpdate((to, from) => {
  if (!childDirty.value || areaOf(to.query.area) === areaOf(from.query.area)) return true

  return discard()
})

function choose(area: string): void {
  void router.replace({ query: { ...route.query, area } })
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminTelemetry-page">
    <h1 class="sr-only">{{ t('nav.adminTelemetry') }}</h1>

    <LoadingBlock
      v-if="me.isPending.value"
      key="loading"
      :label="t('adminTelemetry.loading')"
      data-testid="adminTelemetry-loading"
    />

    <ApiAlert
      v-else-if="me.isError.value || !allowed"
      key="denied"
      kind="denied"
      data-testid="adminTelemetry-denied"
    >
      {{ t('adminTelemetry.denied') }}
    </ApiAlert>

    <template v-else>
      <TabStrip :label="t('nav.adminTelemetry')" :current="current" :tabs="tabs" @choose="choose" />
      <CrudPanel :key="current" :area="current" :level="2" />
    </template>
  </section>
</template>
