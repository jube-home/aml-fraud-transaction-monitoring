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
import { useFormat } from '../composables/useFormat'
import { durationText } from './duration'
import { isolate } from './isolate'
import { enterReasonKeys, exitReasonKeys } from './labels'
import { layoutStays, orderStays } from './stayBar'
import type { CaseStay } from './types'

const props = defineProps<{ stays: CaseStay[] }>()

const { t } = useI18n()
const { number, dateTime } = useFormat()

const rows = computed(() => {
  const ordered = orderStays(props.stays)

  return layoutStays(ordered).map((segment, index) => ({
    stay: ordered[index]!,
    segment,
  }))
})

function minutesText(minutes: number): string {
  return durationText(t, minutes, number)
}

function nameText(stay: CaseStay): string {
  return stay.statusName ?? t('cases.stay.unnamed')
}

function reasonsText(stay: CaseStay): string {
  const entered = t(enterReasonKeys[stay.enterReason] ?? 'cases.stay.created')

  return stay.exitReason === null
    ? entered
    : `${entered} · ${t(exitReasonKeys[stay.exitReason] ?? 'cases.stay.movedOn')}`
}

function enteredText(stay: CaseStay): string {
  return stay.enteredUser
    ? t('cases.stay.enteredBy', {
        date: dateTime(stay.enteredDate),
        user: isolate(stay.enteredUser),
      })
    : t('cases.stay.enteredAt', { date: dateTime(stay.enteredDate) })
}

function overText(minutes: number): string {
  return t('cases.stay.overBy', { duration: minutesText(minutes) })
}

function limitText(entry: (typeof rows.value)[number]): string {
  return t('cases.stay.limitUsed', {
    used: minutesText(entry.stay.minutes),
    limit: minutesText(entry.stay.maxMinutes ?? 0),
  })
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-2" data-testid="stay-bar">
    <ol role="list" class="m-0 flex flex-col gap-1 p-0" data-testid="stay-list">
      <li
        v-for="(entry, index) in rows"
        :key="index"
        :data-current="entry.segment.current"
        :data-breach="entry.segment.breach"
        class="flex min-w-0 flex-col gap-1 rounded-box border border-base-300 px-2 py-1"
        data-testid="stay-row"
      >
        <div class="flex flex-wrap items-center justify-between gap-x-2 gap-y-1">
          <div class="flex min-w-0 flex-wrap items-center gap-1">
            <span class="text-sm font-medium break-words">{{ nameText(entry.stay) }}</span>
            <span v-if="entry.segment.current" key="current" class="badge badge-sm badge-soft">
              {{ t('cases.stay.current') }}
            </span>
          </div>
          <div class="flex flex-wrap items-center gap-1">
            <span class="font-mono text-sm tabular-nums">{{
              minutesText(entry.segment.minutes)
            }}</span>
            <span v-if="entry.segment.breach" key="over" class="badge badge-sm badge-error">
              {{ overText(entry.segment.overMinutes) }}
            </span>
          </div>
        </div>
        <div class="text-xs text-base-content/70">
          {{ enteredText(entry.stay) }}
        </div>
        <div class="text-xs text-base-content/70">{{ reasonsText(entry.stay) }}</div>
        <div v-if="entry.segment.visits > 1" key="visits" class="text-xs text-base-content/70">
          {{
            t('cases.stay.totalVisits', {
              duration: minutesText(entry.segment.totalMinutes),
              count: number(entry.segment.visits),
            })
          }}
        </div>
        <div v-if="entry.segment.used !== null" key="limit" class="flex flex-col gap-0.5">
          <progress
            :class="['progress w-full', entry.segment.breach ? 'progress-error' : '']"
            :value="entry.segment.used"
            :max="entry.stay.maxMinutes ?? 0"
            :aria-label="limitText(entry)"
          ></progress>
          <span class="font-mono text-xs text-base-content/70">{{ limitText(entry) }}</span>
        </div>
      </li>
    </ol>
  </div>
</template>
