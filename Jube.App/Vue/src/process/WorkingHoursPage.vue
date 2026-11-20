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
import {Clock} from 'lucide-vue-next'
import {hasPermission, meQueryOptions} from '../auth/me'
import FieldHelp from '../components/FieldHelp.vue'
import {useToasts} from '../stores/toasts'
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

const {t, locale} = useI18n()
const toasts = useToasts()
const client = useQueryClient()
const me = useQuery(meQueryOptions)
const allowed = computed(() => hasPermission(me.data.value, workingHoursPermission))

const loaded = useQuery({queryKey: workingHoursKey, queryFn: () => workingHoursApi.get(), enabled: allowed, retry: false})

const draft = ref<WorkingCalendar | null>(null)
const attempted = ref(false)
const zones = knownTimeZones()

watch(
  () => loaded.data.value,
  (value) => {
    if (value) {
      draft.value = {
        ...value,
        days: value.days.map((d) => ({...d})),
        holidays: value.holidays.map((h) => ({...h})),
      }
    }
  },
  {immediate: true},
)

const issues = computed(() => (draft.value ? workingHoursIssues(draft.value) : []))

function dayName(day: number): string {
  return new Intl.DateTimeFormat(locale.value, {weekday: 'long', timeZone: 'UTC'}).format(new Date(Date.UTC(2026, 0, 4 + day)))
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
  if (draft.value && draft.value.holidays.length < maximumHolidays) draft.value.holidays.push({date: '', name: ''})
}

function removeHoliday(holiday: WorkingCalendar['holidays'][number]): void {
  if (draft.value) draft.value.holidays = draft.value.holidays.filter((h) => h !== holiday)
}

const save = useMutation({
  mutationFn: () => workingHoursApi.save(draft.value!),
  onSuccess: () => {
    toasts.success(t('workingHours.saved'))
    void client.invalidateQueries({queryKey: workingHoursKey})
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
      <Clock class="size-4" aria-hidden="true"/>
      {{ t('workingHours.title') }}
      <FieldHelp :label="t('workingHours.title')" :text="t('workingHours.hint')"/>
    </h1>

    <p v-if="me.isSuccess.value && !allowed" role="alert" class="text-sm" data-testid="hours-denied">
      {{ t('workingHours.denied') }}
    </p>

    <template v-else-if="allowed">
      <p v-if="loaded.isError.value" role="alert" class="alert alert-error text-sm" data-testid="hours-failed">
        {{ t('workingHours.failed') }}
      </p>

      <form v-else-if="draft" class="flex max-w-2xl flex-col gap-4" data-testid="hours-form" @submit.prevent="submit">
        <p v-if="draft.isDefault" class="text-base-content/70 text-sm" data-testid="hours-default">
          {{ t('workingHours.isDefault') }}
        </p>

        <label class="flex flex-col gap-1 text-sm">
          {{ t('workingHours.timeZone') }}
          <input v-model="draft.timeZoneId" type="text" list="hours-zones" maxlength="100" class="input input-sm w-72"
                 :aria-invalid="attempted && issues.includes('zone')" data-testid="hours-zone"/>
          <datalist id="hours-zones">
            <option v-for="zone in zones" :key="zone" :value="zone"></option>
          </datalist>
          <span class="text-base-content/70 text-xs">{{ t('workingHours.timeZoneHint') }}</span>
        </label>

        <fieldset class="fieldset" data-testid="hours-days">
          <legend class="fieldset-legend">{{ t('workingHours.periods') }}</legend>
          <div v-for="day in weekdayOrder" :key="day" class="flex flex-wrap items-center gap-2 py-1"
               :data-testid="`hours-day-${day}`">
            <span class="w-28 text-sm">{{ dayName(day) }}</span>
            <span v-if="periodsOf(day).length === 0" class="text-base-content/70 text-xs">{{ t('workingHours.notWorking') }}</span>
            <span v-for="(period, index) in periodsOf(day)" :key="index" class="flex items-center gap-1">
              <input v-model="period.start" type="text" maxlength="5" class="input input-sm w-20"
                     :placeholder="'09:00'" :aria-label="t('workingHours.start')" data-testid="hours-start"/>
              <span aria-hidden="true">-</span>
              <input v-model="period.end" type="text" maxlength="5" class="input input-sm w-20"
                     :placeholder="'17:00'" :aria-label="t('workingHours.end')" data-testid="hours-end"/>
              <button type="button" class="btn btn-xs" data-testid="hours-remove-period" @click="removePeriod(period)">
                {{ t('workingHours.remove') }}
              </button>
            </span>
            <button type="button" class="btn btn-xs" :data-testid="`hours-add-${day}`" @click="addPeriod(day)">
              {{ t('workingHours.addPeriod') }}
            </button>
          </div>
          <p v-if="attempted && issues.includes('none')" role="alert" class="text-error text-xs" data-testid="hours-issue-none">
            {{ t('workingHours.issues.none') }}
          </p>
          <p v-if="attempted && issues.includes('time')" role="alert" class="text-error text-xs" data-testid="hours-issue-time">
            {{ t('workingHours.issues.time') }}
          </p>
          <p v-if="attempted && issues.includes('overlap')" role="alert" class="text-error text-xs" data-testid="hours-issue-overlap">
            {{ t('workingHours.issues.overlap') }}
          </p>
        </fieldset>

        <fieldset class="fieldset" data-testid="hours-holidays">
          <legend class="fieldset-legend">{{ t('workingHours.holidays') }}</legend>
          <p v-if="draft.holidays.length === 0" class="text-base-content/70 text-xs" data-testid="hours-no-holidays">
            {{ t('workingHours.noHolidays') }}
          </p>
          <div v-for="(holiday, index) in draft.holidays" :key="index" class="flex flex-wrap items-center gap-2 py-1">
            <input v-model="holiday.date" type="text" maxlength="10" class="input input-sm w-32" placeholder="2026-12-25"
                   :aria-label="t('workingHours.date')" data-testid="hours-holiday-date"/>
            <input v-model="holiday.name" type="text" maxlength="200" class="input input-sm w-64"
                   :aria-label="t('workingHours.name')" data-testid="hours-holiday-name"/>
            <button type="button" class="btn btn-xs" data-testid="hours-remove-holiday" @click="removeHoliday(holiday)">
              {{ t('workingHours.remove') }}
            </button>
          </div>
          <div>
            <button type="button" class="btn btn-xs" data-testid="hours-add-holiday" @click="addHoliday">
              {{ t('workingHours.addHoliday') }}
            </button>
          </div>
          <p v-if="attempted && issues.includes('holidayDate')" role="alert" class="text-error text-xs" data-testid="hours-issue-holidayDate">
            {{ t('workingHours.issues.holidayDate') }}
          </p>
          <p v-if="attempted && issues.includes('holidayName')" role="alert" class="text-error text-xs" data-testid="hours-issue-holidayName">
            {{ t('workingHours.issues.holidayName') }}
          </p>
          <p v-if="attempted && issues.includes('holidayRepeat')" role="alert" class="text-error text-xs" data-testid="hours-issue-holidayRepeat">
            {{ t('workingHours.issues.holidayRepeat') }}
          </p>
        </fieldset>

        <div>
          <button type="submit" class="btn btn-sm btn-primary" :disabled="save.isPending.value" data-testid="hours-save">
            {{ t('workingHours.save') }}
          </button>
        </div>
      </form>
    </template>
  </section>
</template>
