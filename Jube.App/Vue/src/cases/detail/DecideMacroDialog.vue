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
import { computed, useId } from 'vue'
import { useI18n } from 'vue-i18n'
import { Zap } from 'lucide-vue-next'
import PanelCard from '../../components/PanelCard.vue'
import { caseSubtitle } from './caseSubtitle'
import DecideDialog from './DecideDialog.vue'
import type { MacroChoice } from './operationsApi'
import type { CaseDetail } from './types'

const props = defineProps<{
  open: boolean
  detail: CaseDetail
  macros: MacroChoice[]
  macroId: number
  busy: boolean
  problem: string
}>()

const emit = defineEmits<{ close: []; choose: [id: number]; run: [id: number] }>()

const { t } = useI18n()
const choiceId = useId()

const chosen = computed(() => props.macros.find((macro) => macro.id === props.macroId) ?? null)
const subtitle = computed(() =>
  caseSubtitle(props.detail.id, props.detail.caseKey, props.detail.caseKeyValue),
)

function choose(event: Event): void {
  emit('choose', Number((event.target as HTMLSelectElement).value))
}

function run(): void {
  if (chosen.value !== null && !props.busy) emit('run', chosen.value.id)
}
</script>

<template>
  <DecideDialog
    :open="open"
    size="md"
    :title="t('caseDetail.decide.tile.macro.label')"
    :subtitle="subtitle"
    :problem="problem"
    :icon="Zap"
    testid="case-macro-dialog"
    @close="emit('close')"
  >
    <form id="case-macro-form" class="flex min-w-0 flex-col" @submit.prevent="run()">
      <PanelCard compact class="min-w-0" :title="t('caseDetail.decide.startCard.macro')">
        <div class="flex min-w-0 flex-col gap-2">
          <label class="text-xs text-base-content/70" :for="choiceId">
            {{ t('caseDetail.decide.startCard.chooseMacro') }}
          </label>
          <select
            :id="choiceId"
            :value="macroId"
            class="select select-sm w-full min-w-0"
            :disabled="busy"
            data-testid="case-macro-choice"
            @change="choose"
          >
            <option :value="0" disabled>{{ t('caseDetail.decide.startCard.chooseMacro') }}</option>
            <option v-for="macro in macros" :key="macro.id" :value="macro.id" dir="auto">
              {{ macro.name }}
            </option>
          </select>
          <p
            v-if="chosen !== null"
            key="description"
            class="text-sm text-base-content/70"
            dir="auto"
            data-testid="case-macro-description"
          >
            {{ chosen.description || t('caseDetail.decide.startCard.macroReady') }}
          </p>
        </div>
      </PanelCard>
    </form>

    <template #footer="{ dismiss }">
      <button type="button" class="btn btn-sm" @click="dismiss">
        {{ t('caseDetail.decide.cancel') }}
      </button>
      <button
        type="submit"
        form="case-macro-form"
        class="btn btn-sm btn-primary"
        :disabled="chosen === null || busy"
        data-testid="case-macro-run"
      >
        {{ t('caseDetail.decide.startCard.run') }}
      </button>
    </template>
  </DecideDialog>
</template>
