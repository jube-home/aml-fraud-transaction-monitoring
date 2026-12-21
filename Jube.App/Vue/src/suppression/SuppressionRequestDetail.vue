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
import { RouterLink, useRoute } from 'vue-router'
import { queryKeys } from '../api/queryKeys'
import { ApiError } from '../api/useApi'
import { refusalReasons } from '../approval/model'
import ApprovalDecisionCard from '../components/ApprovalDecisionCard.vue'
import ApprovalPanel from '../components/ApprovalPanel.vue'
import PanelCard from '../components/PanelCard.vue'
import ProblemAlert from '../components/ProblemAlert.vue'
import { fromLocalInput, isFuture, toLocalInput } from '../composables/localDateTime'
import { useFormat } from '../composables/useFormat'
import { useToasts } from '../stores/toasts'
import { suppressionApi } from './api'
import { suppressionApprovalSource } from './approvalSource'
import SuppressionCounts from './SuppressionCounts.vue'
import SuppressionStanding from './SuppressionStanding.vue'
import {
  applyBlock,
  decideBlock,
  decision,
  defaultExpiry,
  forcePermissionId,
  isolate,
  state,
  targetName,
} from './state'
import type { CaseSuppression, SuppressionTarget } from './types'

const props = defineProps<{ id: number }>()

const emit = defineEmits<{ leave: []; decided: []; dirty: [dirty: boolean] }>()

const { t } = useI18n()
const { dateTime } = useFormat()
const route = useRoute()
const client = useQueryClient()
const toasts = useToasts()
const refusal = ref<string[]>([])

const resubmitExpiry = ref(toLocalInput(defaultExpiry()))
const loadedExpiry = ref(resubmitExpiry.value)
const note = ref('')

function resetDraft(): void {
  resubmitExpiry.value = toLocalInput(defaultExpiry())
  loadedExpiry.value = resubmitExpiry.value
  note.value = ''
}

watch(() => props.id, resetDraft)

function noted(event: Event): void {
  const field = event.target as HTMLInputElement

  if (field.type !== 'datetime-local') note.value = field.value
}

const detail = useQuery({
  queryKey: computed(() => ['service', 'CaseSuppression', 'detail', props.id] as const),
  queryFn: () => suppressionApi.get(props.id),
  retry: false,
})

const current = computed(() => detail.data.value ?? null)
const dirty = computed(
  () =>
    note.value.trim() !== '' ||
    (current.value?.canResubmit === true && resubmitExpiry.value !== loadedExpiry.value),
)

watch(dirty, (next) => emit('dirty', next))
const expiryDate = computed(() => fromLocalInput(resubmitExpiry.value))
const expiryInvalid = computed(() => resubmitExpiry.value !== '' && !isFuture(expiryDate.value))

function decisionText(id: number): string {
  switch (id) {
    case decision.approved:
      return t('suppression.approval.decision.approved')
    case decision.rejected:
      return t('suppression.approval.decision.rejected')
    case decision.retracted:
      return t('suppression.approval.decision.retracted')
    default:
      return t('suppression.approval.decision.resubmitted')
  }
}

const source = computed(() =>
  suppressionApprovalSource(
    current.value as CaseSuppression,
    {
      decision: decisionText,
      approve: t('suppression.approval.approve'),
      reject: t('suppression.approval.reject'),
      retract: t('suppression.approval.retract'),
      resubmit: t('suppression.approval.resubmit'),
      expiryInvalid: t('suppression.confirm.expiryInvalid'),
      failed: t('suppression.failed'),
    },
    () => ({ value: expiryDate.value?.toISOString() ?? null, valid: !expiryInvalid.value }),
  ),
)

const decideLine = computed(() => {
  const item = current.value

  if (!item || item.stateId !== state.pending) return ''

  switch (item.decideBlockId) {
    case decideBlock.notPending:
      return t('suppression.approval.block.notPending')
    case decideBlock.lapsed:
      return t('suppression.approval.block.lapsed')
    case decideBlock.ownRequest:
      return t('suppression.approval.block.ownRequest')
    case decideBlock.alreadyApproved:
      return t('suppression.approval.block.alreadyApproved')
    case decideBlock.noPermission:
      return t('suppression.approval.block.noPermission')
    default:
      return ''
  }
})

const applyLine = computed(() => {
  const item = current.value

  if (!item || !item.canDecide) return ''

  const values = { maker: isolate(item.createdUser) }

  switch (item.applyBlockId) {
    case applyBlock.makerNotAUser:
      return t('suppression.approval.apply.notAUser', values)
    case applyBlock.makerNotActive:
      return t('suppression.approval.apply.notActive', values)
    case applyBlock.makerInAnotherTenant:
      return t('suppression.approval.apply.anotherTenant', values)
    case applyBlock.makerLacksPermission: {
      const id = item.applyBlockPermissionId ?? 2

      return t('suppression.approval.apply.lacksPermission', {
        ...values,
        permission:
          id === forcePermissionId
            ? t('suppression.approval.apply.permission.force')
            : t('suppression.approval.apply.permission.override'),
        id,
      })
    }
    default:
      return ''
  }
})

const awaitingDecision = computed(
  () => current.value?.stateId === state.pending && current.value.canDecide === true,
)

const decide = useMutation({
  mutationFn: (variables: { action: 'Approve' | 'Reject'; note: string }) =>
    source.value.decide(variables.action, current.value!.version, variables.note.trim() || null),
  onSuccess: async (_result, variables) => {
    refusal.value = []
    resetDraft()
    emit('dirty', false)
    toasts.success(t(`approval.done.${variables.action}`))
    await Promise.all([
      client.invalidateQueries({ queryKey: ['service'] }),
      client.invalidateQueries({ queryKey: queryKeys.integrityPendingAll() }),
    ])
    emit('decided')
  },
  onError: (error, variables) => {
    if (error instanceof ApiError && error.kind === 'validation') {
      refusal.value = refusalReasons(
        error.body,
        t('approval.refused', { action: variables.action }),
      )

      return
    }

    toasts.apiError(error)
  },
})

function decideOn(action: 'approve' | 'reject' | 'values', note: string): void {
  if (action === 'values' || decide.isPending.value) return

  decide.mutate({ action: action === 'approve' ? 'Approve' : 'Reject', note })
}

function changed(): void {
  resetDraft()
  emit('dirty', false)
  void client.invalidateQueries({ queryKey: ['service'] })
}

function journalLink(caseId: number, archiveId: number) {
  return {
    path: `/cases/${caseId}`,
    query: { ...route.query, section: 'journal', jt: String(archiveId) },
  }
}

function changeLine(item: SuppressionTarget): string {
  const values = {
    target: targetName(item.entityAnalysisModelName, item.ruleName),
    key: isolate(current.value?.overrideKey),
    value: isolate(current.value?.overrideKeyValue),
    date: dateTime(current.value?.expiryDate ?? ''),
  }

  return item.overrideKindId === 1
    ? t('suppression.approval.forceLine', values)
    : t('suppression.approval.suppressLine', values)
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-3" data-testid="overrides-detail" @input="noted">
    <div v-if="detail.isPending.value" key="loading" class="skeleton h-40 w-full" role="status">
      <span class="sr-only">{{ t('cases.loading') }}</span>
    </div>
    <p
      v-else-if="detail.isError.value || !current"
      key="failed"
      role="alert"
      class="text-sm text-error"
    >
      {{ t('suppression.approval.failedLoad') }}
    </p>
    <div v-else key="loaded" class="flex min-w-0 flex-col gap-3">
      <ProblemAlert
        v-if="refusal.length > 0"
        key="refusal"
        :reasons="refusal"
        data-testid="suppression-decide-reasons"
      />

      <ApprovalDecisionCard
        v-if="awaitingDecision"
        key="decide"
        prefix="suppression"
        :suffix="String(current.id)"
        :busy="decide.isPending.value"
        :approve-disabled-reason="current.canApprove ? undefined : applyLine"
        @decide="decideOn"
      />

      <p v-if="decideLine" key="cannot" class="text-sm" data-testid="suppression-cannot-decide">
        {{ decideLine }}
      </p>

      <section
        class="flex flex-col gap-2 rounded-box border border-base-300 bg-base-200 p-3 text-sm text-base-content"
      >
        <div class="flex flex-wrap items-center gap-2">
          <span class="font-mono font-semibold" data-testid="suppression-approval-key">
            {{
              t('suppression.pair', {
                key: isolate(current.overrideKey),
                value: isolate(current.overrideKeyValue),
              })
            }}
          </span>
          <SuppressionStanding :standing="current.standingId" />
          <span class="font-mono text-xs">
            {{
              t('suppression.card.requestedBy', {
                user: isolate(current.createdUser),
                date: dateTime(current.createdDate ?? current.expiryDate),
              })
            }}
          </span>
        </div>
        <div class="grid gap-3 sm:grid-cols-2">
          <SuppressionCounts
            :heading="t('suppression.card.then')"
            :counts="current.then"
            testid="suppression-approval-then"
          />
          <SuppressionCounts
            v-if="current.now"
            key="now"
            :heading="t('suppression.card.now')"
            :counts="current.now"
            testid="suppression-approval-now"
          />
        </div>
      </section>

      <PanelCard
        compact
        class="min-w-0"
        :title="t('approval.whatChanged')"
        data-testid="suppression-what-changed"
      >
        <dl class="flex min-w-0 flex-col gap-3 text-sm">
          <div class="flex min-w-0 flex-col gap-1">
            <dt class="label">{{ t('suppression.approval.change') }}</dt>
            <dd>
              <ul class="flex flex-col gap-1" data-testid="suppression-approval-changes">
                <li v-for="item in current.targets" :key="item.id">
                  {{ changeLine(item) }}
                </li>
              </ul>
            </dd>
          </div>
          <div class="flex min-w-0 flex-col gap-1">
            <dt class="label">{{ t('suppression.approval.reason') }}</dt>
            <dd class="whitespace-pre-line" dir="auto" data-testid="suppression-approval-reason">
              {{ current.reason }}
            </dd>
          </div>
          <div
            v-if="current.transactions.length > 0"
            key="evidence"
            class="flex min-w-0 flex-col gap-1"
          >
            <dt class="label">{{ t('suppression.approval.evidence') }}</dt>
            <dd>
              <ul class="flex flex-wrap gap-2" data-testid="suppression-approval-evidence">
                <li v-for="item in current.transactions.slice(0, 30)" :key="item.id">
                  <RouterLink
                    class="badge badge-ghost badge-sm font-mono"
                    :to="journalLink(current.caseId, item.archiveId)"
                    @click="emit('leave')"
                  >
                    {{ item.archiveId }}
                  </RouterLink>
                </li>
              </ul>
            </dd>
          </div>
        </dl>
      </PanelCard>

      <fieldset v-if="current.canResubmit" key="resubmitExpiry" class="fieldset">
        <label class="label" for="suppression-resubmit-expiry">
          {{ t('suppression.approval.newExpiry') }}
        </label>
        <input
          id="suppression-resubmit-expiry"
          v-model="resubmitExpiry"
          type="datetime-local"
          class="input input-sm font-mono"
          data-testid="suppression-resubmit-expiry"
        />
        <p v-if="expiryInvalid" class="label text-error" role="alert">
          {{ t('suppression.confirm.expiryInvalid') }}
        </p>
      </fieldset>

      <ApprovalPanel :source="source" @changed="changed()" />
    </div>
  </div>
</template>
