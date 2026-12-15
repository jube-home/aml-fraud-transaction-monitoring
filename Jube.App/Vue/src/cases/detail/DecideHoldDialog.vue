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
import { useQuery } from '@tanstack/vue-query'
import { Banknote } from 'lucide-vue-next'
import { useFormat } from '../../composables/useFormat'
import { caseSubtitle } from './caseSubtitle'
import DecideDialog from './DecideDialog.vue'
import HoldActions from './HoldActions.vue'
import HoldLegs from './HoldLegs.vue'
import { dueBy, isPast, rangeText, stateClass, stateText } from './holdText'
import { holdState, operationsApi, type HoldView } from './operationsApi'
import type { CaseDetail } from './types'

const props = withDefaults(defineProps<{ open: boolean; detail: CaseDetail; focus?: string }>(), {
  focus: '',
})

const emit = defineEmits<{ close: [] }>()

const { t } = useI18n()
const format = useFormat()

const holds = useQuery({
  queryKey: computed(() => ['service', 'Case', 'holds', props.detail.id] as const),
  queryFn: () => operationsApi.holds(props.detail.id),
  enabled: computed(() => props.open),
  retry: false,
})

function overdueByPeriod(hold: HoldView): boolean {
  return hold.stateId === holdState.held && !!hold.dueDate && isPast(hold.dueDate)
}

const ordered = computed(() =>
  [...(holds.data.value ?? [])].sort(
    (a, b) =>
      Number(b.entityAnalysisModelInstanceEntryGuid === props.focus) -
        Number(a.entityAnalysisModelInstanceEntryGuid === props.focus) ||
      Number(b.stateId === holdState.held) - Number(a.stateId === holdState.held) ||
      Number(overdueByPeriod(b)) - Number(overdueByPeriod(a)) ||
      Date.parse(b.stampedDate) - Date.parse(a.stampedDate),
  ),
)

const subtitle = computed(() =>
  caseSubtitle(props.detail.id, props.detail.caseKey, props.detail.caseKeyValue),
)
const opening = ref(0)

watch(
  () => props.open,
  () => {
    opening.value += 1
  },
)

function due(hold: HoldView): { label: string; date: string; late: boolean } | null {
  const next = dueBy(hold.dueDate, hold.deadlineDate)

  if (next === null) return null

  const late = isPast(next.date)
  const label =
    next.source === 'period'
      ? t(late ? 'caseDetail.hold.overduePeriod' : 'caseDetail.hold.duePeriod')
      : t(late ? 'caseDetail.hold.overdue' : 'caseDetail.hold.deadline')

  return { label, date: next.date, late }
}
</script>

<template>
  <DecideDialog
    :open="open"
    :title="t('caseDetail.hold.dialogTitle')"
    :icon="Banknote"
    testid="case-hold-dialog"
    size="lg"
    :subtitle="subtitle"
    @close="emit('close')"
  >
    <p class="text-sm text-base-content/70">{{ t('caseDetail.hold.intro') }}</p>
    <div v-if="holds.isPending.value" key="loading" class="skeleton h-32 w-full"></div>
    <div v-else-if="holds.isError.value" key="failed" role="alert" class="alert alert-error">
      <span>{{ t('caseDetail.hold.failed') }}</span>
    </div>
    <p v-else-if="ordered.length === 0" key="none" class="text-sm" data-testid="case-hold-none">
      {{ t('caseDetail.hold.none') }}
    </p>
    <ul v-else key="list" class="flex min-w-0 flex-col gap-3" role="list">
      <li
        v-for="hold in ordered"
        :key="hold.entityAnalysisModelInstanceEntryGuid"
        class="flex min-w-0 flex-col gap-2 rounded-box border border-base-300 bg-base-100 p-4"
        :data-testid="`case-hold-${hold.entityAnalysisModelInstanceEntryGuid}`"
      >
        <header class="flex flex-wrap items-center gap-2">
          <span
            class="badge badge-sm"
            :class="stateClass(hold.stateId)"
            :data-testid="`case-hold-state-${hold.entityAnalysisModelInstanceEntryGuid}`"
            >{{ stateText(t, hold.stateId) }}</span
          >
          <h4 class="min-w-0 text-sm heading-title">
            {{ hold.rangeName }}
            <span class="font-mono text-xs font-normal text-base-content/70">{{
              t('caseDetail.hold.elevation', {
                n: hold.elevation,
                range: rangeText(hold.rangeMinimum, hold.rangeMaximum),
              })
            }}</span>
          </h4>
          <span v-if="hold.entryKeyValue" class="ms-auto font-mono text-xs">{{
            hold.entryKeyValue
          }}</span>
        </header>
        <dl class="grid grid-cols-[max-content_1fr] gap-x-3 gap-y-1 text-sm">
          <dt class="text-xs text-base-content/70">{{ t('caseDetail.hold.heldSince') }}</dt>
          <dd class="text-xs">{{ format.dateTime(hold.stampedDate) }}</dd>
          <template v-if="hold.stateId === 1 && due(hold)">
            <dt class="text-xs text-base-content/70">{{ due(hold)?.label }}</dt>
            <dd class="text-xs" :class="due(hold)?.late ? 'font-medium text-error' : ''">
              {{ format.dateTime(due(hold)?.date ?? '') }}
            </dd>
          </template>
          <template v-if="hold.stateId === 1">
            <dt class="text-xs text-base-content/70">{{ t('caseDetail.hold.hook') }}</dt>
            <dd class="text-xs">
              {{ hold.releaseHookName ?? t('caseDetail.hold.noHook') }}
            </dd>
          </template>
        </dl>
        <p v-if="hold.decision" key="decision" class="text-sm" data-testid="case-hold-decision">
          {{
            t('caseDetail.hold.decision', {
              state: stateText(t, hold.stateId),
              user: hold.decision.actor ?? '',
              when: format.dateTime(hold.decision.date),
            })
          }}
          <span class="block text-xs text-base-content/70">{{
            t('caseDetail.hold.decisionReason', { reason: hold.decision.reason ?? '' })
          }}</span>
        </p>
        <HoldLegs
          :legs="hold.legs"
          :testid="`case-hold-legs-${hold.entityAnalysisModelInstanceEntryGuid}`"
        />
        <HoldActions
          v-if="hold.stateId === 1"
          :key="`actions-${opening}`"
          :case-id="detail.id"
          :hold="hold"
          @pending="emit('close')"
        />
      </li>
    </ul>
    <template #footer="{ dismiss }">
      <button type="button" class="btn btn-sm" data-testid="case-hold-close" @click="dismiss">
        {{ t('crud.close') }}
      </button>
    </template>
  </DecideDialog>
</template>
