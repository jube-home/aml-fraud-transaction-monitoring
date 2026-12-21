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
import { meQueryOptions } from '../auth/me'
import type { AreaRoot } from '../areaStory/types'
import AreaStory from '../components/AreaStory.vue'
import LoadingBlock from '../components/LoadingBlock.vue'
import ApiAlert from '../components/ApiAlert.vue'
import { useStoryPath } from '../composables/useStoryPath'

const { t } = useI18n()
const me = useQuery(meQueryOptions)
const { start, generation, remember } = useStoryPath()

const allowed = computed(() => me.data.value?.landlord === true)

const roots = computed<AreaRoot[]>(() => [
  {
    id: 'adminTenants',
    area: 'TenantRegistry',
    title: t('adminTenants.title'),
    singular: t('adminTenants.singular'),
    hint: t('adminTenants.hint'),
  },
])
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminTenants-page">
    <h1 class="sr-only">{{ t('nav.adminTenants') }}</h1>

    <LoadingBlock
      v-if="me.isPending.value"
      key="loading"
      :label="t('adminTenants.loading')"
      data-testid="adminTenants-loading"
    />

    <ApiAlert
      v-else-if="me.isError.value || !allowed"
      key="denied"
      kind="denied"
      data-testid="adminTenants-denied"
    >
      {{ t('adminTenants.denied') }}
    </ApiAlert>

    <AreaStory
      v-else
      :key="generation"
      :path="start"
      :title="t('nav.adminTenants')"
      :roots="roots"
      :views="{}"
      solo
      @path="remember"
    />
  </section>
</template>
