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
import { entityRiskApi, entityRiskKey, pendingFor, tierClass } from './entityRiskApi'

const props = withDefaults(
  defineProps<{ keyName: string; keyValue: string; history?: boolean }>(),
  { history: false },
)

const { t } = useI18n()
const me = useQuery(meQueryOptions)

const may = computed(() => {
  const held = me.data.value?.permissions

  return Array.isArray(held) && held.some((id) => id === 1 || id === 18 || id === 80)
})

const enabled = computed(() => may.value && props.keyName !== '' && props.keyValue !== '')

const rating = useQuery({
  queryKey: computed(() => [...entityRiskKey, 'byKey', props.keyName, props.keyValue]),
  queryFn: () => entityRiskApi.byKey(props.keyName, props.keyValue),
  enabled,
  retry: false,
})

const requests = useQuery({
  queryKey: [...entityRiskKey, 'requests'],
  queryFn: () => entityRiskApi.requests(),
  enabled,
  retry: false,
})

const current = computed(() => rating.data.value?.current ?? null)
const pending = computed(() => pendingFor(requests.data.value ?? [], props.keyName, props.keyValue))
</script>

<template>
  <span class="inline-flex min-w-0 flex-wrap items-center gap-2" data-testid="entity-rating">
    <template v-if="enabled && rating.data.value">
      <span
        class="badge badge-sm"
        :class="current ? tierClass(current.tierId) : 'badge-ghost'"
        :title="current?.reason ?? undefined"
        data-testid="entity-rating-badge"
        >{{
          current
            ? t('entityRisk.badge', { tier: t(`entityRisk.tiers.${current.tierId}`) })
            : t('entityRisk.notRated')
        }}</span
      >
      <span
        v-if="pending"
        key="pending"
        class="badge badge-warning badge-outline badge-sm"
        data-testid="entity-rating-pending"
        >{{ t('entityRisk.waiting') }}</span
      >
      <details
        v-if="history && rating.data.value.history.length > 0"
        key="history"
        class="w-full text-xs"
        data-testid="entity-rating-history"
      >
        <summary class="cursor-pointer">{{ t('entityRisk.history') }}</summary>
        <ul class="flex flex-col gap-1 pt-2">
          <li
            v-for="entry in rating.data.value.history"
            :key="entry.version"
            class="flex flex-wrap items-center gap-2"
          >
            <span class="font-mono">{{ entry.createdDate.slice(0, 10) }}</span>
            <span class="badge badge-sm" :class="tierClass(entry.tierId)">{{
              t(`entityRisk.tiers.${entry.tierId}`)
            }}</span>
            <span class="text-base-content/70">{{ entry.createdUser }}</span>
            <span class="text-base-content/70">{{ entry.reason }}</span>
          </li>
        </ul>
      </details>
    </template>
  </span>
</template>
