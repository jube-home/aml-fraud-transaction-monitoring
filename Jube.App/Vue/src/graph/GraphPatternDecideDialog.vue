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
import { Gavel } from 'lucide-vue-next'
import DecideDialog from '../cases/detail/DecideDialog.vue'
import { useFormat } from '../composables/useFormat'
import { patternKind } from './patternKinds'
import { patternStateKey, patternStates } from './state'
import type { GraphPattern } from './types'
import { allowedDecisions } from './useGraphFindings'

const props = withDefaults(
  defineProps<{
    open: boolean
    pattern: GraphPattern | null
    initial?: number | null
    busy?: boolean
    problem?: string
    returnTo?: string
  }>(),
  { initial: null, busy: false, problem: '', returnTo: undefined },
)

const emit = defineEmits<{ decide: [stateId: number, caseId: number | null]; close: [] }>()

const { t } = useI18n()
const { fixed, number } = useFormat()
const group = useId()

const choice = ref<number | null>(null)
const start = ref<number | null>(null)
const caseText = ref('')

const allowed = computed(() => allowedDecisions(props.pattern))

const options = computed(() =>
  [
    {
      id: patternStates.cased,
      key: 'cased',
      label: t('graph.decide.option.cased'),
      effect: t('graph.decide.effect.cased'),
    },
    {
      id: patternStates.seen,
      key: 'seen',
      label: t('graph.decide.option.seen'),
      effect: t('graph.decide.effect.seen'),
    },
    {
      id: patternStates.dismissed,
      key: 'dismissed',
      label: t('graph.decide.option.dismissed'),
      effect: t('graph.decide.effect.dismissed'),
    },
  ].filter((option) => allowed.value.includes(option.id)),
)

watch(
  () => props.open,
  (open) => {
    if (!open) return

    caseText.value = ''
    start.value =
      props.initial !== null && allowed.value.includes(props.initial)
        ? props.initial
        : allowed.value.length === 1
          ? allowed.value[0]!
          : null
    choice.value = start.value
  },
  { immediate: true },
)

const kind = computed(() => (props.pattern ? patternKind(props.pattern.kindId) : null))

const name = computed(() => {
  if (!props.pattern) return ''

  return kind.value ? t(kind.value.nameKey) : (props.pattern.kind ?? '')
})

const subtitle = computed(() =>
  props.pattern
    ? `${name.value} · ${props.pattern.anchor?.key ?? ''} ${props.pattern.anchor?.value ?? ''}`.trim()
    : '',
)

const stateLabels = computed<Record<'new' | 'seen' | 'dismissed' | 'cased', string>>(() => ({
  new: t('graph.pattern.state.new'),
  seen: t('graph.pattern.state.seen'),
  dismissed: t('graph.pattern.state.dismissed'),
  cased: t('graph.pattern.state.cased'),
}))

const dirty = computed(() => choice.value !== start.value || String(caseText.value).trim() !== '')

const maximumCaseId = 2_147_483_647

const caseId = computed(() => {
  const value = Number(caseText.value)

  return Number.isInteger(value) && value > 0 && value <= maximumCaseId ? value : null
})

const ready = computed(
  () => choice.value !== null && (choice.value !== patternStates.cased || caseId.value !== null),
)

function confirm(): void {
  if (!ready.value || choice.value === null || props.busy) return

  emit('decide', choice.value, choice.value === patternStates.cased ? caseId.value : null)
}
</script>

<template>
  <DecideDialog
    :open="open"
    :title="t('graph.decide.title')"
    :subtitle="subtitle"
    :icon="Gavel"
    testid="graph-pattern-decide-dialog"
    :dirty="dirty"
    :problem="problem"
    :return-to="returnTo"
    @close="emit('close')"
  >
    <template v-if="pattern">
      <dl
        class="grid grid-cols-3 gap-x-3 rounded-box bg-base-200 p-3 text-xs"
        data-testid="graph-pattern-decide-facts"
      >
        <div class="flex min-w-0 flex-col">
          <dt class="text-base-content/70">{{ t('graph.decide.current') }}</dt>
          <dd class="font-medium">{{ stateLabels[patternStateKey(pattern.stateId)] }}</dd>
        </div>
        <div class="flex min-w-0 flex-col">
          <dt class="text-base-content/70">{{ t('graph.findings.pattern.score') }}</dt>
          <dd class="font-mono tabular-nums">{{ fixed(pattern.score) }}</dd>
        </div>
        <div class="flex min-w-0 flex-col">
          <dt class="text-base-content/70">{{ t('graph.findings.pattern.members') }}</dt>
          <dd class="font-mono tabular-nums">{{ number(pattern.memberCount) }}</dd>
        </div>
      </dl>

      <p
        v-if="options.length === 0"
        key="none"
        class="text-sm"
        role="status"
        data-testid="graph-pattern-decide-none"
      >
        {{ t('graph.decide.none') }}
      </p>

      <form v-else key="form" class="flex flex-col gap-3" @submit.prevent="confirm">
        <fieldset class="fieldset gap-2 p-0">
          <legend class="fieldset-legend">{{ t('graph.decide.legend') }}</legend>
          <label
            v-for="option in options"
            :key="option.id"
            class="flex cursor-pointer items-start gap-3 rounded-box border border-base-300 p-3 has-checked:border-primary has-checked:bg-base-200"
          >
            <input
              v-model="choice"
              type="radio"
              class="radio radio-sm mt-0.5"
              :name="group"
              :value="option.id"
              :data-testid="`graph-pattern-decide-option-${option.key}`"
            />
            <span class="flex min-w-0 flex-col">
              <span class="text-sm font-medium">{{ option.label }}</span>
              <span class="text-xs text-base-content/70">{{ option.effect }}</span>
            </span>
          </label>
        </fieldset>

        <label v-if="choice === patternStates.cased" key="case" class="flex flex-col gap-1 text-xs">
          <span class="text-base-content/70">{{ t('graph.decide.caseId') }}</span>
          <input
            v-model="caseText"
            type="number"
            min="1"
            step="1"
            inputmode="numeric"
            class="input input-sm w-full font-mono tabular-nums"
            data-testid="graph-pattern-case-id"
          />
        </label>
      </form>
    </template>

    <template #footer="{ dismiss }">
      <button
        type="button"
        class="btn btn-sm"
        data-testid="graph-pattern-decide-cancel"
        @click="dismiss()"
      >
        {{ t('graph.decide.cancel') }}
      </button>
      <button
        v-if="options.length > 0"
        key="confirm"
        type="button"
        class="btn btn-sm btn-primary"
        :disabled="!ready || busy"
        data-testid="graph-pattern-decide-confirm"
        @click="confirm"
      >
        <span v-if="busy" key="busy" class="loading loading-spinner loading-xs"></span>
        {{ t('graph.decide.confirm') }}
      </button>
    </template>
  </DecideDialog>
</template>
