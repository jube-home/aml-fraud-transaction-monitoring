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
import { computed, ref, useId, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { CalendarClock } from 'lucide-vue-next'
import PanelCard from '../../components/PanelCard.vue'
import { useFormat } from '../../composables/useFormat'
import { isoToLocalInput, localInputToIso } from '../diaryApi'
import { relativeText } from '../duration'
import { caseLabel, closedStatusKeys, diaryTypeKeys } from '../labels'
import type { CaseRow } from '../types'
import { useDiaryActions } from '../useDiaryActions'
import DecideDialog from './DecideDialog.vue'

type Choice = 'set' | 'suspend' | 'clear' | 'resume'
type Step = 'what' | 'when' | 'confirm'

const props = defineProps<{ open: boolean; row: CaseRow }>()

const emit = defineEmits<{ close: [] }>()

const { t } = useI18n()
const { number, dateTime } = useFormat()
const id = useId()

const step = ref<Step>('what')
const picked = ref<Choice | null>(null)
const type = ref('1')
const due = ref('')
const suspendTo = ref('1')

const editable = computed(() => props.row.closedStatusId === 0)
const suspended = computed(() => props.row.closedStatusId === 1 || props.row.closedStatusId === 2)

const choices = computed<Choice[]>(() => {
  if (suspended.value) return ['resume']
  if (!editable.value) return []

  return props.row.diary ? ['set', 'suspend', 'clear'] : ['set', 'suspend']
})

const choice = computed<Choice | null>(() =>
  picked.value !== null && choices.value.includes(picked.value)
    ? picked.value
    : (choices.value[0] ?? null),
)

const dated = computed(() => choice.value === 'set' || choice.value === 'suspend')

watch(
  () => props.open,
  (isOpen) => {
    if (!isOpen) return

    step.value = 'what'
    picked.value = null
    type.value = String(props.row.diary ? props.row.diaryTypeId : 1)
    due.value = isoToLocalInput(props.row.diary ? props.row.diaryDate : null)
    suspendTo.value = '1'
  },
  { immediate: true },
)

const iso = computed(() => localInputToIso(due.value))

const dirty = computed(
  () =>
    (picked.value !== null && picked.value !== choices.value[0]) ||
    type.value !== String(props.row.diary ? props.row.diaryTypeId : 1) ||
    due.value !== isoToLocalInput(props.row.diary ? props.row.diaryDate : null) ||
    suspendTo.value !== '1',
)

const types = computed(() =>
  Object.entries(diaryTypeKeys).map(([value, key]) => ({ value, label: t(key) })),
)

const current = computed(() => {
  if (suspended.value) {
    const status = t(closedStatusKeys[props.row.closedStatusId] ?? 'cases.closedStatus.open')

    return props.row.diaryDate
      ? t('cases.diary.suspend.current', { status, when: dateTime(props.row.diaryDate) })
      : status
  }

  if (!props.row.diary || !props.row.diaryDate) return t('cases.diary.none')

  const name = t(diaryTypeKeys[props.row.diaryTypeId] ?? 'cases.diary.type.review')
  const left = relativeText(t, props.row.diaryDate, Date.now(), number)

  return `${name} · ${dateTime(props.row.diaryDate)} (${left})`
})

function choiceLabel(value: Choice): string {
  switch (value) {
    case 'set':
      return t('cases.diary.dialog.choice.set')
    case 'suspend':
      return t('cases.diary.dialog.choice.suspend')
    case 'clear':
      return t('cases.diary.dialog.choice.clear')
    default:
      return t('cases.diary.dialog.choice.resume')
  }
}

const sentence = computed(() => {
  const when = iso.value === null ? '' : dateTime(iso.value)

  switch (choice.value) {
    case 'set':
      return t('cases.diary.dialog.confirmSet', {
        type: t(diaryTypeKeys[Number(type.value)] ?? 'cases.diary.type.review'),
        when,
      })
    case 'suspend':
      return t('cases.diary.dialog.confirmSuspend', {
        status: t(closedStatusKeys[Number(suspendTo.value)]!),
        when,
      })
    case 'clear':
      return t('cases.diary.dialog.confirmClear')
    default:
      return t('cases.diary.dialog.confirmResume')
  }
})

const { save, suspend, resume, clear } = useDiaryActions(
  () => props.row.caseId,
  () => emit('close'),
)

const busy = computed(
  () =>
    save.isPending.value ||
    suspend.isPending.value ||
    resume.isPending.value ||
    clear.isPending.value,
)

const canNext = computed(() => {
  if (choice.value === null) return false

  return step.value !== 'when' || iso.value !== null
})

function next(): void {
  step.value = step.value === 'what' && dated.value ? 'when' : 'confirm'
}

function back(): void {
  step.value = step.value === 'confirm' && dated.value ? 'when' : 'what'
}

function apply(): void {
  if (choice.value === 'set') save.mutate({ diaryTypeId: Number(type.value), dueDate: iso.value! })
  else if (choice.value === 'suspend')
    suspend.mutate({ closedStatusId: Number(suspendTo.value), diaryDate: iso.value! })
  else if (choice.value === 'clear') clear.mutate()
  else resume.mutate()
}
</script>

<template>
  <DecideDialog
    :open="props.open"
    size="md"
    :title="t('caseDetail.decide.diaryTitle')"
    :subtitle="caseLabel(row.caseId)"
    :icon="CalendarClock"
    testid="case-diary-dialog"
    :dirty="dirty"
    @close="emit('close')"
  >
    <p class="text-sm" data-testid="cases-diary-current">{{ current }}</p>

    <p
      v-if="choices.length === 0"
      key="closed"
      class="text-sm text-base-content/70"
      data-testid="diary-not-open"
    >
      {{ t('cases.diary.notOpen') }}
    </p>

    <PanelCard
      v-else-if="step === 'what'"
      key="what"
      compact
      :title="t('cases.diary.dialog.what')"
      data-testid="diary-step-what"
    >
      <div class="join join-vertical sm:join-horizontal">
        <input
          v-for="value in choices"
          :key="value"
          type="radio"
          :name="`${id}-diary-choice`"
          class="btn btn-sm join-item"
          :aria-label="choiceLabel(value)"
          :checked="choice === value"
          :data-testid="`diary-choice-${value}`"
          @change="picked = value"
        />
      </div>
    </PanelCard>

    <PanelCard
      v-else-if="step === 'when'"
      key="when"
      compact
      :title="t('cases.diary.dialog.when')"
      data-testid="diary-step-when"
    >
      <fieldset v-if="choice === 'set'" key="type" class="fieldset">
        <label class="label" :for="`${id}-diary-type`">{{ t('cases.diary.typeLabel') }}</label>
        <select
          :id="`${id}-diary-type`"
          v-model="type"
          class="select select-sm w-full"
          data-testid="cases-diary-type"
        >
          <option v-for="entry in types" :key="entry.value" :value="entry.value">
            {{ entry.label }}
          </option>
        </select>
      </fieldset>
      <fieldset v-else key="mode" class="fieldset">
        <label class="label" :for="`${id}-suspend-to`">{{
          t('cases.diary.suspend.modeLabel')
        }}</label>
        <select
          :id="`${id}-suspend-to`"
          v-model="suspendTo"
          class="select select-sm w-full"
          data-testid="cases-suspend-to"
        >
          <option value="1">{{ t('cases.closedStatus.suspendOpen') }}</option>
          <option value="2">{{ t('cases.closedStatus.suspendClosed') }}</option>
        </select>
        <p class="text-xs text-base-content/70">{{ t('cases.diary.suspend.hint') }}</p>
      </fieldset>
      <fieldset class="fieldset">
        <label class="label" :for="`${id}-diary-due`">{{ t('cases.diary.dueLabel') }}</label>
        <input
          :id="`${id}-diary-due`"
          v-model="due"
          type="datetime-local"
          class="input input-sm w-full font-mono"
          data-testid="cases-diary-due"
        />
      </fieldset>
    </PanelCard>

    <PanelCard
      v-else
      key="confirm"
      compact
      :title="t('cases.diary.dialog.confirm')"
      data-testid="diary-step-confirm"
    >
      <p class="text-sm" data-testid="diary-sentence">{{ sentence }}</p>
    </PanelCard>

    <template #footer="{ dismiss }">
      <button type="button" class="btn btn-sm" @click="dismiss">
        {{ t('caseDetail.decide.cancel') }}
      </button>
      <button
        v-if="step !== 'what' && choices.length > 0"
        key="back"
        type="button"
        class="btn btn-sm"
        data-testid="diary-back"
        @click="back()"
      >
        {{ t('cases.diary.dialog.back') }}
      </button>
      <button
        v-if="step !== 'confirm'"
        key="next"
        type="button"
        class="btn btn-sm btn-primary"
        :disabled="!canNext"
        data-testid="diary-next"
        @click="next()"
      >
        {{ t('cases.diary.dialog.next') }}
      </button>
      <button
        v-else
        key="apply"
        type="button"
        class="btn btn-sm btn-primary"
        :disabled="busy"
        data-testid="diary-apply"
        @click="apply()"
      >
        {{ choice === null ? '' : choiceLabel(choice) }}
      </button>
    </template>
  </DecideDialog>
</template>
