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
import { Hexagon } from 'lucide-vue-next'
import DecideDialog from '../cases/detail/DecideDialog.vue'
import { useFormat } from '../composables/useFormat'
import { hubOverrides } from './state'
import type { GraphNode } from './types'

const props = withDefaults(
  defineProps<{
    open: boolean
    node: GraphNode | null
    busy?: boolean
    problem?: string
    returnTo?: string
  }>(),
  { busy: false, problem: '', returnTo: undefined },
)

const emit = defineEmits<{ save: [overrideId: number]; close: [] }>()

const { t } = useI18n()
const { number } = useFormat()
const group = useId()

const choice = ref<number>(hubOverrides.none)

watch(
  () => props.open,
  (open) => {
    if (open) choice.value = props.node?.hubOverrideId ?? hubOverrides.none
  },
  { immediate: true },
)

const options = computed(() => [
  {
    id: hubOverrides.none,
    key: 'automatic',
    label: t('graph.findings.hub.automatic'),
    effect: t('graph.decide.hub.automaticEffect'),
  },
  {
    id: hubOverrides.never,
    key: 'never',
    label: t('graph.findings.hub.never'),
    effect: t('graph.decide.hub.neverEffect'),
  },
  {
    id: hubOverrides.always,
    key: 'always',
    label: t('graph.findings.hub.always'),
    effect: t('graph.decide.hub.alwaysEffect'),
  },
])

const subtitle = computed(() =>
  props.node ? `${props.node.key ?? ''} ${props.node.value ?? ''}`.trim() : '',
)

const changed = computed(() => props.node !== null && choice.value !== props.node.hubOverrideId)

function save(): void {
  if (changed.value && !props.busy) emit('save', choice.value)
}
</script>

<template>
  <DecideDialog
    :open="open"
    :title="t('graph.decide.hub.title')"
    :subtitle="subtitle"
    :icon="Hexagon"
    testid="graph-hub-override-dialog"
    :dirty="changed"
    :problem="problem"
    :return-to="returnTo"
    @close="emit('close')"
  >
    <template v-if="node">
      <p class="text-sm" data-testid="graph-hub-override-body">
        {{ t('graph.decide.hub.body', { value: node.value ?? '', count: number(node.degree) }) }}
      </p>
      <form class="flex flex-col gap-3" @submit.prevent="save">
        <fieldset class="fieldset gap-2 p-0">
          <legend class="fieldset-legend">{{ t('graph.decide.hub.legend') }}</legend>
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
              :data-testid="`graph-hub-override-option-${option.key}`"
            />
            <span class="flex min-w-0 flex-col">
              <span class="text-sm font-medium">{{ option.label }}</span>
              <span class="text-xs text-base-content/70">{{ option.effect }}</span>
            </span>
          </label>
        </fieldset>
      </form>
    </template>

    <template #footer="{ dismiss }">
      <button
        type="button"
        class="btn btn-sm"
        data-testid="graph-hub-override-cancel"
        @click="dismiss()"
      >
        {{ t('graph.decide.cancel') }}
      </button>
      <button
        type="button"
        class="btn btn-sm btn-primary"
        :disabled="!changed || busy"
        data-testid="graph-hub-override-confirm"
        @click="save"
      >
        <span v-if="busy" key="busy" class="loading loading-spinner loading-xs"></span>
        {{ t('graph.decide.hub.confirm') }}
      </button>
    </template>
  </DecideDialog>
</template>
