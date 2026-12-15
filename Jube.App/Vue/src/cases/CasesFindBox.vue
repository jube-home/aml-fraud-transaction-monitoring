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
import { computed, nextTick, ref, useId } from 'vue'
import { useI18n } from 'vue-i18n'
import FieldHelp from '../components/FieldHelp.vue'
import SearchCard from '../components/SearchCard.vue'
import { useHotkey } from '../hotkeys/useHotkey'
import { complete, suggest, tokenAt } from './findText'
import { useFindFields } from './useFindFields'

const props = defineProps<{ workflow: string }>()
const model = defineModel<string>({ required: true })
const emit = defineEmits<{ search: [] }>()

const { t } = useI18n()
const listId = useId()
const input = ref<HTMLInputElement | null>(null)
const caret = ref(0)
const active = ref(-1)
const open = ref(false)

const names = useFindFields(() => props.workflow)

useHotkey({
  id: 'cases.find',
  spec: '/',
  labelKey: 'hotkeys.cases.find',
  groupKey: 'hotkeys.group.cases',
  handler: () => input.value?.focus(),
})

const options = computed(() =>
  open.value ? suggest(names.value, tokenAt(model.value, caret.value).text) : [],
)

function track(): void {
  caret.value = input.value?.selectionStart ?? model.value.length
  active.value = -1
  open.value = true
}

function accept(name: string): void {
  const next = complete(model.value, caret.value, name)

  model.value = next.text
  caret.value = next.caret
  open.value = false
  active.value = -1

  void nextTick(() => {
    input.value?.focus()
    input.value?.setSelectionRange(next.caret, next.caret)
  })
}

function keydown(event: KeyboardEvent): void {
  if (options.value.length === 0) return

  if (event.key === 'ArrowDown') {
    event.preventDefault()
    active.value = (active.value + 1) % options.value.length
  } else if (event.key === 'ArrowUp') {
    event.preventDefault()
    active.value = active.value <= 0 ? options.value.length - 1 : active.value - 1
  } else if ((event.key === 'Tab' || event.key === 'Enter') && !event.shiftKey) {
    const chosen = options.value[active.value >= 0 ? active.value : 0]

    if (chosen !== undefined && (active.value >= 0 || event.key === 'Tab')) {
      event.preventDefault()
      accept(chosen)
    }
  } else if (event.key === 'Escape') {
    event.preventDefault()
    event.stopPropagation()
    open.value = false
  }
}
</script>

<template>
  <SearchCard
    :title="t('cases.find.label')"
    :submit-label="t('cases.find.submit')"
    submit-testid="case-find-submit"
    form-testid="case-find-form"
    @search="emit('search')"
  >
    <div
      class="relative col-span-full flex w-full min-w-0 items-center gap-1"
      data-testid="case-find-box"
    >
      <label class="input input-sm flex w-full items-center gap-2">
        <span class="sr-only">{{ t('cases.find.label') }}</span>
        <input
          ref="input"
          v-model="model"
          type="search"
          maxlength="600"
          autocomplete="off"
          role="combobox"
          aria-autocomplete="list"
          :aria-expanded="options.length > 0"
          :aria-controls="listId"
          :aria-activedescendant="active >= 0 ? `${listId}-${active}` : undefined"
          :placeholder="t('cases.find.placeholder')"
          data-testid="case-find"
          @input="track"
          @click="track"
          @keyup.left="track"
          @keyup.right="track"
          @keydown="keydown"
          @blur="open = false"
        />
      </label>
      <FieldHelp :label="t('cases.find.label')" :text="t('cases.find.help')" />
      <ul
        v-show="options.length > 0"
        :id="listId"
        role="listbox"
        class="menu menu-sm bg-base-100 rounded-box border-base-300 absolute start-0 top-full z-20 mt-1 w-full border shadow-md"
        data-testid="case-find-options"
      >
        <li
          v-for="(name, index) in options"
          :id="`${listId}-${index}`"
          :key="name"
          role="option"
          :aria-selected="index === active"
        >
          <button
            type="button"
            tabindex="-1"
            :class="{ 'menu-active': index === active }"
            :data-testid="`case-find-option-${name}`"
            @mousedown.prevent="accept(name)"
          >
            <span class="font-mono">{{ name }}:</span>
          </button>
        </li>
      </ul>
    </div>
  </SearchCard>
</template>
