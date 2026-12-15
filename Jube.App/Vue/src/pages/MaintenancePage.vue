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
import { watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { OctagonPause } from 'lucide-vue-next'
import { safeReturnAddress } from '../auth/returnAddress'
import { useSessionActions } from '../auth/session'
import {
  platformHoldApi,
  platformHoldStatusKey,
  statusRefreshInterval,
} from '../platformHold/platformHoldApi'
import { notePlatformHold } from '../platformHold/platformHoldState'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const { signOut } = useSessionActions()

const status = useQuery({
  queryKey: platformHoldStatusKey,
  queryFn: () => platformHoldApi.status(),
  refetchInterval: statusRefreshInterval,
  retry: false,
  gcTime: 0,
  staleTime: 0,
})

watch(
  () => status.data.value?.held,
  (held) => {
    if (held === undefined) return

    notePlatformHold(held)

    if (!held) void router.replace(safeReturnAddress(route.query.redirect))
  },
  { immediate: true },
)
</script>

<template>
  <main
    id="main"
    class="flex min-h-screen flex-col items-center justify-center gap-4 bg-base-200 px-4 text-center text-base-content"
    data-testid="maintenance-page"
  >
    <OctagonPause class="size-12 text-warning" aria-hidden="true" />
    <h1 class="text-2xl heading-title text-primary">{{ t('maintenance.title') }}</h1>
    <p class="max-w-prose text-base-content/80">{{ t('maintenance.body') }}</p>
    <p class="text-sm text-base-content/70" role="status" data-testid="maintenance-checking">
      {{ t('maintenance.checking') }}
    </p>
    <button
      type="button"
      class="btn btn-sm btn-primary"
      data-testid="maintenance-sign-out"
      @click="signOut()"
    >
      {{ t('maintenance.signOut') }}
    </button>
  </main>
</template>
