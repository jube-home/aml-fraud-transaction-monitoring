<!--  Copyright (C) 2022-present Jube Holdings Limited.

  This file is part of Jube™ software.

  Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
  as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
  Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
  of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

  You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
  see <https://www.gnu.org/licenses/>.
 -->

<script setup vapor lang="ts">
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { useRoute, useRouter } from 'vue-router'
import { hasPermission, meQueryOptions } from '../auth/me'
import { queryKeys } from '../api/queryKeys'
import SvirfdSearch from '../svirfd/SvirfdSearch.vue'
import { svirfdApi } from '../svirfd/api'
import { remoteBlocked, tenantRemoteOff } from '../svirfd/status'
import { svirfdState } from '../svirfd/labels'
import { locationFromParams, locationKey, paramsFromLocation } from '../svirfd/location'
import { useJoobyPageContext } from '../composables/useJoobyPageContext'
import ApiAlert from '../components/ApiAlert.vue'
import LoadingBlock from '../components/LoadingBlock.vue'

const svirfdPermission = 72

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const me = useQuery(meQueryOptions)

const allowed = computed(() => hasPermission(me.data.value, svirfdPermission))
const enabled = computed(() => me.data.value?.svirfd === true)
const params = computed(() => paramsFromLocation(route.query))

const status = useQuery({
  queryKey: queryKeys.svirfdStatus(),
  queryFn: () => svirfdApi.status(),
  enabled: computed(() => allowed.value && enabled.value),
  refetchInterval: 30_000,
})

const tenantOff = computed(() => tenantRemoteOff(status.data.value))
const blocked = computed(() => status.isPending.value || remoteBlocked(status.data.value))

const stateNotice = computed(() => {
  const value = status.data.value

  if (
    !value ||
    ![
      svirfdState.starting,
      svirfdState.fellBackToRemote,
      svirfdState.stale,
      svirfdState.failed,
    ].some((id) => id === value.stateId)
  )
    return null

  const minutes = value.nextRetryAt
    ? Math.max(1, Math.ceil((new Date(value.nextRetryAt).getTime() - Date.now()) / 60_000))
    : null
  const hours = Math.max(1, Math.round((value.stalenessSeconds ?? 0) / 3600))

  const when = minutes === null ? t('svirfd.state.soon') : t('svirfd.state.in', { n: minutes })
  const age = t('svirfd.state.hours', { n: hours })

  switch (value.stateId) {
    case svirfdState.starting:
      return t('svirfd.state.Starting')
    case svirfdState.fellBackToRemote:
      return t('svirfd.state.FellBackToRemote', { when })
    case svirfdState.stale:
      return t('svirfd.state.Stale', { age })
    default:
      return t('svirfd.state.Failed', { error: value.lastError })
  }
})

const generation = ref(0)
let written = locationKey(params.value)

function remember(ip: string): void {
  written = locationKey({ ip })
  void router.push({ query: locationFromParams({ ip }) })
}

watch(
  () => locationKey(params.value),
  (now) => {
    if (now === written) return

    written = now
    generation.value += 1
  },
)

useJoobyPageContext(() => ({ pageName: 'Svirfd', state: 'search', record: undefined }))
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="svirfd-page">
    <h1 class="sr-only">{{ t('nav.svirfd') }}</h1>

    <LoadingBlock
      v-if="me.isPending.value"
      key="loading"
      :blocks="['h-40', 'h-4 w-48']"
      :label="t('svirfd.loading')"
      data-testid="svirfd-loading"
    />

    <ApiAlert v-else-if="!allowed" key="refused" kind="denied" data-testid="svirfd-refused">
      {{ t('svirfd.refused') }}
    </ApiAlert>

    <ApiAlert v-else-if="!enabled" key="disabled" kind="info" data-testid="svirfd-disabled">
      {{ t('svirfd.disabled') }}
    </ApiAlert>

    <template v-else>
      <ApiAlert v-if="stateNotice" key="state" kind="info" data-testid="svirfd-state"
        >{{ stateNotice }}
      </ApiAlert>
      <ApiAlert
        v-if="tenantOff"
        key="tenant-remote-off"
        kind="info"
        data-testid="svirfd-tenant-remote-off"
      >
        {{ t('svirfd.tenantRemoteOff') }}
      </ApiAlert>
      <dl
        v-if="status.data.value"
        class="flex flex-wrap items-center gap-2 text-sm"
        data-testid="svirfd-status"
      >
        <dt class="text-secondary">{{ t('svirfd.status.tenantRemoteLookups') }}</dt>
        <dd
          :class="['badge badge-sm', tenantOff ? 'badge-warning' : 'badge-success']"
          data-testid="svirfd-status-tenant-remote"
        >
          {{ tenantOff ? t('svirfd.no') : t('svirfd.yes') }}
        </dd>
      </dl>
      <SvirfdSearch
        :key="generation"
        :ip="params.ip"
        :remote-blocked="blocked"
        auto-run
        @search="remember"
      />
    </template>
  </section>
</template>
