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
import { useId } from 'vue'
import { X } from 'lucide-vue-next'
import { useI18n } from 'vue-i18n'

const props = defineProps<{
  options: string[]
  selected: string[]
  hint: string
  optional: boolean
  exclusive: boolean
}>()
const emit = defineEmits<{ toggle: [option: string]; dismiss: [] }>()

const { t } = useI18n()
const group = `jooby-choice-${useId()}`
</script>

<template>
  <fieldset class="flex max-h-60 min-w-0 flex-col overflow-y-auto px-1 pt-1" data-testid="options">
    <legend class="sr-only">
      {{ props.optional ? t('askJooby.nextSteps') : t('askJooby.options') }}
    </legend>
    <div v-if="props.optional" class="flex items-center gap-2 ps-2">
      <p aria-hidden="true" class="label min-w-0 flex-1 text-xs whitespace-normal">
        {{ t('askJooby.nextSteps') }}
      </p>
      <button
        type="button"
        class="btn btn-ghost btn-xs btn-square"
        :aria-label="t('askJooby.hideNextSteps')"
        data-testid="options-dismiss"
        @click="emit('dismiss')"
      >
        <X aria-hidden="true" class="size-3" />
      </button>
    </div>
    <p v-if="props.hint" class="label px-2 text-xs whitespace-normal">{{ props.hint }}</p>
    <label
      v-for="(option, index) in props.options"
      :key="option"
      class="flex min-w-0 cursor-pointer items-center gap-2 rounded-field px-2 py-1.5 text-xs hover:bg-base-200"
      :class="{ 'bg-primary/10': props.selected.includes(option) }"
    >
      <kbd v-if="!props.optional" aria-hidden="true" class="kbd kbd-sm tabular-nums">{{
        index + 1
      }}</kbd>
      <span dir="auto" class="min-w-0 flex-1 text-start wrap-anywhere">{{ option }}</span>
      <span
        v-if="index === 0 && props.options.length > 1"
        class="badge badge-sm whitespace-nowrap"
        >{{ t('askJooby.recommended') }}</span
      >
      <input
        v-if="props.exclusive"
        type="radio"
        :name="group"
        class="radio radio-primary radio-sm"
        :checked="props.selected.includes(option)"
        @click="emit('toggle', option)"
      />
      <input
        v-else
        type="checkbox"
        class="checkbox checkbox-primary checkbox-sm"
        :checked="props.selected.includes(option)"
        @change="emit('toggle', option)"
      />
    </label>
  </fieldset>
</template>
