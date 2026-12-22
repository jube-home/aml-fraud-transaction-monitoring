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
import { computed, useId } from 'vue'
import { useI18n } from 'vue-i18n'
import type { PendingApproval } from './types'
import {
  codeSegments,
  proposalTags,
  readProposal,
  toolWords,
  words,
  type DecisionSay,
} from './decision'

const props = defineProps<{ approval: PendingApproval; disabled: boolean }>()
const emit = defineEmits<{ decide: [approve: boolean] }>()

const { t } = useI18n()
const titleId = `approval-${useId()}`
const say: DecisionSay = (key, fallback, params) => {
  const path = `askJooby.${key}`
  const text = t(path, params ?? {})

  return text === path ? fallback : text
}

const proposal = computed(() => readProposal(say, props.approval.tool, props.approval.detail))
const tags = computed(() => proposalTags(say, proposal.value))
const segments = computed(() => codeSegments(proposal.value.body))
const named = (name: string) => proposal.value.fields.find((field) => field.name === name)?.value
const heading = computed(() => named('name'))
const summary = computed(() => named('description'))
const rest = computed(() =>
  proposal.value.fields.filter((field) => field.name !== 'name' && field.name !== 'description'),
)
</script>

<template>
  <div
    class="flex min-w-0 flex-col gap-2 rounded-box border border-dashed border-warning bg-warning/7 p-3"
    role="group"
    :aria-labelledby="titleId"
    data-testid="approval"
  >
    <div class="flex flex-wrap items-center gap-2">
      <span
        aria-hidden="true"
        class="status status-warning animate-pulse motion-reduce:animate-none"
      ></span>
      <p :id="titleId" class="text-xs font-semibold">
        {{ proposal.memory ? t('askJooby.rememberTitle') : t('askJooby.changeTitle') }}
      </p>
      <span v-for="tag in tags" :key="tag" class="badge badge-sm">{{ tag }}</span>
      <span
        v-if="!proposal.memory && props.approval.tool"
        class="badge badge-sm"
        :title="props.approval.tool"
        >{{ toolWords(props.approval.tool) }}</span
      >
    </div>
    <p
      v-if="proposal.body"
      dir="auto"
      class="max-h-40 overflow-y-auto text-start text-xs wrap-anywhere whitespace-pre-wrap"
    >
      <template v-for="(segment, index) in segments" :key="index"
        ><code v-if="segment.code" dir="ltr" class="rounded-field bg-base-200 px-1 font-mono">{{
          segment.text
        }}</code
        ><template v-else>{{ segment.text }}</template></template
      >
    </p>
    <div v-if="heading || summary" class="text-xs">
      <p v-if="heading" class="font-medium wrap-anywhere" dir="auto">{{ heading }}</p>
      <p v-if="summary" class="line-clamp-2 wrap-anywhere text-base-content/70" dir="auto">
        {{ summary }}
      </p>
    </div>
    <details v-if="rest.length > 0" :open="!heading && !summary">
      <summary class="cursor-pointer text-xs text-base-content/70">
        {{ t('askJooby.changeDetails') }}
      </summary>
      <dl
        class="mt-1 grid max-h-40 grid-cols-[auto_minmax(0,1fr)] gap-x-3 gap-y-1 overflow-y-auto text-xs"
      >
        <template v-for="field in rest" :key="field.name">
          <dt class="text-base-content/70">{{ words(field.name) }}</dt>
          <dd class="wrap-anywhere whitespace-pre-wrap" dir="auto">{{ field.value }}</dd>
        </template>
      </dl>
    </details>
    <div class="flex flex-wrap justify-end gap-2">
      <button
        type="button"
        class="btn btn-sm"
        data-testid="decline"
        :disabled="props.disabled"
        @click="emit('decide', false)"
      >
        {{ t('askJooby.decline') }}
      </button>
      <button
        type="button"
        class="btn btn-primary btn-sm"
        data-testid="approve"
        :disabled="props.disabled"
        @click="emit('decide', true)"
      >
        {{ t('askJooby.approve') }}
      </button>
    </div>
  </div>
</template>
