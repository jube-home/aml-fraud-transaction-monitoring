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
import { RouterLink } from 'vue-router'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { CircleCheck, CircleX, Hourglass, TriangleAlert } from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../../auth/me'
import { useFormat } from '../../composables/useFormat'
import { useToasts } from '../../stores/toasts'
import { formatWhen } from '../../process/instanceApi'
import { monitoringPermission } from '../../process/statusApi'
import { durationText } from '../duration'
import {
  administerPermission,
  decisionAllKey,
  decisionApi,
  decisionDetailKey,
  decisionKey,
  type DecisionDetail,
} from './decisionApi'
import {
  approverState,
  failureKey,
  readDismissed,
  recentOutcomes,
  rememberDismissed,
  waitingKey,
} from './decisionText'
import { queryKeys } from '../../api/queryKeys'
import { useCollapsedCards } from '../../preferences/useCollapsedCards'

const props = defineProps<{ caseId: number; userName: string }>()
const cards = useCollapsedCards()

const { t, locale } = useI18n()
const { number } = useFormat()
const toasts = useToasts()
const client = useQueryClient()
const me = useQuery(meQueryOptions)

const pending = useQuery({
  queryKey: computed(() => decisionKey(props.caseId)),
  queryFn: () => decisionApi.pending(props.caseId),
  staleTime: 10_000,
  retry: false,
})

const rows = computed(() => (Array.isArray(pending.data.value) ? pending.data.value : []))

const history = useQuery({
  queryKey: computed(() => decisionAllKey(props.caseId)),
  queryFn: () => decisionApi.all(props.caseId),
  staleTime: 10_000,
  retry: false,
})

const dismissed = ref<Set<number>>(readDismissed())

const outcomes = computed(() =>
  recentOutcomes(
    Array.isArray(history.data.value) ? history.data.value : [],
    Date.now(),
    dismissed.value,
  ),
)

const firstId = computed(() => rows.value[0]?.id ?? 0)

const first = useQuery({
  queryKey: computed(() => decisionDetailKey(firstId.value)),
  queryFn: () => decisionApi.detail(firstId.value),
  enabled: computed(() => rows.value.length > 0),
  refetchInterval: 15_000,
  retry: false,
})

const administrator = computed(() => hasPermission(me.data.value, administerPermission))
const monitor = computed(() => hasPermission(me.data.value, monitoringPermission))

function mayWithdraw(requester: string): boolean {
  return requester === props.userName || administrator.value
}

function detailOf(id: number): DecisionDetail | null {
  const data = first.data.value

  return id === firstId.value && data && !Array.isArray(data) && data.request ? data : null
}

function kindText(kind: number): string {
  return t(`caseDetail.decision.kinds.${kind}`)
}

function waitingText(detail: DecisionDetail): string {
  const since = detail.waitingSince
    ? durationText(t, (Date.now() - new Date(detail.waitingSince).getTime()) / 60_000, number)
    : ''

  return t(`caseDetail.decision.${waitingKey(detail)}`, {
    step: detail.stepName ?? '',
    role: detail.waitingOnName ?? '',
    person: detail.waitingOnName ?? '',
    duration: since,
  })
}

function namesText(detail: DecisionDetail): string {
  const names = detail.approvers ?? []
  const more = (detail.approverCount ?? 0) - names.length

  return more > 0
    ? t('caseDetail.decision.approversMore', { names: names.join(', '), n: number(more) })
    : t('caseDetail.decision.approvers', { names: names.join(', ') })
}

function dismiss(id: number): void {
  rememberDismissed(id)
  dismissed.value = new Set([...dismissed.value, id])
}

const withdraw = useMutation({
  mutationFn: (id: number) => decisionApi.withdraw(id, null),
  onSuccess: () => {
    toasts.success(t('caseDetail.decision.withdrawn'))
    void client.invalidateQueries({ queryKey: decisionKey(props.caseId) })
    void client.invalidateQueries({ queryKey: queryKeys.service('Case') })
    void client.invalidateQueries({ queryKey: decisionAllKey(props.caseId) })
  },
  onError: (error) => toasts.apiError(error),
})
</script>

<template>
  <section
    v-if="rows.length > 0 || outcomes.length > 0"
    class="flex flex-col gap-2"
    data-testid="decision-banner"
  >
    <div
      v-for="request in rows"
      :key="request.id"
      class="alert alert-info alert-soft flex items-start gap-3"
      role="status"
      data-testid="decision-pending"
    >
      <Hourglass class="mt-0.5 size-5 shrink-0" aria-hidden="true" />
      <div class="flex min-w-0 flex-1 flex-col gap-1">
        <span class="text-sm font-medium">
          {{ t('caseDetail.decision.banner', { kind: kindText(request.kind) }) }}
        </span>
        <span class="text-xs">
          {{
            t('caseDetail.decision.askedBy', {
              user: request.requester,
              when: formatWhen(request.createdDate, locale),
            })
          }}
        </span>
        <details
          v-if="detailOf(request.id)"
          class="collapse collapse-arrow rounded-box border border-base-300 bg-base-100/60"
          :open="cards.isOpen('caseDecision:details')"
          @toggle="cards.toggled('caseDecision:details', $event)"
        >
          <summary class="collapse-title min-h-0 px-3 py-1.5 text-xs font-medium">
            {{ t('caseDetail.decision.details') }}
          </summary>
          <div class="collapse-content flex flex-col gap-1 px-3 pb-2">
            <span
              v-if="detailOf(request.id)?.definitionName || detailOf(request.id)?.definitionKey"
              class="text-xs"
              data-testid="decision-process"
            >
              {{
                t('caseDetail.decision.process', {
                  process:
                    detailOf(request.id)?.definitionName ??
                    detailOf(request.id)?.definitionKey ??
                    '',
                })
              }}
            </span>
            <span class="text-xs" data-testid="decision-waiting">{{
              waitingText(detailOf(request.id) as DecisionDetail)
            }}</span>
            <span class="text-xs" data-testid="decision-expiry">
              {{
                request.expiresDate
                  ? t('caseDetail.decision.expires', {
                      when: formatWhen(request.expiresDate, locale),
                    })
                  : t('caseDetail.decision.noExpiry')
              }}
            </span>
            <span class="text-xs" data-testid="decision-four-eyes">
              {{
                request.requester === userName
                  ? t('caseDetail.decision.fourEyesYou')
                  : t('caseDetail.decision.fourEyes', { user: request.requester })
              }}
            </span>
            <template v-if="approverState(detailOf(request.id) as DecisionDetail) === 'viewer'">
              <span class="text-xs font-medium" data-testid="decision-you-can-approve">
                {{ t('caseDetail.decision.viewerCanApprove') }}
              </span>
            </template>
            <span
              v-else-if="approverState(detailOf(request.id) as DecisionDetail) === 'onlyRequester'"
              class="text-xs font-medium"
              data-testid="decision-only-requester"
            >
              {{
                request.requester === userName
                  ? t('caseDetail.decision.onlyRequesterYou')
                  : t('caseDetail.decision.onlyRequester', { user: request.requester })
              }}
            </span>
            <span
              v-else-if="approverState(detailOf(request.id) as DecisionDetail) === 'nobody'"
              class="text-xs font-medium"
              data-testid="decision-nobody"
            >
              {{ t('caseDetail.decision.nobody') }}
            </span>
            <span
              v-else-if="approverState(detailOf(request.id) as DecisionDetail) === 'named'"
              class="text-xs"
              data-testid="decision-approvers"
            >
              {{ namesText(detailOf(request.id) as DecisionDetail) }}
            </span>
          </div>
        </details>
        <RouterLink
          v-if="monitor"
          class="link text-xs"
          :to="{ name: 'adminProcessStatus' }"
          data-testid="decision-all-link"
        >
          {{ t('caseDetail.decision.allWaiting') }}
        </RouterLink>
      </div>
      <div
        v-if="mayWithdraw(request.requester)"
        key="withdraw"
        class="tooltip tooltip-left"
        :data-tip="t('caseDetail.cardHints.withdraw')"
      >
        <button
          type="button"
          class="btn btn-sm"
          :disabled="withdraw.isPending.value"
          data-testid="decision-withdraw"
          @click="withdraw.mutate(request.id)"
        >
          {{ t('caseDetail.decision.withdraw') }}
        </button>
      </div>
    </div>

    <div
      v-for="request in outcomes"
      :key="`outcome-${request.id}`"
      class="alert alert-soft flex items-start gap-3"
      :class="
        request.state === 2
          ? 'alert-success'
          : request.state === 5
            ? 'alert-error'
            : 'alert-warning'
      "
      role="status"
      :data-testid="`decision-outcome-${request.id}`"
    >
      <CircleCheck v-if="request.state === 2" class="mt-0.5 size-5 shrink-0" aria-hidden="true" />
      <CircleX v-else-if="request.state === 5" class="mt-0.5 size-5 shrink-0" aria-hidden="true" />
      <TriangleAlert v-else class="mt-0.5 size-5 shrink-0" aria-hidden="true" />
      <div class="flex min-w-0 flex-1 flex-col gap-1">
        <span class="text-sm font-medium">
          {{
            t(`caseDetail.decision.outcome.${request.state}`, {
              kind: kindText(request.kind),
              why: t(`caseDetail.decision.failed.${failureKey(request.errorCode)}`),
            })
          }}
        </span>
        <span v-if="request.decisionReason" class="text-xs">
          {{ t('caseDetail.decision.reason', { reason: request.decisionReason }) }}
        </span>
        <span class="text-xs">
          {{
            request.decidedUser
              ? t('caseDetail.decision.decidedBy', {
                  user: request.decidedUser,
                  when: formatWhen(request.decidedDate ?? null, locale),
                })
              : formatWhen(request.decidedDate ?? null, locale)
          }}
        </span>
      </div>
      <div class="tooltip tooltip-left" :data-tip="t('caseDetail.cardHints.dismiss')">
        <button
          type="button"
          class="btn btn-sm"
          :data-testid="`decision-dismiss-${request.id}`"
          @click="dismiss(request.id)"
        >
          {{ t('caseDetail.decision.dismiss') }}
        </button>
      </div>
    </div>
  </section>
</template>
