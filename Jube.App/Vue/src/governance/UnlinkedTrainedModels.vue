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
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { ClipboardCheck } from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../auth/me'
import PanelCard from '../components/PanelCard.vue'
import { useDiscardAsk } from '../composables/useDiscardAsk'
import { governanceApi, governanceKey, type InventoryRow } from './governanceApi'
import { statusClass } from './governanceGrid'
import ModelGovernanceSubject from './ModelGovernanceSubject.vue'

const governancePermission = 6

const { t } = useI18n()
const me = useQuery(meQueryOptions)
const discard = useDiscardAsk()

const allowed = computed(() => hasPermission(me.data.value, governancePermission))

const inventory = useQuery({
  queryKey: governanceKey,
  queryFn: () => governanceApi.inventory(),
  enabled: allowed,
  staleTime: 15_000,
  retry: false,
})

const unlinked = computed<InventoryRow[]>(() =>
  (inventory.data.value ?? []).filter((row) => row.kindId === 3 && !row.parentModelGuid),
)

const chosen = ref<InventoryRow | null>(null)
const dirty = ref(false)

async function choose(row: InventoryRow): Promise<void> {
  if (row.modelGuid !== chosen.value?.modelGuid) {
    if (dirty.value && !(await discard())) return

    dirty.value = false
  }

  chosen.value = row
}
</script>

<template>
  <PanelCard
    v-if="allowed && unlinked.length > 0"
    :title="t('governance.unlinked.title')"
    :hint="t('governance.unlinked.hint')"
    :level="2"
    data-testid="unlinked-trained-models"
  >
    <template #icon>
      <ClipboardCheck class="size-4" />
    </template>
    <ul class="flex flex-col gap-2">
      <li v-for="row in unlinked" :key="row.modelGuid" class="flex flex-wrap items-center gap-2">
        <span class="font-medium">{{ row.name }}</span>
        <span class="badge badge-sm" :class="statusClass(row.reviewStatusId)">{{
          t(`governance.statuses.${row.reviewStatusId}`)
        }}</span>
        <button
          type="button"
          class="btn btn-sm btn-ghost ms-auto"
          :data-testid="`unlinked-open-${row.modelGuid}`"
          @click="choose(row)"
        >
          {{ t('governance.open') }}
        </button>
      </li>
    </ul>
    <ModelGovernanceSubject
      v-if="chosen"
      :key="chosen.modelGuid"
      class="mt-4"
      :row="chosen"
      @dirty="(value) => (dirty = value)"
    />
  </PanelCard>
</template>
