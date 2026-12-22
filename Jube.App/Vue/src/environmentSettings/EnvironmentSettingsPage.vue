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
import { useQuery } from '@tanstack/vue-query'
import { meQueryOptions } from '../auth/me'
import ApiAlert from '../components/ApiAlert.vue'
import { useStoryPath } from '../composables/useStoryPath'
import EnvironmentSettingsStory from './EnvironmentSettingsStory.vue'

const { t } = useI18n()
const me = useQuery(meQueryOptions)
const { start, generation, remember } = useStoryPath()
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminEnvironmentSettings-page">
    <h1 class="sr-only">{{ t('environmentSettings.title') }}</h1>

    <div
      v-if="me.isPending.value"
      key="loading"
      class="flex flex-col gap-3"
      role="status"
      data-testid="environment-settings-loading"
    >
      <span class="sr-only">{{ t('environmentSettings.loading') }}</span>
      <div class="skeleton h-10 w-full"></div>
      <div class="skeleton h-48 w-full"></div>
    </div>

    <ApiAlert
      v-else-if="me.isError.value || !me.data.value?.landlord"
      key="denied"
      kind="denied"
      data-testid="environment-settings-denied"
    >
      {{ t('environmentSettings.denied') }}
    </ApiAlert>

    <EnvironmentSettingsStory v-else :key="`story-${generation}`" :path="start" @path="remember" />
  </section>
</template>
