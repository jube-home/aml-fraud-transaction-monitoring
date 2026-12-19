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
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import 'deep-chat'
import type { DeepChat } from 'deep-chat'
import type { JoobyController } from './controller'
import {
  auxiliaryStyle,
  avatars,
  chatStyle,
  compactMessageStyles,
  inputAreaStyle,
  messageStyles,
} from './deepChatTheme'
import { createDeepChatSurface } from './deepChatSurface'
import JoobyComposer from './JoobyComposer.vue'
import JoobyHealthChip from './JoobyHealthChip.vue'
import PlanTracker from './PlanTracker.vue'
import { isQuiet } from './turnHealth'
import { useDeepChatDecor } from './useDeepChatDecor'

const props = withDefaults(
  defineProps<{
    controller: JoobyController
    offline: boolean
    attachments: boolean
    welcome?: string
    compact?: boolean
  }>(),
  { welcome: '', compact: false },
)

const { t } = useI18n()
const { decorate } = useDeepChatDecor()
const chat = ref<DeepChat>()
const seconds = ref(0)

let timer: ReturnType<typeof setInterval> | undefined

const state = props.controller.state

const tracked = computed(() => (state.busy || state.resume !== null ? (state.plan ?? null) : null))
const statusShown = computed(
  () =>
    state.thinking || tracked.value !== null || (state.health !== null && !isQuiet(state.health)),
)

function stopTimer(): void {
  clearInterval(timer)
  timer = undefined
}

watch(
  () => state.thinking,
  (thinking) => {
    stopTimer()
    seconds.value = 0

    if (!thinking) return

    const started = Date.now()

    timer = setInterval(() => {
      seconds.value = Math.round((Date.now() - started) / 1000)
    }, 1000)
  },
)

async function onFeedback(event: Partial<MouseEvent>): Promise<void> {
  const button = (event.target as Element | null)?.closest<HTMLButtonElement>(
    'button.jooby-feedback',
  )

  if (!button || button.disabled) return

  const group = button.parentElement!.querySelectorAll<HTMLButtonElement>('button.jooby-feedback')

  group.forEach((each) => {
    each.disabled = true
  })
  button.classList.add('jooby-feedback-chosen')

  const saved = await props.controller.submitFeedback(
    Number(button.dataset.messageId),
    button.dataset.positive === 'true',
  )

  if (saved === undefined) {
    group.forEach((each) => {
      each.disabled = false
    })
    button.classList.remove('jooby-feedback-chosen')
  }
}

async function onFlag(event: Partial<MouseEvent>): Promise<void> {
  const button = (event.target as Element | null)?.closest<HTMLButtonElement>('button.jooby-flag')

  if (!button || button.disabled) return

  button.disabled = true

  const saved = await props.controller.flagAnswer(Number(button.dataset.messageId))

  if (saved === undefined) button.disabled = false
}

onMounted(() => {
  const element = chat.value!

  Object.assign(element, {
    connect: {
      handler: (_: unknown, signals: { onClose: () => void }) => signals.onClose(),
    },
    displayLoadingBubble: false,
    chatStyle,
    inputAreaStyle,
    messageStyles: props.compact ? compactMessageStyles : messageStyles,
    avatars,
    auxiliaryStyle,
    textInput: { disabled: true },
    htmlClassUtilities: {
      'jooby-feedback': { events: { click: onFeedback } },
      'jooby-flag': { events: { click: onFlag } },
    },
  })

  props.controller.attach(createDeepChatSurface(element))

  decorate(element)
})

onBeforeUnmount(() => {
  stopTimer()
  props.controller.attach(undefined)
})
</script>

<template>
  <div class="@container flex h-full min-h-0 flex-col gap-1.5">
    <div class="relative min-h-0 flex-1">
      <deep-chat
        ref="chat"
        class="absolute inset-0"
        :style="{ fontFamily: 'inherit' }"
        data-testid="deep-chat"
      ></deep-chat>
      <div
        v-if="state.conversationId === null || state.empty"
        class="pointer-events-none absolute inset-x-0 top-0 flex flex-col items-center gap-1 pt-6 text-center"
        data-testid="empty-state"
      >
        <img
          src="/images/jooby.png"
          alt=""
          class="h-28 w-auto object-contain"
          width="190"
          height="160"
        />
        <p class="max-w-md text-sm whitespace-pre-line" data-testid="empty-welcome">
          {{ props.welcome || t('askJooby.empty') }}
        </p>
      </div>
    </div>

    <div
      v-if="statusShown"
      class="flex min-h-8 min-w-0 flex-wrap items-center gap-x-3 gap-y-1 text-sm"
      data-testid="run-status"
    >
      <div
        v-if="state.thinking"
        role="status"
        class="flex items-center gap-2"
        data-testid="thinking"
      >
        <img
          src="/images/askjooby-avatar.png"
          alt=""
          class="size-6 rounded-full object-contain animate-gallop motion-reduce:animate-none"
          width="24"
          height="24"
        />
        <span class="hidden animate-canter motion-reduce:animate-none @md:inline">{{
          t('askJooby.thinking')
        }}</span>
        <span class="badge badge-ghost badge-sm font-mono tabular-nums">{{
          t('askJooby.elapsed', { seconds })
        }}</span>
      </div>
      <div v-if="tracked" class="min-w-0 flex-1 basis-32">
        <PlanTracker :plan="tracked" :timing="state.planTiming" :running="state.busy" />
      </div>
      <JoobyHealthChip :controller="props.controller" class="ms-auto" />
    </div>

    <div
      v-if="state.approvals.length > 0 || state.resume !== null || state.options.length > 0"
      class="flex max-h-[45%] shrink-0 flex-col gap-1.5 overflow-y-auto"
      data-testid="decisions"
    >
      <section
        v-if="state.approvals.length > 0"
        class="flex shrink-0 flex-col gap-2 rounded-box border border-warning bg-base-100 p-3"
        role="group"
        aria-live="polite"
        :aria-label="t('askJooby.approvalTitle')"
        data-testid="approvals"
      >
        <div v-for="approval in state.approvals" :key="approval.id" class="flex flex-col gap-2">
          <p class="text-sm font-semibold">{{ approval.summary }}</p>
          <p class="text-xs">
            {{ t('askJooby.approvalTool') }}
            <bdi dir="ltr" class="font-mono">{{ approval.tool }}</bdi>
          </p>
          <pre
            dir="ltr"
            class="max-h-40 overflow-auto rounded-field border border-base-300 bg-base-200 p-2 text-start font-mono text-xs wrap-anywhere whitespace-pre-wrap"
            >{{ approval.detail }}</pre>
          <div class="flex flex-wrap justify-end gap-2">
            <button
              type="button"
              class="btn btn-sm"
              data-testid="decline"
              :disabled="state.busy"
              @click="props.controller.decideApproval(approval.id, false)"
            >
              {{ t('askJooby.decline') }}
            </button>
            <button
              type="button"
              class="btn btn-primary btn-sm"
              data-testid="approve"
              :disabled="state.busy"
              @click="props.controller.decideApproval(approval.id, true)"
            >
              {{ t('askJooby.approve') }}
            </button>
          </div>
        </div>
      </section>

      <section
        v-if="state.resume !== null && !state.busy"
        class="flex shrink-0 flex-wrap items-center gap-2 rounded-box border border-base-300 bg-base-100 p-3"
        role="group"
        :aria-label="t('askJooby.continueTitle')"
        data-testid="resume"
      >
        <p class="text-sm">{{ t('askJooby.continueHint') }}</p>
        <button
          type="button"
          class="btn btn-primary btn-sm ms-auto"
          data-testid="continue"
          @click="props.controller.continueTurn()"
        >
          {{ t('askJooby.continue') }}
        </button>
      </section>

      <fieldset
        v-if="state.options.length > 0"
        class="fieldset min-w-0 shrink-0 grid-cols-[minmax(0,1fr)] rounded-box border border-base-300 bg-base-100 p-3"
        data-testid="options"
      >
        <legend class="fieldset-legend">{{ t('askJooby.options') }}</legend>
        <p v-if="state.hint" class="label">{{ state.hint }}</p>
        <div class="flex flex-wrap gap-2">
          <input
            v-for="option in state.options"
            :key="option"
            type="checkbox"
            class="btn btn-sm h-auto max-w-full rounded-full py-1 whitespace-normal"
            :aria-label="option"
            :checked="state.selected.includes(option)"
            @change="props.controller.toggleOption(option)"
          />
        </div>
        <div class="flex justify-end">
          <button
            type="button"
            class="btn btn-primary btn-sm"
            data-testid="go"
            :disabled="state.selected.length === 0"
            @click="props.controller.send('', false)"
          >
            {{ t('askJooby.go') }}
          </button>
        </div>
      </fieldset>
    </div>

    <JoobyComposer
      :controller="props.controller"
      :offline="props.offline"
      :attachments="props.attachments"
    />
  </div>
</template>
