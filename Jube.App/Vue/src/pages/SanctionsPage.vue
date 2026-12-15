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
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { useRoute, useRouter } from 'vue-router'
import { hasPermission, meQueryOptions } from '../auth/me'
import SanctionSearch from '../sanction/SanctionSearch.vue'
import { locationFromParams, locationKey, paramsFromLocation } from '../sanction/location'
import type { SanctionParams } from '../sanction/types'
import { useJoobyPageContext } from '../composables/useJoobyPageContext'
import ApiAlert from '../components/ApiAlert.vue'
import LoadingBlock from '../components/LoadingBlock.vue'

const sanctionsPermission = 29

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const me = useQuery(meQueryOptions)

const allowed = computed(() => hasPermission(me.data.value, sanctionsPermission))
const params = computed(() => paramsFromLocation(route.query))

const generation = ref(0)
let written = locationKey(params.value)

function remember(next: SanctionParams): void {
  written = locationKey(next)
  void router.push({ query: locationFromParams(next) })
}

watch(
  () => locationKey(params.value),
  (now) => {
    if (now === written) return

    written = now
    generation.value += 1
  },
)

useJoobyPageContext(() => ({ pageName: 'Sanctions', state: 'search', record: undefined }))
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="sanctions-page">
    <h1 class="sr-only">{{ t('nav.sanctions') }}</h1>

    <LoadingBlock
      v-if="me.isPending.value"
      key="loading"
      :blocks="['h-40', 'h-4 w-48']"
      :label="t('sanctions.loading')"
      data-testid="sanctions-loading"
    />

    <ApiAlert v-else-if="!allowed" key="refused" kind="denied" data-testid="sanctions-refused">
      {{ t('sanctions.refused') }}
    </ApiAlert>

    <SanctionSearch
      v-else
      :key="generation"
      :multi-part-string="params.multiPartString"
      :distance="params.distance"
      :max-distance-ratio="params.maxDistanceRatio"
      :max-coverage-ratio="params.maxCoverageRatio"
      :match-algorithm-id="params.matchAlgorithmId"
      :minimum-similarity="params.minimumSimilarity"
      :transliterate="params.transliterate"
      auto-run
      @search="remember"
    />
  </section>
</template>
