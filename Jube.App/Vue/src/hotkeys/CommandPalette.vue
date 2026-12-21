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
import { computed, nextTick, ref, useTemplateRef, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { Search } from 'lucide-vue-next'
import {
  paletteRequests,
  paletteUsed,
  readRecents,
  rememberRecent,
  searchCommands,
  type Command,
} from './commands'
import HotkeyHint from './HotkeyHint.vue'
import { parseRecents, pushRecent, serialiseRecents } from './recents'
import { slotOf, useSlots } from './slots'
import { useEverything } from './useEverything'
import { useJsonPreference } from '../preferences/useJsonPreference'

interface Section {
  title: string
  commands: Command[]
}

const { t } = useI18n()
const panel = useTemplateRef<HTMLElement>('panel')
const field = useTemplateRef<HTMLInputElement>('field')
const open = ref(false)
const query = ref('')
const active = ref(0)
const recents = ref<string[]>([])
let cameFrom: HTMLElement | null = null

const everything = useEverything()
const { slots, pin, unpin } = useSlots()
const remembered = useJsonPreference<string[]>('paletteRecents', parseRecents, serialiseRecents)

function grouped(commands: Command[]): Section[] {
  const byGroup = new Map<string, Command[]>()

  for (const command of commands)
    byGroup.set(command.group, [...(byGroup.get(command.group) ?? []), command])

  return [...byGroup.entries()].map(([title, list]) => ({ title, commands: list }))
}

const sections = computed((): Section[] => {
  const all = open.value ? everything() : []

  if (query.value.trim() !== '') return grouped(searchCommands(all, query.value, recents.value))

  const recent = recents.value
    .map((id) => all.find((command) => command.id === id))
    .filter((command): command is Command => command !== undefined)
  const rest = grouped(all.filter((command) => !command.searchOnly && !recent.includes(command)))

  return recent.length > 0
    ? [{ title: t('palette.group.recent'), commands: recent }, ...rest]
    : rest
})

const rows = computed(() => {
  let index = 0

  return sections.value.map((section) => ({
    title: section.title,
    options: section.commands.map((command) => ({ command, index: index++ })),
  }))
})

const results = computed(() => sections.value.flatMap((section) => section.commands))

function show(): void {
  if (open.value) return

  query.value = ''
  active.value = 0
  recents.value = remembered.value.value.length > 0 ? remembered.value.value : readRecents()
  open.value = true
  paletteUsed.value = true
}

function close(): void {
  open.value = false
  query.value = ''
}

function leave(): void {
  const back = cameFrom

  cameFrom = null
  close()
  field.value?.blur()

  if (back !== null && back.isConnected) back.focus({ preventScroll: true })
}

watch(paletteRequests, () => {
  const current = document.activeElement

  cameFrom =
    current instanceof HTMLElement && current !== field.value && current !== document.body
      ? current
      : null
  field.value?.focus()
  show()
})

watch(open, async (value) => {
  const element = panel.value

  if (element === null) return

  await nextTick()

  if (value && !element.matches?.(':popover-open')) element.showPopover?.()
  else if (!value && element.matches?.(':popover-open')) element.hidePopover?.()
})

watch(query, () => {
  active.value = 0
})

function choose(command: Command): void {
  rememberRecent(command.id)
  void remembered.set(pushRecent(remembered.value.value, command.id))
  cameFrom = null
  close()
  field.value?.blur()
  setTimeout(command.run, 0)
}

function keydown(event: KeyboardEvent): void {
  const count = results.value.length

  if (event.key === 'Escape') {
    event.preventDefault()
    leave()

    return
  }

  if (event.ctrlKey && event.shiftKey && /^Digit[0-9]$/.test(event.code)) {
    event.preventDefault()

    const target = results.value[active.value]

    if (target === undefined) return

    const number = Number(event.code.slice(5))

    if (number === 0) void unpin(target.id)
    else void pin(number, { id: target.id, title: target.title })

    return
  }

  if (event.key === 'ArrowDown') {
    event.preventDefault()
    show()
    active.value = count === 0 ? 0 : (active.value + 1) % count
  } else if (event.key === 'ArrowUp') {
    event.preventDefault()
    active.value = count === 0 ? 0 : (active.value - 1 + count) % count
  } else if (event.key === 'Home' && query.value === '') {
    event.preventDefault()
    active.value = 0
  } else if (event.key === 'End' && query.value === '') {
    event.preventDefault()
    active.value = Math.max(0, count - 1)
  } else if (event.key === 'Enter') {
    event.preventDefault()

    const chosen = results.value[active.value]

    if (chosen !== undefined) choose(chosen)
  }
}

watch(active, async () => {
  await nextTick()
  document.getElementById(`palette-option-${active.value}`)?.scrollIntoView?.({ block: 'nearest' })
})
</script>

<template>
  <div
    role="search"
    :aria-label="t('palette.title')"
    class="min-w-0 max-md:focus-within:absolute max-md:focus-within:inset-x-2 max-md:focus-within:z-10"
    data-testid="palette"
    :data-open="open"
  >
    <label
      class="input input-sm w-10 gap-2 focus-within:w-full md:w-64 md:focus-within:w-64 lg:w-80 lg:focus-within:w-80 [anchor-name:--palette-bar]"
    >
      <Search class="size-4 shrink-0" aria-hidden="true" />
      <span class="sr-only">{{ t('palette.label') }}</span>
      <input
        ref="field"
        v-model="query"
        type="search"
        role="combobox"
        class="grow"
        aria-autocomplete="list"
        aria-controls="palette-list"
        :aria-expanded="open"
        :aria-activedescendant="open && results.length > 0 ? `palette-option-${active}` : undefined"
        autocomplete="off"
        :placeholder="t('palette.label')"
        :title="t('palette.placeholder')"
        data-testid="palette-input"
        @focus="show"
        @input="show"
        @blur="close"
        @keydown="keydown"
      />
      <span class="max-md:hidden" aria-hidden="true"><HotkeyHint spec="mod+k" /></span>
    </label>
    <div
      ref="panel"
      popover="manual"
      class="dropdown dropdown-end bg-base-100 border-base-300 rounded-box mt-2 w-[min(36rem,calc(100vw-1rem))] flex-col border p-2 shadow-lg [&:popover-open]:flex [position-anchor:--palette-bar]"
      data-testid="palette-panel"
    >
      <ul
        id="palette-list"
        role="listbox"
        class="menu menu-sm max-h-[60vh] min-h-0 w-full flex-nowrap overflow-y-auto p-0"
        :aria-label="t('palette.label')"
        data-testid="palette-list"
      >
        <li
          v-if="results.length === 0"
          class="text-base-content/70 px-3 py-6 text-center text-sm"
          role="presentation"
        >
          {{ t('palette.none') }}
        </li>
        <template v-for="section in rows" :key="section.title">
          <li class="menu-title" role="presentation">{{ section.title }}</li>
          <li
            v-for="option in section.options"
            :id="`palette-option-${option.index}`"
            :key="option.command.id"
            role="option"
            :aria-selected="option.index === active"
          >
            <button
              type="button"
              tabindex="-1"
              :class="{ 'menu-active': option.index === active }"
              :data-testid="`palette-option-${option.command.id}`"
              @mousedown.prevent="choose(option.command)"
              @mousemove="active = option.index"
            >
              <span class="min-w-0 flex-1 truncate">{{ option.command.title }}</span>
              <span class="justify-self-end">
                <HotkeyHint
                  v-if="slotOf(slots, option.command.id) !== null"
                  :spec="`ctrl+shift+${slotOf(slots, option.command.id)}`"
                />
                <HotkeyHint v-else-if="option.command.hotkey" :spec="option.command.hotkey" />
              </span>
            </button>
          </li>
        </template>
      </ul>
      <p
        class="text-base-content/70 border-base-300 mt-2 flex flex-wrap items-center gap-x-3 gap-y-1 border-t px-2 pt-2 text-xs"
      >
        <span class="inline-flex items-center gap-1"
          ><HotkeyHint spec="up" /><HotkeyHint spec="down" />{{ t('palette.move') }}</span
        >
        <span class="inline-flex items-center gap-1"
          ><HotkeyHint spec="enter" />{{ t('palette.run') }}</span
        >
        <span class="inline-flex items-center gap-1"
          ><HotkeyHint spec="esc" />{{ t('palette.close') }}</span
        >
        <span class="basis-full">{{ t('palette.pinHint') }}</span>
      </p>
    </div>
  </div>
</template>
