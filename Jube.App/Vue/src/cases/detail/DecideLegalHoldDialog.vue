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
import { Scale } from 'lucide-vue-next'
import { describeApiError } from '../../api/problems'
import PanelCard from '../../components/PanelCard.vue'
import { useToasts } from '../../stores/toasts'
import { caseSubtitle } from './caseSubtitle'
import DecideDialog from './DecideDialog.vue'
import { holdReady, legalHoldApi, legalHoldKey, maximumHoldReason } from './legalHoldApi'
import type { CaseDetail } from './types'

const props = defineProps<{ open: boolean; detail: CaseDetail; allowed: boolean }>()

const emit = defineEmits<{ close: [] }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()

const state = useQuery({
  queryKey: computed(() => legalHoldKey(props.detail.id)),
  queryFn: () => legalHoldApi.get(props.detail.id),
  enabled: computed(() => props.allowed),
  staleTime: 15_000,
  retry: false,
})

const reason = ref('')
const problem = ref('')
const holding = computed(() => state.data.value?.hold === true)
const dirty = computed(() => reason.value.trim() !== '')
const subtitle = computed(() =>
  caseSubtitle(props.detail.id, props.detail.caseKey, props.detail.caseKeyValue),
)

watch(
  () => props.open,
  (open) => {
    if (!open) return

    reason.value = ''
    problem.value = ''
  },
)

const change = useMutation({
  mutationFn: (hold: boolean) =>
    legalHoldApi.set(props.detail.id, hold, hold ? reason.value.trim() : null),
  onMutate: () => {
    problem.value = ''
  },
  onSuccess: (_result, hold) => {
    toasts.success(t(hold ? 'caseDetail.legalHold.placed' : 'caseDetail.legalHold.lifted'))
    void client.invalidateQueries({ queryKey: legalHoldKey(props.detail.id) })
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

function submit(): void {
  if (change.isPending.value) return

  if (holding.value) change.mutate(false)
  else if (holdReady(true, reason.value)) change.mutate(true)
}
</script>

<template>
  <DecideDialog
    :open="open"
    size="sm"
    :title="t('caseDetail.legalHold.title')"
    :subtitle="subtitle"
    :problem="problem"
    :dirty="dirty"
    :loading="state.isPending.value"
    autofocus="[data-testid=case-legal-hold-reason]"
    :icon="Scale"
    testid="case-legal-hold-dialog"
    @close="emit('close')"
  >
    <p class="text-sm text-base-content/70">{{ t('caseDetail.legalHold.hint') }}</p>
    <form id="case-legal-hold-form" class="flex min-w-0 flex-col" @submit.prevent="submit">
      <PanelCard compact class="min-w-0" :title="t('caseDetail.legalHold.title')">
        <p v-if="holding" class="text-sm" data-testid="case-legal-hold-state">
          <span class="badge badge-warning badge-sm">{{ t('caseDetail.legalHold.held') }}</span>
          <span dir="auto">{{ state.data.value?.reason }}</span>
          <span class="block text-base-content/70">{{
            t('caseDetail.legalHold.by', { user: state.data.value?.user ?? '' })
          }}</span>
        </p>
        <p v-else class="text-sm text-base-content/70" data-testid="case-legal-hold-state">
          {{ t('caseDetail.legalHold.notHeld') }}
        </p>
        <input
          v-if="!holding"
          key="reason"
          v-model="reason"
          type="text"
          class="input input-sm w-full"
          dir="auto"
          :maxlength="maximumHoldReason"
          :placeholder="t('caseDetail.legalHold.reason')"
          :aria-label="t('caseDetail.legalHold.reason')"
          data-testid="case-legal-hold-reason"
        />
      </PanelCard>
    </form>

    <template #footer="{ dismiss }">
      <button
        type="button"
        class="btn btn-sm"
        data-testid="case-legal-hold-cancel"
        @click="dismiss"
      >
        {{ t('caseDetail.decide.cancel') }}
      </button>
      <button
        v-if="holding"
        key="lift"
        type="submit"
        form="case-legal-hold-form"
        class="btn btn-sm btn-primary"
        :disabled="change.isPending.value"
        data-testid="case-legal-hold-lift"
      >
        {{ t('caseDetail.legalHold.lift') }}
      </button>
      <button
        v-else
        key="place"
        type="submit"
        form="case-legal-hold-form"
        class="btn btn-sm btn-primary"
        :disabled="!holdReady(true, reason) || change.isPending.value"
        data-testid="case-legal-hold-place"
      >
        {{ t('caseDetail.legalHold.place') }}
      </button>
    </template>
  </DecideDialog>
</template>
