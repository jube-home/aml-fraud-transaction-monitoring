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
import {
  prettyBody,
  replayed,
  responseHead,
  statusHint,
  type Exchange,
  type StatusHint,
} from './model'
import CopyableBlock from './CopyableBlock.vue'
import { bodyLanguage, type CodeLanguage } from './languages'
import TabStrip from '../components/TabStrip.vue'

const props = defineProps<{ exchange: Exchange; number: number }>()

const { t } = useI18n()

const view = ref('body')
const pretty = ref(true)

const response = computed(() => props.exchange.response)
const ok = computed(() => response.value.statusCode >= 200 && response.value.statusCode < 300)
const hint = computed(() => statusHint(response.value.statusCode))
const again = computed(() => ok.value && replayed(response.value.body))
const fold = ref({ collapsed: true })

const text = computed(() => {
  if (view.value === 'headers') return responseHead(response.value)

  return pretty.value ? prettyBody(response.value.body) : response.value.body
})

const language = computed((): CodeLanguage => {
  if (view.value !== 'body') return 'http'

  return bodyLanguage(response.value.body)
})

function hintText(code: StatusHint): string {
  switch (code) {
    case '400':
      return t('testRequest.hint.badRequest')
    case '401':
      return t('testRequest.hint.unauthorized')
    case '403':
      return t('testRequest.hint.forbidden')
    case '404':
      return t('testRequest.hint.notFound')
    case '408':
      return t('testRequest.hint.requestTimeout')
    case '409':
      return t('testRequest.hint.conflict')
    case '422':
      return t('testRequest.hint.unprocessable')
    case '429':
      return t('testRequest.hint.tooMany')
    default:
      return t('testRequest.hint.unavailable')
  }
}
</script>

<template>
  <section
    class="flex min-h-0 min-w-0 flex-1 flex-col gap-3"
    :aria-label="t('testRequest.exchange', { number })"
    :data-testid="`exchange-${number}`"
  >
    <div class="flex min-w-0 flex-wrap items-center gap-x-3 gap-y-2" role="status">
      <span
        class="badge badge-lg font-mono font-semibold"
        :class="ok ? 'badge-success' : 'badge-error'"
        :data-testid="`status-${number}`"
      >
        {{
          response.failure === null
            ? `${response.statusCode} ${response.reason}`.trim()
            : t('testRequest.noResponse')
        }}
      </span>
      <span class="text-sm text-secondary tabular-nums">
        {{ t('testRequest.timeAndSize', { time: response.milliseconds, size: response.bytes }) }}
      </span>
      <span
        class="flex min-w-0 basis-full items-center gap-2 font-mono text-xs"
        dir="ltr"
        :data-testid="`line-${number}`"
      >
        <span class="font-semibold text-primary">{{ exchange.request.method }}</span>
        <span class="truncate text-secondary" :title="exchange.request.url">{{
          exchange.request.url
        }}</span>
      </span>
    </div>

    <p
      v-if="response.failure === 'timeout'"
      key="timeout"
      class="alert alert-warning alert-soft py-2 text-sm"
    >
      {{ t('testRequest.hint.timedOut') }}
    </p>
    <p
      v-else-if="response.failure === 'unreachable'"
      key="unreachable"
      class="alert alert-error alert-soft py-2 text-sm"
    >
      {{ t('testRequest.hint.unreachable') }}
    </p>
    <p
      v-else-if="hint"
      key="hint"
      class="alert alert-info alert-soft py-2 text-sm"
      :data-testid="`hint-${number}`"
    >
      {{ hintText(hint) }}
    </p>

    <p
      v-if="again"
      key="replayed"
      class="alert alert-info alert-soft py-2 text-sm"
      role="status"
      :data-testid="`replayed-${number}`"
    >
      {{ t('testRequest.replayed') }}
    </p>

    <CopyableBlock
      :text="text"
      :language="language"
      :label="t('testRequest.response')"
      :testid="`response-${number}`"
      :empty="t('testRequest.emptyBody')"
      :fold="view === 'body' ? fold : undefined"
    >
      <TabStrip
        :label="t('testRequest.exchange', { number })"
        :current="view"
        :tabs="[
          { key: 'body', label: t('testRequest.body') },
          { key: 'headers', label: t('testRequest.responseHeaders') },
        ]"
        @choose="view = $event"
      />
      <template v-if="view === 'body'" #tools>
        <label class="label text-xs">
          <input v-model="pretty" type="checkbox" class="toggle toggle-sm" />
          {{ t('testRequest.pretty') }}
        </label>
        <div class="join">
          <button
            type="button"
            class="btn join-item btn-xs"
            :data-testid="`expand-${number}`"
            @click="fold = { collapsed: false }"
          >
            {{ t('testRequest.expandAll') }}
          </button>
          <button
            type="button"
            class="btn join-item btn-xs"
            :data-testid="`collapse-${number}`"
            @click="fold = { collapsed: true }"
          >
            {{ t('testRequest.collapse') }}
          </button>
        </div>
      </template>
    </CopyableBlock>
    <p v-if="response.truncated" key="truncated" class="text-xs text-secondary">
      {{ t('testRequest.truncated') }}
    </p>
  </section>
</template>
