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
import ApprovalCard from './ApprovalCard.vue'
import PlanTracker from './PlanTracker.vue'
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
  () => state.thinking || tracked.value !== null || state.health !== null,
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
        <p class="max-w-md text-xs whitespace-pre-line" data-testid="empty-welcome">
          {{ props.welcome || t('askJooby.empty') }}
        </p>
      </div>
    </div>

    <div
      v-if="state.approvals.length > 0 || state.resume !== null"
      class="flex max-h-[45%] shrink-0 flex-col gap-1.5 overflow-y-auto"
      data-testid="decisions"
    >
      <section
        v-if="state.approvals.length > 0"
        class="flex shrink-0 flex-col gap-2"
        aria-live="polite"
        :aria-label="t('askJooby.approvalTitle')"
        data-testid="approvals"
      >
        <ApprovalCard
          v-for="approval in state.approvals"
          :key="approval.id"
          :approval="approval"
          :disabled="state.busy"
          @decide="props.controller.decideApproval(approval.id, $event)"
        />
      </section>

      <section
        v-if="state.resume !== null && !state.busy"
        class="flex shrink-0 flex-wrap items-center gap-2 rounded-box border border-base-300 bg-base-100 p-3"
        role="group"
        :aria-label="t('askJooby.continueTitle')"
        data-testid="resume"
      >
        <p class="text-xs">{{ t('askJooby.continueHint') }}</p>
        <button
          type="button"
          class="btn btn-primary btn-sm ms-auto"
          data-testid="continue"
          @click="props.controller.continueTurn()"
        >
          {{ t('askJooby.continue') }}
        </button>
      </section>
    </div>

    <JoobyComposer
      :controller="props.controller"
      :offline="props.offline"
      :attachments="props.attachments"
    >
      <template #footer>
        <div
          v-if="statusShown"
          class="flex min-h-8 min-w-0 flex-wrap items-center gap-x-3 gap-y-1 border-t border-base-300 px-2 py-0.5 text-xs"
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
          <PlanTracker
            v-if="tracked"
            :plan="tracked"
            :timing="state.planTiming"
            :running="state.busy"
          />
          <JoobyHealthChip :controller="props.controller" />
        </div>
      </template>
    </JoobyComposer>
  </div>
</template>
