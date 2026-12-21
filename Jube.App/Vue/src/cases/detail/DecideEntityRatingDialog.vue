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
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { ShieldAlert } from 'lucide-vue-next'
import { describeApiError } from '../../api/problems'
import PanelCard from '../../components/PanelCard.vue'
import EntityRatingBadge from '../../entityRisk/EntityRatingBadge.vue'
import {
  entityRiskApi,
  entityRiskKey,
  maximumReason,
  pendingFor,
  proposalReady,
} from '../../entityRisk/entityRiskApi'
import { useToasts } from '../../stores/toasts'
import { caseSubtitle } from './caseSubtitle'
import DecideDialog from './DecideDialog.vue'
import type { CaseDetail } from './types'
import { closedStatus } from './operationsApi'

const props = defineProps<{ open: boolean; detail: CaseDetail; allowed: boolean }>()

const emit = defineEmits<{ close: [] }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()

const keyName = computed(() => props.detail.caseKey ?? '')
const keyValue = computed(() => props.detail.caseKeyValue ?? '')
const enabled = computed(() => props.allowed && keyName.value !== '' && keyValue.value !== '')
const caseOpen = computed(() => (props.detail.closedStatusId ?? 0) !== closedStatus.closed)

const evidence = useQuery({
  queryKey: computed(() => [...entityRiskKey, 'evidence', keyName.value, keyValue.value]),
  queryFn: () => entityRiskApi.evidence(keyName.value, keyValue.value),
  enabled,
  retry: false,
})

const requests = useQuery({
  queryKey: [...entityRiskKey, 'requests'],
  queryFn: () => entityRiskApi.requests(),
  enabled,
  retry: false,
})

const pending = computed(() => pendingFor(requests.data.value ?? [], keyName.value, keyValue.value))

const tier = ref(2)
const review = ref('')
const reason = ref('')
const problem = ref('')

watch(
  () => props.open,
  (open) => {
    if (!open) return

    tier.value = 2
    review.value = ''
    reason.value = ''
    problem.value = ''
  },
)

const blocked = computed(() => {
  if (!caseOpen.value) return t('entityRisk.caseClosed')

  return pending.value ? t('entityRisk.waiting') : ''
})

const shown = computed(() => problem.value || blocked.value)

const ready = computed(
  () =>
    props.open &&
    blocked.value === '' &&
    proposalReady(keyName.value, keyValue.value, tier.value, reason.value),
)

const dirty = computed(() => reason.value.trim() !== '' || review.value !== '' || tier.value !== 2)
const subtitle = computed(() =>
  caseSubtitle(props.detail.id, props.detail.caseKey, props.detail.caseKeyValue),
)

const propose = useMutation({
  mutationFn: () =>
    entityRiskApi.propose({
      keyName: keyName.value,
      keyValue: keyValue.value,
      tierId: tier.value,
      reviewByDate: review.value ? `${review.value}T00:00:00Z` : null,
      reason: reason.value.trim(),
    }),
  onMutate: () => {
    problem.value = ''
  },
  onSuccess: () => {
    toasts.success(t('entityRisk.proposed'))
    void client.invalidateQueries({ queryKey: entityRiskKey })
    emit('close')
  },
  onError: (error) => {
    problem.value =
      describeApiError(error, {
        failed: t('caseDetail.decide.refused'),
        refused: t('caseDetail.decide.refused'),
      })[0] ?? ''
  },
})
</script>

<template>
  <DecideDialog
    :open="open"
    size="md"
    :title="t('entityRisk.card')"
    :subtitle="subtitle"
    :problem="shown"
    :dirty="dirty"
    :loading="requests.isPending.value && enabled"
    autofocus="#case-entity-tier"
    :icon="ShieldAlert"
    testid="case-entity-rating-dialog"
    @close="emit('close')"
  >
    <p class="text-sm text-base-content/70">{{ t('entityRisk.cardHelp') }}</p>
    <EntityRatingBadge :key-name="keyName" :key-value="keyValue" />
    <div
      v-if="evidence.data.value"
      key="evidence"
      class="flex min-w-0 flex-col gap-1 text-xs text-base-content/70"
      data-testid="case-entity-evidence"
    >
      <p>
        {{
          t('entityRisk.evidence', {
            confirmed: evidence.data.value.confirmedCases,
            closed: evidence.data.value.closedCases,
            open: evidence.data.value.openCases,
            sanctions: evidence.data.value.sanctionMatchesNotExempted,
          })
        }}
      </p>
      <p v-if="evidence.data.value.distanceToConfirmed !== null" key="distance">
        {{ t('entityRisk.distance', { hops: evidence.data.value.distanceToConfirmed }) }}
      </p>
      <p data-testid="case-entity-suggestion">
        {{
          evidence.data.value.suggestedTierId
            ? t('entityRisk.suggested', {
                tier: t(`entityRisk.tiers.${evidence.data.value.suggestedTierId}`),
              })
            : t('entityRisk.noSuggestion')
        }}
      </p>
      <ul v-if="evidence.data.value.factorIds.length > 0" key="factors" class="list-disc ps-4">
        <li v-for="factor in evidence.data.value.factorIds" :key="factor">
          {{ t(`entityRisk.factors.${factor}`) }}
        </li>
      </ul>
    </div>
    <form
      id="case-entity-form"
      class="flex min-w-0 flex-col"
      @submit.prevent="ready && !propose.isPending.value && propose.mutate()"
    >
      <PanelCard compact class="min-w-0" :title="t('entityRisk.propose')">
        <fieldset class="fieldset" :disabled="blocked !== ''">
          <label class="label text-xs" for="case-entity-tier" :title="t('entityRisk.tierHelp')">{{
            t('entityRisk.tier')
          }}</label>
          <select
            id="case-entity-tier"
            v-model.number="tier"
            class="select select-sm w-full"
            :title="t('entityRisk.tierHelp')"
            data-testid="case-entity-tier"
          >
            <option v-for="id in [1, 2, 3]" :key="id" :value="id">
              {{ t(`entityRisk.tiers.${id}`) }}
            </option>
          </select>
          <label class="label text-xs" for="case-entity-review">{{ t('entityRisk.review') }}</label>
          <input
            id="case-entity-review"
            v-model="review"
            type="date"
            class="input input-sm w-full"
            :title="t('entityRisk.reviewHelp')"
          />
          <label class="label text-xs" for="case-entity-reason">{{ t('entityRisk.reason') }}</label>
          <input
            id="case-entity-reason"
            v-model="reason"
            type="text"
            class="input input-sm w-full"
            dir="auto"
            :maxlength="maximumReason"
            :title="t('entityRisk.reasonHelp')"
            data-testid="case-entity-reason"
          />
        </fieldset>
      </PanelCard>
    </form>

    <template #footer="{ dismiss }">
      <button type="button" class="btn btn-sm" data-testid="case-entity-cancel" @click="dismiss">
        {{ t('caseDetail.decide.cancel') }}
      </button>
      <button
        type="submit"
        form="case-entity-form"
        class="btn btn-sm btn-primary"
        :disabled="!ready || propose.isPending.value"
        data-testid="case-entity-propose"
      >
        {{ t('entityRisk.propose') }}
      </button>
    </template>
  </DecideDialog>
</template>
