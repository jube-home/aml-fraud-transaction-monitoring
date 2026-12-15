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
import {computed, ref, watch} from 'vue'
import {useI18n} from 'vue-i18n'
import {useMutation, useQuery, useQueryClient} from '@tanstack/vue-query'
import {TriangleAlert} from 'lucide-vue-next'
import {useDirtyGuard} from '../composables/useDirtyGuard'
import {queryKeys} from '../api/queryKeys'
import {useFormat} from '../composables/useFormat'
import {useCollapsedCards} from '../preferences/useCollapsedCards'
import {statusClass} from './governanceGrid'
import {useToasts} from '../stores/toasts'
import {
  governanceApi,
  maximumText,
  offeredReviewDate,
  reviewMonths,
  statementChanged,
  statementReady,
  type InventoryRow,
} from './governanceApi'

const props = defineProps<{ row: InventoryRow }>()

const emit = defineEmits<{ dirty: [dirty: boolean] }>()

const {t} = useI18n()
const toasts = useToasts()
const {dateTime} = useFormat()
const client = useQueryClient()
const cards = useCollapsedCards()

const owner = ref('')
const purpose = ref('')
const oversight = ref('')
const tier = ref(2)
const review = ref('')
const offered = ref('')
const loaded = ref<string>()

const entered = computed(() =>
  JSON.stringify([owner.value, purpose.value, oversight.value, tier.value, review.value]),
)
const dirty = computed(() => loaded.value !== undefined && entered.value !== loaded.value)

useDirtyGuard(dirty, () => t('crud.leave'))

watch(dirty, (value) => emit('dirty', value))

const statement = useQuery({
  queryKey: computed(() => [
    ...queryKeys.service('ModelGovernance'),
    'statement',
    props.row.kindId,
    props.row.modelGuid,
  ]),
  queryFn: () => governanceApi.get(props.row.kindId, props.row.modelGuid),
  retry: false,
})

const owners = useQuery({
  queryKey: [...queryKeys.service('ModelGovernance'), 'owners'],
  queryFn: () => governanceApi.owners(),
  retry: false,
})

const choices = computed(() => owners.data.value ?? [])
const gone = computed(
  () =>
    owners.data.value !== undefined && owner.value !== '' && !choices.value.includes(owner.value),
)

function offer(): void {
  const next = offeredReviewDate(tier.value, new Date())

  if (review.value === '' || review.value === offered.value) review.value = next

  offered.value = next
}

watch(
  () => statement.data.value,
  (found) => {
    if (!found) return

    const current = found.current

    owner.value = current?.ownerUser ?? ''
    purpose.value = current?.intendedPurpose ?? ''
    oversight.value = current?.humanOversight ?? ''
    tier.value = current?.riskTierId ?? 2
    review.value = current?.nextReviewDate ? current.nextReviewDate.slice(0, 10) : ''
    offered.value = ''

    if (!current) offer()

    loaded.value = entered.value
  },
  {immediate: true},
)

const ready = computed(
  () =>
    choices.value.includes(owner.value) &&
    statementReady(owner.value, purpose.value, oversight.value, tier.value),
)

const current = computed(() => statement.data.value?.current ?? null)
const previous = computed(() =>
  (statement.data.value?.history ?? []).filter((item) => item.version !== current.value?.version),
)
const changed = computed(() =>
  statementChanged(
    current.value,
    owner.value,
    purpose.value,
    oversight.value,
    tier.value,
    review.value,
  ),
)

const save = useMutation({
  mutationFn: () =>
    governanceApi.set({
      kindId: props.row.kindId,
      modelGuid: props.row.modelGuid,
      ownerUser: owner.value.trim(),
      intendedPurpose: purpose.value.trim(),
      riskTierId: tier.value,
      humanOversight: oversight.value.trim(),
      nextReviewDate: review.value ? `${review.value}T00:00:00Z` : null,
    }),
  onMutate: () => entered.value,
  onSuccess: (_result, _variables, sent) => {
    loaded.value = sent
    toasts.success(t('governance.saved'))
    void client.invalidateQueries({queryKey: queryKeys.service('ModelGovernance')})
  },
  onError: (error) => toasts.apiError(error),
})
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" :data-testid="`governance-subject-${row.modelGuid}`">
    <div
      v-if="row.reviewStatusId === 5"
      key="triggered"
      role="alert"
      class="alert alert-warning alert-soft"
      data-testid="governance-triggered"
    >
      <TriangleAlert class="size-5" aria-hidden="true"/>
      <span>{{
          t('governance.triggered', {
            action: t(
              row.kindId === 1
                ? 'notifications.driftAction.backtest'
                : 'notifications.driftAction.retrain',
            ),
          })
        }}</span>
    </div>

    <h4 class="text-sm heading-title">{{ t('governance.statement') }}</h4>
    <p class="text-sm text-base-content/70">
      {{ t('governance.intro') }}
    </p>
    <div
      v-if="current"
      key="provenance"
      class="flex flex-wrap items-center gap-2 text-xs"
      data-testid="governance-provenance"
    >
      <span>{{
          t('governance.provenance', {
            version: current.version,
            user: current.createdUser,
            when: dateTime(new Date(current.createdDate)),
          })
        }}</span>
      <span v-if="current.nextReviewDate" key="review" class="font-mono"
      >{{ t('governance.nextReview') }}: {{ current.nextReviewDate.slice(0, 10) }}</span
      >
      <span class="badge badge-sm" :class="statusClass(row.reviewStatusId)">{{
          t(`governance.statuses.${row.reviewStatusId}`)
        }}</span>
    </div>
    <p
      v-if="statement.data.value && !statement.data.value.current"
      key="none"
      class="text-base-content/70 text-sm"
      data-testid="governance-no-statement"
    >
      {{ t('governance.noStatement') }}
    </p>
    <fieldset class="fieldset" data-testid="governance-form">
      <label class="flex flex-col gap-1">
        <span class="label text-xs">{{ t('governance.owner') }}</span>
        <select v-model="owner" class="select select-sm w-full" data-testid="governance-owner">
          <option value="" disabled>{{ t('governance.ownerChoose') }}</option>
          <option v-if="gone" key="gone" :value="owner" disabled>
            {{ t('governance.ownerGone', {name: owner}) }}
          </option>
          <option v-for="name in choices" :key="name" :value="name">{{ name }}</option>
        </select>
      </label>
      <label class="flex flex-col gap-1">
        <span class="label text-xs">{{ t('governance.purpose') }}</span>
        <textarea
          v-model="purpose"
          class="textarea textarea-sm w-full"
          rows="3"
          :maxlength="maximumText"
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
          data-testid="governance-oversight"
        ></textarea>
      </label>
      <div class="flex flex-wrap items-end gap-2">
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('governance.tier') }}</span>
          <select
            v-model.number="tier"
            class="select select-sm"
            data-testid="governance-tier"
            @change="offer()"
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
            data-testid="governance-review"
          />
        </label>
        <div
          class="tooltip tooltip-left ms-auto"
          :data-tip="changed ? undefined : t('governance.unchanged')"
        >
          <button
            type="button"
            class="btn btn-sm btn-primary"
            :disabled="!ready || !changed || save.isPending.value"
            data-testid="governance-save"
            @click="save.mutate()"
          >
            {{ t('governance.save') }}
          </button>
        </div>
      </div>
      <p class="label text-xs whitespace-normal" data-testid="governance-save-hint">
        {{ t('governance.saveHint') }}
      </p>
      <p class="label text-xs whitespace-normal">
        {{ t('governance.offered', {months: reviewMonths(tier)}) }}
      </p>
    </fieldset>

    <details
      v-if="previous.length > 0"
      key="previous"
      class="collapse collapse-arrow border border-base-300"
      data-testid="governance-history"
      :open="cards.isOpen('governance:previous', true)"
      @toggle="cards.toggled('governance:previous', $event, false, true)"
    >
      <summary class="collapse-title text-sm font-semibold">
        {{ t('governance.previous', {count: previous.length}) }}
      </summary>
      <ul class="collapse-content flex flex-col gap-3">
        <li
          v-for="item in previous"
          :key="item.version"
          class="flex flex-col gap-1 border-t border-base-300 pt-2 text-sm"
        >
          <p class="flex flex-wrap gap-x-3 text-xs">
            <span>{{
                t('governance.provenance', {
                  version: item.version,
                  user: item.createdUser,
                  when: dateTime(new Date(item.createdDate)),
                })
              }}</span>
            <span>{{ item.ownerUser }}</span>
            <span>{{ t(`governance.tiers.${item.riskTierId}`) }}</span>
            <span v-if="item.nextReviewDate" key="review" class="font-mono">{{
                item.nextReviewDate.slice(0, 10)
              }}</span>
          </p>
          <p dir="auto">{{ item.intendedPurpose }}</p>
          <p dir="auto" class="text-base-content/70">{{ item.humanOversight }}</p>
        </li>
      </ul>
    </details>
  </div>
</template>
