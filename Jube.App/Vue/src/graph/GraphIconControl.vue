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
import { computed, ref, useTemplateRef } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import { useApi } from '../api/useApi'
import { lookupChoices, lookupUrl } from '../formModel/lookups'
import type { FormField, RecordValues } from '../formModel/types'
import { fromNodeName, toNodeName } from './edgeEnds'
import { iconComponent, iconNameForNodeKey } from './icons'

const props = defineProps<{ field: FormField; values: RecordValues; disabled?: boolean }>()

const emit = defineEmits<{ change: [name: string, value: unknown] }>()

const { t } = useI18n()

const menu = useTemplateRef<HTMLDetailsElement>('menu')
const filter = ref('')

const url = computed(() => (props.field.lookup ? lookupUrl(props.field.lookup, undefined) : ''))

const options = useQuery({
  queryKey: computed(() => queryKeys.formLookup(url.value ?? '')),
  queryFn: () => useApi<unknown>(url.value!),
  enabled: computed(() => !!url.value),
  retry: false,
})

const choices = computed(() =>
  props.field.lookup ? lookupChoices(options.data.value, props.field.lookup) : [],
)

const shown = computed(() => {
  const wanted = filter.value.trim().toLowerCase()

  return choices.value.filter((choice) => choice.text.toLowerCase().includes(wanted))
})

const current = computed(() => {
  const value = props.values[props.field.name]

  return typeof value === 'string' && value !== '' ? value : null
})

const automatic = computed(() => {
  if (props.field.name === 'fromNodeIcon') return iconNameForNodeKey(fromNodeName(props.values))
  if (props.field.name === 'toNodeIcon') return iconNameForNodeKey(toNodeName(props.values))

  return null
})

const drawn = computed(() => iconComponent(current.value ?? automatic.value))

const label = computed(() =>
  current.value === null
    ? t('adminGraphs.icon.automatic')
    : (choices.value.find((choice) => choice.value === current.value)?.text ?? current.value),
)

function choose(value: unknown): void {
  emit('change', props.field.name, value)
  close()
}

function close(): void {
  menu.value?.removeAttribute('open')
}

function guard(event: Event): void {
  if (props.disabled) event.preventDefault()
}
</script>

<template>
  <details ref="menu" class="dropdown w-full" @keydown.escape.stop="close">
    <summary
      :id="field.name"
      class="btn btn-sm border-base-300 bg-base-100 w-full justify-start font-normal"
      :class="disabled ? 'btn-disabled' : ''"
      :aria-label="`${field.label}: ${label}`"
      :aria-disabled="disabled || undefined"
      :data-testid="`field-${field.name}`"
      @click="guard"
    >
      <component :is="drawn" v-if="drawn" class="size-4" aria-hidden="true" />
      <span class="truncate">{{ label }}</span>
    </summary>
    <div
      class="dropdown-content rounded-box border-base-300 bg-base-100 z-10 mt-1 flex w-72 max-w-full flex-col gap-2 border p-2 shadow"
    >
      <input
        v-model="filter"
        type="search"
        class="input input-sm w-full"
        :placeholder="t('adminGraphs.icon.filter')"
        :aria-label="t('adminGraphs.icon.filter')"
        :data-testid="`icon-filter-${field.name}`"
      />
      <button
        type="button"
        class="btn btn-sm justify-start font-normal"
        :class="current === null ? 'btn-active' : 'btn-ghost'"
        :aria-pressed="current === null"
        data-icon=""
        @click="choose(null)"
      >
        <component
          :is="iconComponent(automatic)"
          v-if="iconComponent(automatic)"
          class="size-4"
          aria-hidden="true"
        />
        {{ t('adminGraphs.icon.automatic') }}
      </button>
      <div class="grid max-h-56 grid-cols-6 gap-1 overflow-x-hidden overflow-y-auto">
        <button
          v-for="choice in shown"
          :key="String(choice.value)"
          type="button"
          class="btn btn-sm btn-square"
          :class="current === choice.value ? 'btn-active' : 'btn-ghost'"
          :aria-pressed="current === choice.value"
          :aria-label="choice.text"
          :title="choice.text"
          :data-icon="String(choice.value)"
          @click="choose(choice.value)"
        >
          <component
            :is="iconComponent(String(choice.value))"
            v-if="iconComponent(String(choice.value))"
            class="size-4"
            aria-hidden="true"
          />
        </button>
      </div>
    </div>
  </details>
</template>
