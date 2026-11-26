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
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { ClipboardCheck, TriangleAlert } from 'lucide-vue-next'
import DataGrid from '../components/DataGrid.vue'
import FieldHelp from '../components/FieldHelp.vue'
import PanelCard from '../components/PanelCard.vue'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import { useToasts } from '../stores/toasts'
import {
  governanceApi,
  governanceKey,
  maximumOwner,
  maximumText,
  statementReady,
  type InventoryRow,
} from './governanceApi'
import { inventoryColumns } from './governanceGrid'
import { queryKeys } from '../api/queryKeys'

const { t, locale } = useI18n()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()

const direction = computed(() => directionFor(locale.value))
const toasts = useToasts()
const client = useQueryClient()

const inventory = useQuery({
  queryKey: governanceKey,
  queryFn: () => governanceApi.inventory(),
  staleTime: 15_000,
  retry: false,
})

const editing = ref<InventoryRow | null>(null)
const owner = ref('')
const purpose = ref('')
const oversight = ref('')
const tier = ref(2)
const review = ref('')

const ready = computed(() =>
  statementReady(owner.value, purpose.value, oversight.value, tier.value),
)

async function edit(row: InventoryRow): Promise<void> {
  editing.value = row
  const history = await governanceApi.get(row.kindId, row.modelGuid)
  const current = history.current
  owner.value = current?.ownerUser ?? ''
  purpose.value = current?.intendedPurpose ?? ''
  oversight.value = current?.humanOversight ?? ''
  tier.value = current?.riskTierId ?? 2
  review.value = current?.nextReviewDate ? current.nextReviewDate.slice(0, 10) : ''
}

const columns = computed(() => inventoryColumns({ t, edit }))

const save = useMutation({
  mutationFn: () =>
    governanceApi.set({
      kindId: editing.value!.kindId,
      modelGuid: editing.value!.modelGuid,
      ownerUser: owner.value.trim(),
      intendedPurpose: purpose.value.trim(),
      riskTierId: tier.value,
      humanOversight: oversight.value.trim(),
      nextReviewDate: review.value ? `${review.value}T00:00:00Z` : null,
    }),
  onSuccess: () => {
    editing.value = null
    toasts.success(t('governance.saved'))
    void client.invalidateQueries({ queryKey: queryKeys.service('ModelGovernance') })
  },
  onError: (error) => toasts.apiError(error),
})
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminGovernance-page">
    <h1 class="flex items-center gap-2 text-lg font-semibold">
      <ClipboardCheck class="size-4" aria-hidden="true" />
      {{ t('governance.title') }}
      <FieldHelp :label="t('governance.title')" :text="t('governance.hint')" />
    </h1>

    <PanelCard
      :title="t('governance.title')"
      :level="2"
      :flush="(inventory.data.value ?? []).length > 0"
    >
      <template #icon>
        <ClipboardCheck class="size-4" />
      </template>
      <template #actions>
        <span class="badge badge-primary badge-sm font-mono tabular-nums">{{
          (inventory.data.value ?? []).length
        }}</span>
      </template>

      <div v-if="inventory.isError.value" role="alert" class="alert alert-error">
        <TriangleAlert class="size-5" aria-hidden="true" />
        <span>{{ t('governance.failed') }}</span>
      </div>
      <div v-else-if="inventory.isPending.value" class="flex flex-col gap-3" role="status">
        <span class="sr-only">{{ t('crud.loading') }}</span>
        <div class="skeleton h-10 w-full"></div>
        <div class="skeleton h-32 w-full"></div>
      </div>
      <p
        v-else-if="(inventory.data.value ?? []).length === 0"
        class="text-base-content/70 py-6 text-center text-sm"
        data-testid="governance-empty"
      >
        {{ t('governance.none') }}
      </p>

      <div v-else class="min-w-0" data-testid="governance-table">
        <DataGrid
          :columns="columns"
          :rows="inventory.data.value ?? []"
          :direction="direction"
          :pager-labels="pagerLabels"
          :page-size="25"
          :empty-text="t('governance.none')"
          :label="t('governance.title')"
          :expand-labels="expandLabels"
          auto-height
          row-key="modelGuid"
        />
      </div>
    </PanelCard>

    <PanelCard v-if="editing" :title="editing.name" :level="2">
      <template #icon>
        <ClipboardCheck class="size-4" />
      </template>
      <fieldset class="fieldset" data-testid="governance-form">
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('governance.owner') }}</span>
          <input
            v-model="owner"
            type="text"
            class="input input-sm w-full"
            :maxlength="maximumOwner"
            :placeholder="t('governance.owner')"
            :aria-label="t('governance.owner')"
            data-testid="governance-owner"
          />
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('governance.purpose') }}</span>
          <textarea
            v-model="purpose"
            class="textarea textarea-sm w-full"
            rows="3"
            :maxlength="maximumText"
            :placeholder="t('governance.purpose')"
            :aria-label="t('governance.purpose')"
            data-testid="governance-purpose"
          ></textarea>
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('governance.oversight') }}</span>
          <textarea
            v-model="oversight"
            class="textarea textarea-sm w-full"
            rows="3"
            :maxlength="maximumText"
            :placeholder="t('governance.oversight')"
            :aria-label="t('governance.oversight')"
            data-testid="governance-oversight"
          ></textarea>
        </label>
        <div class="flex flex-wrap items-end gap-2">
          <label class="flex flex-col gap-1">
            <span class="label text-xs">{{ t('governance.tier') }}</span>
            <select
              v-model.number="tier"
              class="select select-sm"
              :aria-label="t('governance.tier')"
              data-testid="governance-tier"
            >
              <option v-for="id in [1, 2, 3]" :key="id" :value="id">
                {{ t(`governance.tiers.${id}`) }}
              </option>
            </select>
          </label>
          <label class="flex flex-col gap-1">
            <span class="label text-xs">{{ t('governance.nextReview') }}</span>
            <input
              v-model="review"
              type="date"
              class="input input-sm"
              :aria-label="t('governance.nextReview')"
              data-testid="governance-review"
            />
          </label>
          <div class="ms-auto flex gap-2">
            <button type="button" class="btn btn-sm" @click="editing = null">
              {{ t('governance.cancel') }}
            </button>
            <button
              type="button"
              class="btn btn-sm btn-primary"
              :disabled="!ready || save.isPending.value"
              data-testid="governance-save"
              @click="save.mutate()"
            >
              {{ t('governance.save') }}
            </button>
          </div>
        </div>
      </fieldset>
    </PanelCard>
  </section>
</template>
