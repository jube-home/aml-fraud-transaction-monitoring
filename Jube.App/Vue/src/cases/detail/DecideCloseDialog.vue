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
import { CircleX } from 'lucide-vue-next'
import PanelCard from '../../components/PanelCard.vue'
import ChecklistGateBanner from '../checklist/ChecklistGateBanner.vue'
import type { ChecklistGate } from '../checklist/types'
import { caseSubtitle } from './caseSubtitle'
import DecideDialog from './DecideDialog.vue'
import type { CaseDetail } from './types'

const props = defineProps<{
  open: boolean
  detail: CaseDetail
  gate: ChecklistGate
  canOpenStep: boolean
  problem: string
  blockedReason: string
  busy: boolean
  reasonIds: number[]
}>()

const reasonId = defineModel<number>('reasonId', { required: true })
const note = defineModel<string>('note', { required: true })

const emit = defineEmits<{
  close: []
  confirm: []
  openChecklist: []
  openStep: []
  override: []
}>()

const { t } = useI18n()

const dirty = computed(() => reasonId.value !== 0 || note.value.trim() !== '')
const subtitle = computed(() =>
  caseSubtitle(props.detail.id, props.detail.caseKey, props.detail.caseKeyValue),
)
const shown = computed(() => props.blockedReason || props.problem)
const disabled = computed(() => props.gate.blocked || props.busy || props.blockedReason !== '')

function submit(): void {
  if (!disabled.value) emit('confirm')
}
</script>

<template>
  <DecideDialog
    :open="open"
    size="md"
    :title="t('caseDetail.decide.close')"
    :subtitle="subtitle"
    :problem="shown"
    :dirty="dirty"
    autofocus="[data-testid=case-close-reason-select]"
    :icon="CircleX"
    testid="case-close-dialog"
    @close="emit('close')"
  >
    <p class="text-sm text-base-content/70">{{ t('caseDetail.decide.closeBody') }}</p>
    <ChecklistGateBanner
      :names="gate.names"
      :steps="gate.steps"
      :can-open-step="canOpenStep"
      :override="gate.override"
      :can-override="gate.canOverride"
      :own="gate.own"
      testid="case-close-gate"
      @open-checklist="emit('openChecklist')"
      @open-step="emit('openStep')"
      @override="emit('override')"
    />
    <form id="case-close-form" class="flex min-w-0 flex-col" @submit.prevent="submit">
      <PanelCard compact class="min-w-0" :title="t('caseDetail.decide.close')">
        <div class="flex min-w-0 flex-col gap-2" data-testid="case-close-reason">
          <label class="flex min-w-0 flex-col gap-1">
            <span class="text-sm">{{ t('caseDetail.decide.closeReason') }}</span>
            <select
              v-model="reasonId"
              class="select select-sm w-full"
              data-testid="case-close-reason-select"
            >
              <option :value="0">{{ t('caseDetail.decide.closeReasonNone') }}</option>
              <option v-for="id in reasonIds" :key="id" :value="id">
                {{ t(`caseDetail.decide.closeReasons.${id}`) }}
              </option>
            </select>
          </label>
          <label class="flex min-w-0 flex-col gap-1">
            <span class="text-sm">{{ t('caseDetail.decide.closeNote') }}</span>
            <textarea
              v-model="note"
              class="textarea w-full"
              rows="3"
              dir="auto"
              maxlength="1000"
              data-testid="case-close-note"
            ></textarea>
          </label>
        </div>
      </PanelCard>
    </form>

    <template #footer="{ dismiss }">
      <button type="button" class="btn btn-sm" data-testid="case-close-cancel" @click="dismiss">
        {{ t('caseDetail.decide.cancel') }}
      </button>
      <button
        type="submit"
        form="case-close-form"
        class="btn btn-sm btn-error"
        data-submit-key
        :disabled="disabled"
        data-testid="case-close-confirm"
      >
        {{ t('caseDetail.decide.close') }}
      </button>
    </template>
  </DecideDialog>
</template>
