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
import { computed, onBeforeUnmount, onMounted, ref, useTemplateRef, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { Keyboard, X } from 'lucide-vue-next'
import { helpRequests, installHotkeys, pending } from './dispatcher'
import { openPalette } from './commands'
import HotkeyHint from './HotkeyHint.vue'
import { display } from './keys'
import { hotkeys, labelOf, registerHotkey, type Hotkey } from './registry'
import { slotNumbers, useSlots } from './slots'
import { useEverything } from './useEverything'
import { useToasts } from '../stores/toasts'

const { t } = useI18n()
const toasts = useToasts()
const everything = useEverything()
const { slots } = useSlots()
const dialog = useTemplateRef<HTMLDialogElement>('dialog')
const open = ref(false)
const filter = ref('')

let uninstall: (() => void) | undefined
let release: (() => void) | undefined
let releasePalette: (() => void) | undefined
let releaseSlots: (() => void)[] = []

function runSlot(number: number): void {
  const slot = slots.value[number]

  if (slot === undefined) return

  const command = everything().find((candidate) => candidate.id === slot.id)

  if (command === undefined) toasts.info(t('slots.unavailable', { title: slot.title }))
  else command.run()
}

function show(): void {
  filter.value = ''
  open.value = true
}

function close(): void {
  open.value = false
}

watch(helpRequests, show)

watch(open, (value) => {
  const element = dialog.value

  if (element === null) return

  if (value && !element.open) element.showModal()
  else if (!value && element.open) element.close()
})

onMounted(() => {
  uninstall = installHotkeys()
  release = registerHotkey({
    id: 'hotkeys.help',
    spec: '?',
    labelKey: 'hotkeys.help',
    groupKey: 'hotkeys.group.global',
    handler: show,
    whileModal: false,
  })
  releasePalette = registerHotkey({
    id: 'palette.open',
    spec: 'mod+k',
    labelKey: 'hotkeys.palette',
    groupKey: 'hotkeys.group.global',
    handler: openPalette,
    whileTyping: true,
  })
  releaseSlots = slotNumbers.map((number) =>
    registerHotkey({
      id: `slot.${number}`,
      spec: `ctrl+shift+${number}`,
      labelKey: 'hotkeys.slot',
      label: () => t('slots.run', { title: slots.value[number]?.title ?? '' }),
      groupKey: 'hotkeys.group.slots',
      enabled: () => slots.value[number] !== undefined,
      handler: () => runSlot(number),
      whileTyping: true,
    }),
  )
})

onBeforeUnmount(() => {
  uninstall?.()
  release?.()
  releasePalette?.()
  releaseSlots.forEach((release) => release())
})

const chordLabel = computed(
  () => `${pending.value?.prefix.join(' ') ?? ''} ${t('hotkeys.then')}\u2026`,
)

interface Group {
  groupKey: string
  rows: Hotkey[]
}

const groups = computed<Group[]>(() => {
  const wanted = filter.value.trim().toLowerCase()
  const byGroup = new Map<string, Hotkey[]>()

  for (const hotkey of hotkeys.value) {
    const text = `${labelOf(hotkey, t)} ${display(hotkey.spec).flat().join(' ')}`.toLowerCase()

    if (wanted !== '' && !text.includes(wanted)) continue

    byGroup.set(hotkey.groupKey, [...(byGroup.get(hotkey.groupKey) ?? []), hotkey])
  }

  return [...byGroup.entries()].map(([groupKey, rows]) => ({
    groupKey,
    rows: rows.sort((a, b) => a.order - b.order),
  }))
})
</script>

<template>
  <div class="contents">
    <dialog ref="dialog" class="modal" data-testid="hotkey-help" @close="close" @cancel="close">
      <div class="modal-box flex max-h-[80vh] max-w-lg flex-col gap-3">
        <div class="flex items-center gap-2">
          <Keyboard class="size-5" aria-hidden="true" />
          <h2 class="text-base font-semibold">{{ t('hotkeys.title') }}</h2>
          <button
            type="button"
            class="btn btn-ghost btn-sm btn-square ms-auto"
            :aria-label="t('hotkeys.close')"
            data-testid="hotkey-help-close"
            @click="close"
          >
            <X class="size-4" aria-hidden="true" />
          </button>
        </div>
        <label class="input input-sm flex w-full items-center gap-2">
          <span class="sr-only">{{ t('hotkeys.filter') }}</span>
          <input
            v-model="filter"
            type="search"
            autocomplete="off"
            :placeholder="t('hotkeys.filter')"
            data-testid="hotkey-help-filter"
          />
        </label>
        <div class="flex min-h-0 flex-col gap-4 overflow-y-auto">
          <p v-if="groups.length === 0" class="text-base-content/70 py-4 text-center text-sm">
            {{ t('hotkeys.none') }}
          </p>
          <section
            v-for="group in groups"
            :key="group.groupKey"
            class="flex flex-col gap-1"
            :data-testid="`hotkey-group-${group.groupKey}`"
          >
            <h3 class="text-base-content/70 text-xs font-semibold uppercase">
              {{ t(group.groupKey) }}
            </h3>
            <ul class="flex flex-col">
              <li
                v-for="hotkey in group.rows"
                :key="hotkey.id"
                class="border-base-300 flex items-center gap-3 border-b py-1.5 text-sm"
                :data-testid="`hotkey-row-${hotkey.id}`"
              >
                <span class="min-w-0 flex-1">{{ labelOf(hotkey, t) }}</span>
                <HotkeyHint :id="hotkey.id" />
              </li>
            </ul>
          </section>
        </div>
      </div>
      <form method="dialog" class="modal-backdrop">
        <button type="submit" tabindex="-1">{{ t('hotkeys.close') }}</button>
      </form>
    </dialog>

    <div
      v-if="pending !== null"
      class="bg-base-100 border-base-300 rounded-box fixed start-4 bottom-4 z-50 flex max-w-xs flex-col gap-1 border p-3 shadow-lg"
      role="status"
      data-testid="hotkey-chord"
    >
      <span class="text-base-content/70 text-xs font-semibold uppercase">
        {{ chordLabel }}
      </span>
      <ul class="flex flex-col gap-1 text-sm">
        <li v-for="option in pending.options" :key="option.id" class="flex items-center gap-2">
          <kbd class="kbd kbd-sm text-base-content">{{ display(option.spec)[1]?.join('+') }}</kbd>
          <span>{{ labelOf(option, t) }}</span>
        </li>
      </ul>
    </div>
  </div>
</template>
