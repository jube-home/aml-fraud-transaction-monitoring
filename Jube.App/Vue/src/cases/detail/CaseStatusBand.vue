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
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { Clock } from 'lucide-vue-next'
import { statusStyle } from '../../caseRecord/statusStyle'
import { useFormat } from '../../composables/useFormat'
import { useNow } from '../../composables/useNow'
import { clockText, relativeText } from '../duration'
import { diaryTypeKeys, slaDimensionKeys, slaStateKeys, slaTone, toneClass } from '../labels'
import type { CaseSummary } from '../types'
import { escalationTarget } from './decide'
import { closedStatus } from './operationsApi'
import type { CaseDetail, CaseStatusChoice } from './types'

const statusDwell = 4
const atRisk = 3
const breached = 4
const timeInStatusTrigger = 1
const shownDeadlines = 3

const props = defineProps<{
  detail: CaseDetail
  summary: CaseSummary | undefined
  statuses: CaseStatusChoice[]
  statusName: string
}>()

const { t } = useI18n()
const { number, dateTime } = useFormat()
const now = useNow()

const row = computed(() => props.summary?.case)
const closed = computed(() => props.detail.closedStatusId === closedStatus.closed)
const stay = computed(() => props.summary?.stays?.find((item) => !item.exitedDate))
const since = computed(() => row.value?.statusEnteredDate ?? stay.value?.enteredDate ?? null)

const elapsed = computed(() =>
  since.value ? Math.max(0, (now.value - Date.parse(since.value)) / 60_000) : null,
)

const measure = computed(() =>
  row.value?.serviceLevel?.measures?.find((item) => item.dimension === statusDwell),
)

const limit = computed(() => measure.value?.targetMinutes ?? stay.value?.maxMinutes ?? null)
const over = computed(
  () => limit.value !== null && elapsed.value !== null && elapsed.value >= limit.value,
)

const state = computed(() => {
  if (over.value) return breached

  return measure.value?.state ?? (limit.value === null ? null : 2)
})

const fraction = computed(() => {
  if (!limit.value || elapsed.value === null) return 0

  return Math.min(100, Math.round((elapsed.value / limit.value) * 100))
})

const progressClass = computed(() => {
  if (state.value === breached) return 'progress-error'

  return state.value === atRisk ? 'progress-warning' : 'progress-primary'
})

const target = computed(() => escalationTarget(props.statuses, props.detail.caseWorkflowStatusGuid))

const escalation = computed(() => {
  if (!target.value) return ''

  const current = props.statuses.find(
    (choice) => choice.guid === props.detail.caseWorkflowStatusGuid,
  )
  const key =
    current?.escalationTriggerId === timeInStatusTrigger
      ? 'caseDetail.statusBand.escalatesOnLimit'
      : 'caseDetail.statusBand.escalatesTo'

  return t(key, { status: target.value.name ?? '' })
})

const deadlines = computed(() => {
  const list: { name: string; due: string }[] = []
  const current = row.value

  for (const item of current?.serviceLevel?.measures ?? []) {
    if (item.dimension !== statusDwell && item.state >= atRisk) {
      list.push({
        name: t(slaDimensionKeys[item.dimension] ?? 'cases.sla.resolution'),
        due: item.dueDate,
      })
    }
  }

  const checklistDue = props.summary?.checklist?.nextDueDate

  if (checklistDue) list.push({ name: t('caseDetail.statusBand.checklist'), due: checklistDue })

  if (current?.diary && current.diaryDate) {
    const type = diaryTypeKeys[current.diaryTypeId]

    list.push({
      name: type
        ? `${t('caseDetail.statusBand.diary')}: ${t(type)}`
        : t('caseDetail.statusBand.diary'),
      due: current.diaryDate,
    })
  }

  const risk = current?.risk?.nextDeadline

  if (risk && !list.some((item) => Date.parse(item.due) === Date.parse(risk)))
    list.push({ name: t('caseDetail.statusBand.risk'), due: risk })

  return list.sort((a, b) => Date.parse(a.due) - Date.parse(b.due)).slice(0, shownDeadlines)
})

const closedAfter = computed(() =>
  clockText(
    t,
    (Date.parse(props.detail.closedDate) - Date.parse(props.detail.createdDate)) / 60_000,
    number,
  ),
)

const movedText = computed(() => {
  if (closed.value) return t('caseDetail.header.closed')

  const parts: string[] = []

  if (since.value) parts.push(t('caseDetail.statusBand.since', { date: dateTime(since.value) }))

  if (stay.value?.enteredUser)
    parts.push(t('caseDetail.statusBand.movedBy', { user: stay.value.enteredUser }))

  return parts.join(' · ')
})

const colour = computed(() => statusStyle(props.detail.backColor, props.detail.foreColor))
</script>

<template>
  <section
    class="flex min-w-0 flex-wrap items-center gap-x-4 gap-y-1 rounded-box border border-base-300 px-3 py-1.5 text-xs"
    :aria-label="t('caseDetail.statusBand.label')"
    data-testid="case-status-band"
  >
    <div class="flex min-w-0 items-center gap-2" :title="movedText">
      <span class="badge badge-sm max-w-full gap-1 font-semibold" :style="colour">
        <Clock class="size-3 shrink-0" aria-hidden="true" />
        <span class="truncate" data-testid="case-status">{{ statusName }}</span>
      </span>
      <span v-if="movedText" key="moved" class="sr-only">{{ movedText }}</span>
    </div>

    <span v-if="closed" key="done" class="flex flex-wrap items-center gap-x-2">
      <span class="font-semibold">{{
        t('caseDetail.statusBand.closedAfter', { duration: closedAfter })
      }}</span>
      <span class="font-mono text-base-content/70">{{ dateTime(detail.closedDate) }}</span>
    </span>

    <div v-else-if="!summary" key="loading" class="min-w-24 flex-1" role="status">
      <div class="skeleton h-4 w-full max-w-xs"></div>
      <span class="sr-only">{{ t('cases.loading') }}</span>
    </div>

    <template v-else>
      <div class="flex min-w-0 flex-wrap items-center gap-x-2" data-testid="case-status-dwell">
        <span class="text-base-content/70">{{ t('caseDetail.statusBand.inStatus') }}</span>
        <time class="font-semibold tabular-nums" data-testid="case-status-elapsed"
          >{{ elapsed === null ? '' : clockText(t, elapsed, number) }}
        </time>
        <span
          v-if="state !== null"
          key="state"
          :class="toneClass[slaTone(state)]"
          data-testid="case-status-sla"
          >{{ t(slaStateKeys[state] ?? 'cases.sla.onTrack') }}</span
        >
        <template v-if="limit !== null && elapsed !== null">
          <progress
            class="progress h-1 w-24"
            :class="progressClass"
            :value="fraction"
            max="100"
            :aria-label="t('caseDetail.statusBand.progress')"
          ></progress>
          <span :class="over ? 'text-error' : 'text-base-content/70'">
            {{
              over
                ? t('caseDetail.statusBand.over', {
                    limit: clockText(t, limit, number),
                    duration: clockText(t, elapsed - limit, number),
                  })
                : t('caseDetail.statusBand.limit', {
                    limit: clockText(t, limit, number),
                    left: clockText(t, limit - elapsed, number),
                  })
            }}
          </span>
        </template>
        <span v-else key="none" class="text-base-content/70">{{
          t('caseDetail.statusBand.noLimit')
        }}</span>
        <span v-if="escalation" key="escalation" class="text-base-content/70">{{
          escalation
        }}</span>
      </div>

      <div
        class="ms-auto flex min-w-0 flex-wrap items-center gap-x-3"
        data-testid="case-status-deadlines"
      >
        <span class="text-base-content/70">{{ t('caseDetail.statusBand.deadlines') }}</span>
        <span v-if="deadlines.length === 0" key="none">{{
          t('caseDetail.statusBand.noDeadlines')
        }}</span>
        <ul v-else key="list" class="flex flex-wrap gap-x-3">
          <li v-for="item in deadlines" :key="`${item.name}-${item.due}`" class="flex gap-1">
            <span>{{ item.name }}</span>
            <span
              class="tabular-nums"
              :class="Date.parse(item.due) < now ? 'font-semibold text-error' : 'font-medium'"
              >{{ relativeText(t, item.due, now, number) }}</span
            >
          </li>
        </ul>
      </div>
    </template>
  </section>
</template>
