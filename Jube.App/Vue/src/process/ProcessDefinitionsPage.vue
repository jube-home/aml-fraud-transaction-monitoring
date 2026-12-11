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
import { hasPermission, meQueryOptions } from '../auth/me'
import { useStoryPath } from '../composables/useStoryPath'
import { approvePermission, authorPermission } from './processApi'
import { encodeProcessAddress } from './story/processStoryPath'
import ProcessStory from './story/ProcessStory.vue'
import ProcessWaitingPanel from './story/ProcessWaitingPanel.vue'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const me = useQuery(meQueryOptions)
const { start, generation, remember } = useStoryPath()

const allowed = computed(() => {
  const path = typeof route.query.path === 'string' ? route.query.path : ''

  if (path === '')
    return hasPermission(me.data.value, authorPermission, approvePermission, 82, 85, 86)

  if (path.startsWith('section:') && path !== 'section:definitions') return true

  return hasPermission(me.data.value, authorPermission, approvePermission)
})
const entry = computed(() => start.value)
const ownsHeading = computed(
  () =>
    typeof route.query.path !== 'string' ||
    !route.query.path.startsWith('section:') ||
    route.query.path === 'section:definitions',
)
const atList = computed(() => route.query.path === 'section:definitions')

function review(definitionId: number, versionId: number | undefined): void {
  void router.replace({
    query: {
      ...route.query,
      path: encodeProcessAddress({
        definitionId,
        branch: 'versions',
        versionId,
        instanceId: undefined,
      }),
    },
  })
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminProcesses-page">
    <h1 v-if="ownsHeading" class="sr-only">{{ t('process.title') }}</h1>

    <div
      v-if="me.isPending.value"
      key="loading"
      class="flex flex-col gap-3"
      role="status"
      data-testid="process-loading"
    >
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-10 w-full"></div>
      <div class="skeleton h-48 w-full"></div>
    </div>

    <div
      v-else-if="me.isError.value || !allowed"
      key="denied"
      role="alert"
      class="alert alert-error"
      data-testid="process-denied"
    >
      <ShieldAlert class="size-5" aria-hidden="true" />
      <span>{{ t('process.denied') }}</span>
    </div>

    <template v-else>
      <ProcessWaitingPanel v-if="atList" @open="review" />
      <ProcessStory :key="generation" :path="entry" @path="remember" />
    </template>
  </section>
</template>
