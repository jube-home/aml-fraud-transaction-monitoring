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
import {
  CalendarClock,
  CalendarDays,
  CalendarOff,
  Clock,
  Globe,
  Info,
  Plus,
  Save,
  ShieldAlert,
  Trash2,
} from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../auth/me'
import FieldHelp from '../components/FieldHelp.vue'
import PanelCard from '../components/PanelCard.vue'
import { useToasts } from '../stores/toasts'
import {
  knownTimeZones,
  maximumHolidays,
  maximumPeriods,
  newPeriod,
  weekdayOrder,
  workingHoursApi,
  workingHoursIssues,
  workingHoursKey,
  workingHoursPermission,
  type WorkingCalendar,
} from './workingHoursApi'
import ApiAlert from '../components/ApiAlert.vue'

const { t, locale } = useI18n()
const toasts = useToasts()
const client = useQueryClient()
const me = useQuery(meQueryOptions)
const allowed = computed(() => hasPermission(me.data.value, workingHoursPermission))

const loaded = useQuery({
  queryKey: workingHoursKey,
  queryFn: () => workingHoursApi.get(),
  enabled: allowed,
  retry: false,
})

const draft = ref<WorkingCalendar | null>(null)
const attempted = ref(false)
const zones = knownTimeZones()

watch(
  () => loaded.data.value,
  (value) => {
    if (value) {
      draft.value = {
        ...value,
        days: value.days.map((d) => ({ ...d })),
        holidays: value.holidays.map((h) => ({ ...h })),
      }
    }
  },
  { immediate: true },
)

const issues = computed(() => (draft.value ? workingHoursIssues(draft.value) : []))

function dayName(day: number): string {
  return new Intl.DateTimeFormat(locale.value, { weekday: 'long', timeZone: 'UTC' }).format(
    new Date(Date.UTC(2026, 0, 4 + day)),
  )
}

function periodsOf(day: number) {
  return (draft.value?.days ?? []).filter((period) => period.dayOfWeek === day)
}

function addPeriod(day: number): void {
  if (draft.value && draft.value.days.length < maximumPeriods) draft.value.days.push(newPeriod(day))
}

function removePeriod(period: WorkingCalendar['days'][number]): void {
  if (draft.value) draft.value.days = draft.value.days.filter((p) => p !== period)
}

function addHoliday(): void {
  if (draft.value && draft.value.holidays.length < maximumHolidays)
    draft.value.holidays.push({ date: '', name: '' })
}

function removeHoliday(holiday: WorkingCalendar['holidays'][number]): void {
  if (draft.value) draft.value.holidays = draft.value.holidays.filter((h) => h !== holiday)
}

const save = useMutation({
  mutationFn: () => workingHoursApi.save(draft.value!),
  onSuccess: () => {
    toasts.success(t('workingHours.saved'))
    void client.invalidateQueries({ queryKey: workingHoursKey })
  },
  onError: (error) => toasts.apiError(error),
})

function submit(): void {
  attempted.value = true

  if (issues.value.length === 0) save.mutate()
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminWorkingHours-page">
    <h1 class="flex items-center gap-2 text-lg font-semibold">
      <Clock class="size-4" aria-hidden="true" />
      {{ t('workingHours.title') }}
      <FieldHelp :label="t('workingHours.title')" :text="t('workingHours.hint')" />
    </h1>

    <div
      v-if="me.isSuccess.value && !allowed"
      key="denied"
      role="alert"
      class="alert alert-error"
      data-testid="hours-denied"
    >
      <ShieldAlert class="size-5" aria-hidden="true" />
      <span>{{ t('workingHours.denied') }}</span>
    </div>

    <ApiAlert v-else-if="loaded.isError.value" key="failed" data-testid="hours-failed">
      {{ t('workingHours.failed') }}
    </ApiAlert>

    <div
      v-else-if="me.isPending.value || (allowed && !draft)"
      key="loading"
      class="flex flex-col gap-3"
      role="status"
      data-testid="hours-loading"
    >
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-12 w-full"></div>
      <div class="skeleton h-64 w-full"></div>
    </div>

    <form
      v-else-if="allowed && draft"
      key="form"
      class="flex min-w-0 flex-col"
      data-testid="hours-form"
      @submit.prevent="submit"
    >
      <section class="card card-border border-base-300 bg-base-100">
        <header
          class="flex flex-wrap items-center gap-3 rounded-t-box border-b-2 border-b-accent bg-primary px-5 py-3 text-primary-content"
        >
          <CalendarClock aria-hidden="true" class="size-5" />
          <h2 class="text-base font-semibold">{{ t('workingHours.title') }}</h2>
          <span class="badge badge-sm font-mono">{{ draft.timeZoneId }}</span>
        </header>

        <div class="flex flex-col gap-4 p-5">
          <div
            v-if="draft.isDefault"
            role="status"
            class="alert alert-info alert-soft text-sm"
            data-testid="hours-default"
          >
            <Info class="size-5" aria-hidden="true" />
            <span>{{ t('workingHours.isDefault') }}</span>
          </div>

          <PanelCard :title="t('workingHours.timeZone')" compact>
            <template #icon>
              <Globe class="size-4" />
            </template>
            <label class="flex flex-col gap-1">
              <span class="label text-xs">{{ t('workingHours.timeZone') }}</span>
              <input
                v-model="draft.timeZoneId"
                type="text"
                list="hours-zones"
                maxlength="100"
                class="input input-sm w-72 max-w-full"
                :aria-invalid="attempted && issues.includes('zone')"
                data-testid="hours-zone"
              />
              <datalist id="hours-zones">
                <option v-for="zone in zones" :key="zone" :value="zone"></option>
              </datalist>
              <span class="text-xs text-secondary">{{ t('workingHours.timeZoneHint') }}</span>
            </label>
          </PanelCard>

          <PanelCard :title="t('workingHours.periods')" compact data-testid="hours-days">
            <template #icon>
              <CalendarDays class="size-4" />
            </template>
            <template #actions>
              <span class="badge badge-primary badge-sm font-mono tabular-nums">{{
                draft.days.length
              }}</span>
            </template>
            <div class="flex flex-col divide-y divide-base-300">
              <div
                v-for="day in weekdayOrder"
                :key="day"
                class="flex flex-wrap items-end gap-3 py-2"
                :data-testid="`hours-day-${day}`"
              >
                <span class="w-28 self-center text-sm font-medium">{{ dayName(day) }}</span>
                <span v-if="periodsOf(day).length === 0" class="self-center text-xs text-secondary">
                  {{ t('workingHours.notWorking') }}
                </span>
                <span
                  v-for="(period, index) in periodsOf(day)"
                  :key="index"
                  class="flex flex-wrap items-end gap-2"
                >
                  <label class="flex flex-col gap-1">
                    <span class="label text-xs">{{ t('workingHours.start') }}</span>
                    <input
                      v-model="period.start"
                      type="text"
                      maxlength="5"
                      class="input input-sm w-24 font-mono"
                      :placeholder="'09:00'"
                      data-testid="hours-start"
                    />
                  </label>
                  <label class="flex flex-col gap-1">
                    <span class="label text-xs">{{ t('workingHours.end') }}</span>
                    <input
                      v-model="period.end"
                      type="text"
                      maxlength="5"
                      class="input input-sm w-24 font-mono"
                      :placeholder="'17:00'"
                      data-testid="hours-end"
                    />
                  </label>
                  <button
                    type="button"
                    class="btn btn-sm btn-ghost"
                    data-testid="hours-remove-period"
                    @click="removePeriod(period)"
                  >
                    <Trash2 class="size-4" aria-hidden="true" />
                    {{ t('workingHours.remove') }}
                  </button>
                </span>
                <button
                  type="button"
                  class="btn btn-sm ms-auto"
                  :data-testid="`hours-add-${day}`"
                  @click="addPeriod(day)"
                >
                  <Plus class="size-4" aria-hidden="true" />
                  {{ t('workingHours.addPeriod') }}
                </button>
              </div>
            </div>
            <p
              v-if="attempted && issues.includes('none')"
              role="alert"
              class="text-xs text-error"
              data-testid="hours-issue-none"
            >
              {{ t('workingHours.issues.none') }}
            </p>
            <p
              v-if="attempted && issues.includes('time')"
              role="alert"
              class="text-xs text-error"
              data-testid="hours-issue-time"
            >
              {{ t('workingHours.issues.time') }}
            </p>
            <p
              v-if="attempted && issues.includes('overlap')"
              role="alert"
              class="text-xs text-error"
              data-testid="hours-issue-overlap"
            >
              {{ t('workingHours.issues.overlap') }}
            </p>
          </PanelCard>

          <PanelCard :title="t('workingHours.holidays')" compact data-testid="hours-holidays">
            <template #icon>
              <CalendarOff class="size-4" />
            </template>
            <template #actions>
              <span class="badge badge-primary badge-sm font-mono tabular-nums">{{
                draft.holidays.length
              }}</span>
              <button
                type="button"
                class="btn btn-sm ms-auto"
                data-testid="hours-add-holiday"
                @click="addHoliday"
              >
                <Plus class="size-4" aria-hidden="true" />
                {{ t('workingHours.addHoliday') }}
              </button>
            </template>
            <p
              v-if="draft.holidays.length === 0"
              class="text-sm text-secondary"
              data-testid="hours-no-holidays"
            >
              {{ t('workingHours.noHolidays') }}
            </p>
            <div
              v-for="(holiday, index) in draft.holidays"
              :key="index"
              class="flex flex-wrap items-end gap-3"
            >
              <label class="flex flex-col gap-1">
                <span class="label text-xs">{{ t('workingHours.date') }}</span>
                <input
                  v-model="holiday.date"
                  type="text"
                  maxlength="10"
                  class="input input-sm w-36 font-mono"
                  :placeholder="'2026-12-25'"
                  data-testid="hours-holiday-date"
                />
              </label>
              <label class="flex flex-col gap-1">
                <span class="label text-xs">{{ t('workingHours.name') }}</span>
                <input
                  v-model="holiday.name"
                  type="text"
                  maxlength="200"
                  class="input input-sm w-64 max-w-full"
                  data-testid="hours-holiday-name"
                />
              </label>
              <button
                type="button"
                class="btn btn-sm btn-ghost"
                data-testid="hours-remove-holiday"
                @click="removeHoliday(holiday)"
              >
                <Trash2 class="size-4" aria-hidden="true" />
                {{ t('workingHours.remove') }}
              </button>
            </div>
            <p
              v-if="attempted && issues.includes('holidayDate')"
              role="alert"
              class="text-xs text-error"
              data-testid="hours-issue-holidayDate"
            >
              {{ t('workingHours.issues.holidayDate') }}
            </p>
            <p
              v-if="attempted && issues.includes('holidayName')"
              role="alert"
              class="text-xs text-error"
              data-testid="hours-issue-holidayName"
            >
              {{ t('workingHours.issues.holidayName') }}
            </p>
            <p
              v-if="attempted && issues.includes('holidayRepeat')"
              role="alert"
              class="text-xs text-error"
              data-testid="hours-issue-holidayRepeat"
            >
              {{ t('workingHours.issues.holidayRepeat') }}
            </p>
          </PanelCard>
        </div>

        <footer
          class="sticky bottom-0 z-10 flex flex-wrap items-center gap-2 rounded-b-box border-t border-base-300 bg-base-100 px-5 py-3"
        >
          <button
            type="submit"
            class="btn btn-sm btn-primary ms-auto"
            :disabled="save.isPending.value"
            data-testid="hours-save"
          >
            <Save class="size-4" aria-hidden="true" />
            {{ t('workingHours.save') }}
          </button>
        </footer>
      </section>
    </form>
  </section>
</template>
