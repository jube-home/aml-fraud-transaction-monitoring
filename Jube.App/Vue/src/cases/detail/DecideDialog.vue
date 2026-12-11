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
import { useDirtyGuard } from '../../composables/useDirtyGuard'
import {
  computed,
  nextTick,
  ref,
  useId,
  useSlots,
  useTemplateRef,
  watch,
  type Component,
} from 'vue'
import { useI18n } from 'vue-i18n'
import { X } from 'lucide-vue-next'
import ProblemAlert from '../../components/ProblemAlert.vue'
import HotkeyHint from '../../hotkeys/HotkeyHint.vue'
import { wrapTab } from '../../hotkeys/focusWrap'
import { isSubmitKey, submitButton, submitTarget } from '../../hotkeys/submitKey'
import { useConfirmStore } from '../../stores/confirm'

const props = withDefaults(
  defineProps<{
    open: boolean
    title: string
    icon: Component
    testid: string
    wide?: boolean
    size?: 'sm' | 'md' | 'lg'
    subtitle?: string
    problem?: string
    dirty?: boolean
    loading?: boolean
    autofocus?: string
    returnTo?: string
  }>(),
  { dirty: undefined },
)

const emit = defineEmits<{ close: [] }>()

const { t } = useI18n()
const dialog = useTemplateRef<HTMLDialogElement>('dialog')
const confirm = useConfirmStore()
const slots = useSlots()
const widths = { sm: 'max-w-lg', md: 'w-11/12 max-w-3xl', lg: 'w-11/12 max-w-5xl' } as const
const sized = computed(() => props.size ?? (props.wide ? 'lg' : 'sm'))
const fixed = computed(
  () => props.size !== undefined || Boolean(slots.footer) || Boolean(slots.tabs),
)
const titleId = `${useId()}-title`
const subtitleId = `${useId()}-subtitle`
const content = useTemplateRef<HTMLElement>('content')
const defaultReturn = '[data-testid="case-title"]'
const firstControl =
  'input:not([type=hidden], [type=file], [type=checkbox], [type=radio], :disabled), textarea:not(:disabled), select:not(:disabled)'
let launcher: HTMLElement | null = null
let launcherTestId = ''
const edited = ref(false)
const box = useTemplateRef<HTMLElement>('box')
const submittable = ref(false)
const typedInto = 'textarea, input:not([type=checkbox], [type=radio], [type=file], [type=range])'

function onInput(event: Event): void {
  if (event.target instanceof Element && event.target.matches(typedInto)) edited.value = true
}

function onTyped(event: Event): void {
  onInput(event)
  refresh()
}

function holdsText(): boolean {
  const fields = dialog.value?.querySelectorAll<HTMLInputElement | HTMLTextAreaElement>(typedInto)

  return [...(fields ?? [])].some((field) => field.value.trim() !== '')
}

function refresh(): void {
  void nextTick(() => {
    submittable.value = submitButton(box.value) !== null
  })
}

function onKeydown(event: KeyboardEvent): void {
  if (event.defaultPrevented || wrapTab(event, box.value) || !isSubmitKey(event)) return

  const target = submitTarget(box.value)

  if (target === null) return

  event.preventDefault()
  target.click()
}

function visible(element: HTMLElement): boolean {
  return element.checkVisibility?.({ visibilityProperty: true }) ?? true
}

function remember(): void {
  const active = document.activeElement

  launcher = null
  launcherTestId = ''

  if (!(active instanceof HTMLElement) || active === document.body || active.closest('dialog'))
    return

  launcher = active
  launcherTestId = active.dataset.testid ?? ''
}

function launcherNow(): HTMLElement | null {
  if (launcher?.isConnected && visible(launcher)) return launcher

  if (launcherTestId === '') return null

  return (
    [...document.querySelectorAll<HTMLElement>('[data-testid]')].find(
      (element) => element.dataset.testid === launcherTestId && visible(element),
    ) ?? null
  )
}

function quieten(target: HTMLElement): void {
  const tip = target.closest<HTMLElement>('.tooltip')

  if (tip === null) return

  const wake = (): void => {
    delete tip.dataset.tipQuiet
    tip.removeEventListener('pointerenter', wake)
    target.removeEventListener('blur', wake)
  }

  tip.dataset.tipQuiet = ''
  tip.addEventListener('pointerenter', wake)
  target.addEventListener('blur', wake)
}

function restore(): void {
  const active = document.activeElement

  if (
    active instanceof HTMLElement &&
    active !== document.body &&
    !dialog.value?.contains(active) &&
    active.closest('dialog[open]')
  )
    return

  const target =
    launcherNow() ??
    document.querySelector<HTMLElement>(props.returnTo ?? defaultReturn) ??
    document.querySelector<HTMLElement>(defaultReturn)

  if (target) {
    quieten(target)
    target.focus({ preventScroll: true })
  }

  launcher = null
  launcherTestId = ''
}

function focusEntry(): void {
  const root = content.value

  if (!root || !props.open) return

  const active = document.activeElement

  if (active instanceof Node && root.contains(active) && active !== root) return

  const wanted = props.autofocus ? root.querySelector<HTMLElement>(props.autofocus) : null
  const field = [...root.querySelectorAll<HTMLElement>(firstControl)].find(visible) ?? null
  const primary = submitButton(box.value)
  const target = wanted ?? field ?? (primary && !primary.disabled ? primary : null)

  target?.focus()
}

function unsaved(): boolean {
  return props.open && (props.dirty ?? (edited.value && holdsText()))
}

useDirtyGuard(
  {
    get value() {
      return unsaved()
    },
  },
  () => t('crud.leave'),
)

async function dismiss(): Promise<void> {
  if (unsaved()) {
    const leave = await confirm.ask({
      title: t('story.discard.title'),
      body: t('crud.leave'),
      confirmLabel: t('story.discard.confirm'),
      cancelLabel: t('story.discard.cancel'),
    })

    if (!leave) return
  }

  emit('close')
}

watch(
  () => props.open,
  (open) => {
    edited.value = false

    if (open) {
      remember()
      dialog.value?.showModal()
    } else {
      dialog.value?.close?.()
    }

    refresh()

    void nextTick(() => {
      if (open) focusEntry()
      else restore()
    })
  },
  { flush: 'post' },
)

watch(
  () => props.loading,
  (loading) => {
    if (loading) return

    void nextTick(focusEntry)
  },
  { flush: 'post' },
)
</script>

<template>
  <dialog
    ref="dialog"
    class="modal"
    :data-testid="testid"
    :aria-labelledby="titleId"
    :aria-describedby="subtitle ? subtitleId : undefined"
    :aria-busy="loading ? 'true' : undefined"
    @cancel.prevent="dismiss()"
    @keydown="onKeydown"
  >
    <div
      ref="box"
      class="modal-box flex flex-col gap-4 p-0"
      :class="[widths[sized], fixed ? 'max-h-[calc(100dvh-4rem)] overflow-hidden' : '']"
      @input="onTyped"
      @change="refresh()"
      @click="refresh()"
      @focusin="refresh()"
    >
      <header
        class="flex items-center gap-3 border-b border-base-300 border-t-2 border-t-accent px-5 py-3"
      >
        <span class="grid size-9 shrink-0 place-items-center rounded-field bg-base-200">
          <component :is="icon" class="size-5" aria-hidden="true" />
        </span>
        <div class="flex min-w-0 flex-1 flex-col">
          <h3 :id="titleId" class="text-base heading-title">{{ title }}</h3>
          <p
            v-if="subtitle"
            key="subtitle"
            :id="subtitleId"
            class="truncate text-xs text-base-content/70"
            :data-testid="`${testid}-subtitle`"
          >
            {{ subtitle }}
          </p>
        </div>
        <button
          type="button"
          class="btn btn-sm btn-ghost btn-circle"
          :aria-label="t('caseDetail.decide.cancel')"
          @click="dismiss()"
        >
          <X class="size-4" aria-hidden="true" />
        </button>
      </header>
      <slot name="tabs"></slot>
      <div
        v-if="open"
        key="body"
        ref="content"
        class="flex flex-col gap-4 px-5 pb-5"
        :class="fixed ? 'min-h-0 overflow-x-hidden overflow-y-auto' : ''"
      >
        <ProblemAlert v-if="problem" key="problem" :reasons="[problem]" />
        <div v-if="loading" key="loading" role="status" class="flex flex-col gap-3">
          <span class="sr-only">{{ t('caseDetail.decide.loading') }}</span>
          <div class="skeleton h-32 w-full" aria-hidden="true"></div>
        </div>
        <div
          v-else-if="slots.aside"
          key="split"
          class="grid min-w-0 gap-4"
          :class="sized === 'lg' ? 'lg:grid-cols-[minmax(0,1fr)_18rem]' : ''"
        >
          <div class="flex min-w-0 flex-col gap-4">
            <slot></slot>
          </div>
          <div class="flex min-w-0 flex-col gap-4">
            <slot name="aside"></slot>
          </div>
        </div>
        <slot v-else key="single"></slot>
        <p
          v-if="submittable && !slots.footer && !loading"
          class="flex items-center justify-end gap-1 text-xs text-base-content/70"
          data-testid="decide-submit-key"
        >
          <HotkeyHint spec="mod+enter" />
          {{ t('caseDetail.decide.submitKey') }}
        </p>
      </div>
      <footer
        v-if="open && slots.footer"
        key="footer"
        class="flex flex-wrap items-center gap-3 border-t border-base-300 px-5 py-3"
      >
        <p
          v-if="submittable && !loading"
          class="flex items-center gap-1 text-xs text-base-content/70"
          data-testid="decide-submit-key"
        >
          <HotkeyHint spec="mod+enter" />
          {{ t('caseDetail.decide.submitKey') }}
        </p>
        <fieldset
          class="m-0 ms-auto flex min-w-0 flex-wrap justify-end gap-2 border-0 p-0"
          :disabled="loading"
        >
          <slot name="footer" :dismiss="dismiss"></slot>
        </fieldset>
      </footer>
    </div>
    <div class="modal-backdrop">
      <button
        type="button"
        tabindex="-1"
        :aria-label="t('caseDetail.decide.cancel')"
        @click="dismiss()"
      ></button>
    </div>
  </dialog>
</template>
