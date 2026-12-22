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
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { useDirtyGuard } from '../../composables/useDirtyGuard'
import { useToasts } from '../../stores/toasts'
import { queryKeys } from '../../api/queryKeys'
import { eventsKey, hookApi, hookKey, hookListKey, modeCorrelate, modeStart } from '../hookApi'
import { triggerKindNames } from '../toolApi'
import { triggerApi, triggersKey, type ProcessTrigger } from '../toolApi'

const activationRuleMatched = 17

const props = defineProps<{ definitionKey: string; saved: boolean; canAdd: boolean }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()

const valid = computed(
  () => props.saved && /^[A-Za-z][A-Za-z0-9_-]{0,63}$/.test(props.definitionKey),
)

const triggers = useQuery({
  queryKey: computed(() => [...triggersKey, props.definitionKey]),
  queryFn: () => triggerApi.list(props.definitionKey),
  enabled: valid,
  retry: false,
})

const events = useQuery({
  queryKey: eventsKey,
  queryFn: () => hookApi.events(),
  enabled: computed(() => props.canAdd),
  staleTime: 60_000,
  retry: false,
})

const hooks = useQuery({
  queryKey: hookListKey,
  queryFn: () => hookApi.list(),
  enabled: computed(() => props.canAdd),
  staleTime: 30_000,
  retry: false,
})

const workflows = useQuery({
  queryKey: queryKeys.service('CaseWorkflow'),
  queryFn: () => hookApi.caseWorkflows(),
  enabled: computed(() => props.canAdd),
  staleTime: 60_000,
  retry: false,
})

const workflowList = computed(() =>
  Array.isArray(workflows.data.value) ? workflows.data.value : [],
)

const list = computed<ProcessTrigger[]>(() =>
  Array.isArray(triggers.data.value) ? triggers.data.value : [],
)
const eventList = computed(() =>
  (Array.isArray(events.data.value) ? events.data.value : []).filter(
    (event) => event.kind !== activationRuleMatched,
  ),
)

const messageNames = computed(() => [
  ...new Set(
    (Array.isArray(hooks.data.value) ? hooks.data.value : [])
      .map((hook) => hook.messageName)
      .filter((name): name is string => typeof name === 'string' && name !== ''),
  ),
])

const eventKind = ref(1)
const mode = ref(modeStart)
const message = ref('')
const workflowId = ref(0)

const draft = computed(() =>
  JSON.stringify([eventKind.value, mode.value, message.value.trim(), workflowId.value]),
)
const clean = ref(draft.value)

useDirtyGuard(
  computed(() => draft.value !== clean.value),
  () => t('crud.leave'),
)

const chosenEvent = computed(() => eventList.value.find((event) => event.kind === eventKind.value))
const messageInvalid = computed(() => mode.value === modeCorrelate && message.value.trim() === '')

const add = useMutation({
  mutationFn: () =>
    triggerApi.add({
      definitionKey: props.definitionKey,
      eventKindId: eventKind.value,
      scopeId: workflowId.value,
      modeId: mode.value,
      messageName: mode.value === modeCorrelate ? message.value.trim() : null,
    }),
  onSuccess: () => {
    void client.invalidateQueries({ queryKey: triggersKey })
    void client.invalidateQueries({ queryKey: hookKey })
    toasts.success(t('editor.triggers.added'))
    message.value = ''
    clean.value = draft.value
  },
  onError: (error) => toasts.apiError(error),
})
</script>

<template>
  <fieldset class="fieldset" data-testid="editor-triggers">
    <legend class="fieldset-legend">{{ t('editor.triggers.heading') }}</legend>
    <p class="text-base-content/70 text-xs">{{ t('editor.triggers.hint') }}</p>

    <p v-if="!saved" class="text-base-content/70 text-xs" data-testid="editor-triggers-unsaved">
      {{ t('editor.triggers.unsaved') }}
    </p>
    <p
      v-else-if="triggers.isError.value"
      role="alert"
      class="text-error text-xs"
      data-testid="editor-triggers-failed"
    >
      {{ t('editor.triggers.loadFailed') }}
    </p>
    <p v-else-if="list.length === 0" class="text-sm" data-testid="editor-triggers-none">
      {{ t('editor.triggers.none') }}
    </p>
    <ul v-else class="flex flex-col gap-1 text-sm" data-testid="editor-triggers-list">
      <li
        v-for="trigger in list"
        :key="`${trigger.kindId}-${trigger.id}`"
        class="flex flex-wrap items-center gap-1"
        :data-testid="`editor-trigger-${triggerKindNames[trigger.kindId]}-${trigger.id}`"
      >
        <span class="badge badge-xs" :class="trigger.enabled ? 'badge-success' : 'badge-ghost'">
          {{ trigger.enabled ? t('editor.triggers.on') : t('editor.triggers.off') }}
        </span>
        <span>{{ trigger.summary }}</span>
      </li>
    </ul>

    <template v-if="saved && canAdd">
      <label class="flex flex-col gap-1 text-sm">
        <span class="font-semibold">{{ t('editor.triggers.event') }}</span>
        <select
          v-model.number="eventKind"
          class="select select-sm w-full"
          data-testid="editor-trigger-event"
        >
          <option v-for="event in eventList" :key="event.kind" :value="event.kind">
            {{ event.name }}
          </option>
        </select>
        <span v-if="chosenEvent !== undefined" class="text-base-content/70 text-xs">
          {{ t('editor.triggers.exposes', { variables: chosenEvent.variables.join(', ') }) }}
        </span>
      </label>

      <label class="flex flex-col gap-1 text-sm">
        <span class="font-semibold">{{ t('editor.triggers.mode') }}</span>
        <select
          v-model.number="mode"
          class="select select-sm w-full"
          data-testid="editor-trigger-mode"
        >
          <option :value="modeStart">{{ t('editor.triggers.modeStart') }}</option>
          <option :value="modeCorrelate">{{ t('editor.triggers.modeMessage') }}</option>
        </select>
        <span class="text-base-content/70 text-xs">
          {{
            mode === modeStart
              ? t('editor.triggers.startExplained')
              : t('editor.triggers.messageExplained')
          }}
        </span>
      </label>

      <label v-if="mode === modeCorrelate" class="flex flex-col gap-1 text-sm">
        <span class="font-semibold">{{ t('editor.triggers.messageName') }}</span>
        <input
          v-model="message"
          type="text"
          maxlength="100"
          list="editor-trigger-messages"
          class="input input-sm w-full"
          :aria-invalid="messageInvalid"
          data-testid="editor-trigger-message"
        />
        <datalist id="editor-trigger-messages">
          <option v-for="name in messageNames" :key="name" :value="name"></option>
        </datalist>
      </label>

      <label class="flex flex-col gap-1 text-sm">
        <span class="font-semibold">{{ t('editor.triggers.workflow') }}</span>
        <select
          v-model.number="workflowId"
          class="select select-sm w-full"
          required
          data-testid="editor-trigger-workflow"
        >
          <option :value="0" disabled>{{ t('editor.triggers.workflowChoose') }}</option>
          <option v-for="workflow in workflowList" :key="workflow.id" :value="workflow.id">
            {{ workflow.name }}
          </option>
        </select>
      </label>

      <div>
        <button
          type="button"
          class="btn btn-sm"
          :disabled="
            add.isPending.value || workflowId === 0 || messageInvalid || eventList.length === 0
          "
          data-testid="editor-trigger-add"
          @click="add.mutate()"
        >
          {{ t('editor.triggers.add') }}
        </button>
      </div>
    </template>
    <p v-else-if="saved" class="text-base-content/70 text-xs" data-testid="editor-triggers-denied">
      {{ t('editor.triggers.denied') }}
    </p>
  </fieldset>
</template>
