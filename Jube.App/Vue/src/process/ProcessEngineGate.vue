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
import { computed, defineAsyncComponent, type Component } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'
import { useQuery } from '@tanstack/vue-query'
import { Workflow } from 'lucide-vue-next'
import { meQueryOptions } from '../auth/me'
import ProcessEngineOff from './ProcessEngineOff.vue'

const props = defineProps<{ page: () => Promise<{ default: Component }> }>()

const { t } = useI18n()
const route = useRoute()
const me = useQuery(meQueryOptions)
const Page = computed(() => defineAsyncComponent(props.page))
</script>

<template>
  <section
    v-if="me.data.value?.processEngine === false"
    class="flex min-w-0 flex-col gap-4"
    data-testid="process-engine-gate"
  >
    <h1 class="flex items-center gap-2 text-lg font-semibold">
      <Workflow class="size-4" aria-hidden="true" />
      {{ t(String(route.meta.titleKey)) }}
    </h1>
    <ProcessEngineOff />
  </section>
  <component :is="Page" v-else-if="me.data.value !== undefined" />
</template>
