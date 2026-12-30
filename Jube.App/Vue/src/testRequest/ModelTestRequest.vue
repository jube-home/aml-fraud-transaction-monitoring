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
import { computed, nextTick, onBeforeUnmount, ref, useId, useTemplateRef, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { Eye, EyeOff, KeyRound, Plus, RefreshCw, Send, TriangleAlert, X } from 'lucide-vue-next'
import { useQuery } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import { describeApiError } from '../api/problems'
import { testRequestApi } from './api'
import {
  baseAddress,
  byteCount,
  callbackEntry,
  callbackPath,
  curlCommand,
  invokePath,
  newIdempotencyKey,
  prettyBody,
  rawHttp,
  shownHeaders,
  unsendableHeader,
  type AuthenticationMode,
  type Credentials,
  type Exchange,
  type SentRequest,
} from './model'
import CodeView from './CodeView.vue'
import CopyableBlock from './CopyableBlock.vue'
import ExchangeView from './ExchangeView.vue'
import { bodyLanguage } from './languages'
import FieldHelp from '../components/FieldHelp.vue'
import PanelCard from '../components/PanelCard.vue'
import ProblemAlert from '../components/ProblemAlert.vue'
import TabStrip from '../components/TabStrip.vue'

const props = defineProps<{ modelId: number }>()

const method = 'POST'
const idempotencyHeader = 'Idempotency-Key'

const { t } = useI18n()
const id = useId()

const example = useQuery({
  queryKey: computed(() => queryKeys.testRequest(props.modelId)),
  queryFn: () => testRequestApi.example(props.modelId),
  retry: false,
  refetchOnWindowFocus: false,
  refetchOnReconnect: false,
  gcTime: 0,
})

const body = ref('')
const async = ref(false)
const tab = ref('body')
const mode = ref<AuthenticationMode>('session')
const apiKey = ref('')
const revealKey = ref(false)
const idempotencyKey = ref('')
const keyAdded = ref(false)
const keyTyped = ref(false)
const sending = ref(false)
const collecting = ref(false)
const collectMissed = ref(false)
let generation = 0
const problems = ref<string[]>([])
const sent = ref<Exchange | null>(null)
const sentAsync = ref(false)
const collected = ref<Exchange | null>(null)
const collectedWith = ref<Credentials>({ mode: 'session', apiKey: '' })
const shown = ref(1)
const responsePane = useTemplateRef<HTMLElement>('responsePane')

watch(
  () => example.data.value,
  (value) => {
    if (value) body.value = value.body
  },
  { immediate: true },
)

watch(body, () => {
  if (keyAdded.value && !keyTyped.value) idempotencyKey.value = newIdempotencyKey()
})

function addIdempotencyKey(): void {
  keyAdded.value = true
  keyTyped.value = false
  idempotencyKey.value = newIdempotencyKey()
}

function removeIdempotencyKey(): void {
  keyAdded.value = false
  keyTyped.value = false
  idempotencyKey.value = ''
}

watch(
  () => props.modelId,
  () => {
    body.value = example.data.value?.body ?? ''
    removeIdempotencyKey()
    problems.value = []
    sent.value = null
    collected.value = null
    abandon()
  },
)

onBeforeUnmount(abandon)

const address = computed(() =>
  example.data.value ? baseAddress(example.data.value, window.location.origin) : null,
)
const url = computed(() =>
  example.data.value && address.value !== null
    ? `${address.value}${invokePath(example.data.value, async.value)}`
    : '',
)
const bytes = computed(() => byteCount(body.value))
const tooLarge = computed(() => bytes.value > (example.data.value?.maximumRequestBytes ?? Infinity))
const credentials = computed((): Credentials => ({ mode: mode.value, apiKey: apiKey.value.trim() }))
const sentKey = computed(() => (keyAdded.value ? idempotencyKey.value.trim() : ''))
const listedHeaders = computed(() =>
  shownHeaders(
    credentials.value,
    revealKey.value,
    example.data.value?.contentType ?? null,
    sentKey.value,
  ),
)
const draftRequest = computed((): SentRequest => ({
  method,
  url: url.value,
  headers: listedHeaders.value,
  body: body.value,
}))
const fixedHeaders = computed(() =>
  listedHeaders.value.filter(([name]) => name !== idempotencyHeader),
)
const missingKey = computed(() => mode.value === 'key' && apiKey.value.trim() === '')
const formatted = computed(() => prettyBody(body.value))
const language = computed(() => bodyLanguage(body.value, example.data.value?.contentType))
const exchanges = computed(() =>
  [sent.value, collected.value].filter((exchange): exchange is Exchange => exchange !== null),
)
const number = computed(() => (shown.value === 2 && collected.value ? 2 : 1))
const exchange = computed(() => (number.value === 2 ? collected.value : sent.value))
const shownRequest = computed((): SentRequest =>
  number.value === 2 && collected.value
    ? {
        ...collected.value.request,
        headers: shownHeaders(collectedWith.value, revealKey.value, null, ''),
      }
    : draftRequest.value,
)
const requestText = computed(() =>
  tab.value === 'curl' ? curlCommand(shownRequest.value) : rawHttp(shownRequest.value),
)
const entry = computed(() => (sent.value ? callbackEntry(sent.value, sentAsync.value) : null))
const loadProblems = computed(() =>
  example.error.value
    ? describeApiError(example.error.value, {
        failed: t('testRequest.loadFailed'),
        refused: t('testRequest.refused'),
      })
    : [],
)

function abandon(): void {
  generation += 1
  sending.value = false
  collecting.value = false
  collectMissed.value = false
}

async function reveal(): Promise<void> {
  await nextTick()
  responsePane.value?.scrollIntoView?.({
    behavior: window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth',
    block: 'nearest',
  })
}

function exchangeLabel(number: number, item: Exchange): string {
  const status = item.response.failure === null ? ` ${item.response.statusCode}` : ''

  return `${number} · ${item.request.method}${status}`
}

function failed(error: unknown): void {
  problems.value = describeApiError(error, {
    failed: t('testRequest.failed'),
    refused: t('testRequest.refused'),
  })
}

async function send(): Promise<void> {
  const value = example.data.value

  if (!value || address.value === null || sending.value) return

  const path = invokePath(value, async.value)
  const used = credentials.value
  const draft = {
    body: body.value,
    async: async.value,
    idempotencyKey: sentKey.value,
  }
  const unsendable = unsendableHeader(used, draft.idempotencyKey)

  if (unsendable !== null) {
    problems.value = [t(unsendable)]
    return
  }

  const request = draftRequest.value

  abandon()
  const current = generation
  sending.value = true
  problems.value = []
  sent.value = null
  collected.value = null

  try {
    const response = value.enableProxy
      ? await testRequestApi.relay(props.modelId, draft, used)
      : await testRequestApi.direct(request, path, used)

    if (current !== generation) return

    sentAsync.value = draft.async
    sent.value = { request, response }
    shown.value = 1
    void reveal()
    void collect(used)
  } catch (error) {
    if (current === generation) failed(error)
  } finally {
    if (current === generation) sending.value = false
  }
}

async function collect(used: Credentials): Promise<void> {
  const value = example.data.value
  const entryGuid = entry.value

  if (!value || address.value === null || entryGuid === null || collecting.value) return

  const path = callbackPath(entryGuid)
  const unsendable = unsendableHeader(used, '')

  if (unsendable !== null) {
    problems.value = [t(unsendable)]
    return
  }

  const request: SentRequest = {
    method: 'GET',
    url: `${address.value}${path}`,
    headers: shownHeaders(used, revealKey.value, null, ''),
    body: null,
  }

  const current = generation
  collecting.value = true
  problems.value = []

  try {
    const response = value.enableProxy
      ? await testRequestApi.relayCallback(props.modelId, entryGuid, used)
      : await testRequestApi.direct(request, path, used)

    if (current !== generation) return

    collectedWith.value = used
    collected.value = { request, response }
    collectMissed.value = response.statusCode < 200 || response.statusCode > 299
    shown.value = 2
    void reveal()
  } catch (error) {
    if (current === generation) {
      collectMissed.value = true
      failed(error)
    }
  } finally {
    if (current === generation) collecting.value = false
  }
}

async function regenerate(): Promise<void> {
  const result = await example.refetch()

  if (result.data && !result.isError) body.value = result.data.body
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4">
    <ProblemAlert
      v-if="loadProblems.length > 0 && !example.data.value"
      key="loadProblems"
      :reasons="loadProblems"
      data-testid="test-request-load-problems"
    />
    <p v-else-if="!example.data.value" key="loading" class="text-sm" role="status">
      {{ t('testRequest.loading') }}
    </p>
    <form
      v-else
      key="panel"
      class="flex min-w-0 flex-col gap-4"
      data-testid="model-test-request"
      @submit.prevent="send"
    >
      <ProblemAlert
        v-if="loadProblems.length > 0"
        key="refreshProblems"
        :reasons="loadProblems"
        data-testid="test-request-load-problems"
      />

      <div class="flex min-w-0 flex-col gap-2">
        <div class="flex items-center gap-1">
          <div class="join" role="radiogroup" :aria-label="t('testRequest.sendMode')">
            <input
              v-model="async"
              type="radio"
              :value="false"
              :name="`${id}-async`"
              class="join-item btn btn-sm"
              :aria-label="t('testRequest.synchronous')"
              data-testid="test-request-sync"
            />
            <input
              v-model="async"
              type="radio"
              :value="true"
              :name="`${id}-async`"
              class="join-item btn btn-sm"
              :aria-label="t('testRequest.async')"
              data-testid="test-request-async"
            />
          </div>
          <FieldHelp :label="t('testRequest.async')" :text="t('testRequest.asyncHint')" />
        </div>
        <div class="join join-vertical min-w-0 sm:join-horizontal">
          <span
            class="join-item btn pointer-events-none font-mono font-semibold text-primary"
            data-testid="test-request-method"
            >{{ method }}</span
          >
          <label class="input join-item w-full min-w-0">
            <span class="sr-only">{{ t('testRequest.url') }}</span>
            <input
              :value="url"
              type="text"
              readonly
              dir="ltr"
              class="grow font-mono text-sm"
              data-testid="test-request-url"
            />
          </label>
          <button
            type="submit"
            class="btn btn-primary join-item sm:min-w-28"
            :disabled="sending || address === null || body === ''"
            data-testid="test-request-send"
          >
            <span
              v-if="sending"
              key="busy"
              class="loading loading-spinner loading-xs"
              aria-hidden="true"
            ></span>
            <Send v-else key="idle" aria-hidden="true" class="size-4" />
            {{ sending ? t('testRequest.sending') : t('testRequest.send') }}
          </button>
        </div>

        <div class="flex min-w-0 flex-wrap items-center gap-x-5 gap-y-2 text-xs">
          <span
            v-if="address !== null"
            key="route"
            class="flex items-center gap-1"
            data-testid="test-request-route"
          >
            <span class="badge badge-ghost badge-sm">{{
              example.data.value.enableProxy
                ? t('testRequest.relayedLabel')
                : t('testRequest.directLabel')
            }}</span>
            <FieldHelp
              :label="
                example.data.value.enableProxy
                  ? t('testRequest.relayedLabel')
                  : t('testRequest.directLabel')
              "
              :text="
                example.data.value.enableProxy ? t('testRequest.relayed') : t('testRequest.direct')
              "
            />
          </span>
          <span
            class="flex min-w-0 items-center gap-2 sm:ms-auto"
            data-testid="test-request-warning"
          >
            <TriangleAlert aria-hidden="true" class="size-4 shrink-0 text-warning" />
            <span>{{ t('testRequest.warning') }}</span>
          </span>
        </div>

        <p
          v-if="example.data.value.enableProxy && address === null"
          key="notConfigured"
          class="alert alert-error alert-soft text-sm"
          role="alert"
          data-testid="test-request-not-configured"
        >
          {{ t('testRequest.notConfigured') }}
        </p>
      </div>

      <ProblemAlert
        v-if="problems.length > 0"
        key="problems"
        :reasons="problems"
        data-testid="test-request-problems"
      />

      <div class="grid min-w-0 gap-4 lg:h-[clamp(26rem,calc(100dvh-22rem),52rem)] lg:grid-cols-2">
        <PanelCard :title="t('testRequest.request')" compact fill class="min-w-0">
          <div
            class="flex min-w-0 flex-col gap-2"
            role="group"
            :aria-labelledby="`${id}-authorization`"
            data-testid="test-request-authorization"
          >
            <div class="flex min-w-0 flex-wrap items-center gap-x-3 gap-y-2">
              <span class="flex items-center gap-1">
                <span :id="`${id}-authorization`" class="text-sm font-semibold">{{
                  t('testRequest.authorization')
                }}</span>
                <FieldHelp
                  :label="t('testRequest.authorization')"
                  :text="t('testRequest.roleHint')"
                />
              </span>
              <div class="join">
                <input
                  v-model="mode"
                  type="radio"
                  value="session"
                  :name="`${id}-mode`"
                  class="join-item btn btn-sm"
                  :aria-label="t('testRequest.sessionMode')"
                  data-testid="test-request-mode-session"
                />
                <input
                  v-model="mode"
                  type="radio"
                  value="key"
                  :name="`${id}-mode`"
                  class="join-item btn btn-sm"
                  :aria-label="t('testRequest.apiKeyMode')"
                  data-testid="test-request-mode-key"
                />
              </div>
              <label
                v-if="mode === 'key'"
                key="key"
                class="input input-sm min-w-48 flex-1 font-mono"
                :class="{ 'input-warning': missingKey }"
              >
                <KeyRound aria-hidden="true" class="size-4 shrink-0 text-secondary" />
                <span class="sr-only">{{ t('testRequest.apiKey') }}</span>
                <input
                  v-model="apiKey"
                  :type="revealKey ? 'text' : 'password'"
                  :placeholder="t('testRequest.apiKey')"
                  autocomplete="off"
                  spellcheck="false"
                  class="grow"
                  data-testid="test-request-api-key"
                />
                <button
                  type="button"
                  class="btn btn-square btn-ghost btn-xs"
                  :aria-label="t('testRequest.revealKey')"
                  :title="t('testRequest.revealKey')"
                  :aria-pressed="revealKey"
                  data-testid="test-request-reveal"
                  @click="revealKey = !revealKey"
                >
                  <EyeOff v-if="revealKey" key="shown" aria-hidden="true" class="size-4" />
                  <Eye v-else key="hidden" aria-hidden="true" class="size-4" />
                </button>
              </label>
              <p
                v-if="mode === 'session'"
                key="session"
                class="min-w-48 flex-1 text-xs text-secondary"
                data-testid="test-request-session-hint"
              >
                {{ t('testRequest.sessionHint') }}
              </p>
            </div>
            <p
              v-if="mode === 'key' && missingKey"
              key="missingKey"
              class="flex items-start gap-2 text-xs"
              data-testid="test-request-missing-key"
            >
              <TriangleAlert aria-hidden="true" class="size-4 shrink-0 text-warning" />
              {{ t('testRequest.missingKey') }}
            </p>
            <p v-else-if="mode === 'key'" key="hint" class="text-xs text-secondary">
              {{ t('testRequest.apiKeyHint') }}
            </p>
          </div>

          <div class="flex min-h-0 min-w-0 flex-1 flex-col gap-3 border-t border-base-300 pt-2">
            <TabStrip
              :label="t('testRequest.request')"
              :current="tab"
              :tabs="[
                { key: 'body', label: t('testRequest.body') },
                {
                  key: 'headers',
                  label: `${t('testRequest.requestHeaders')} (${listedHeaders.length})`,
                },
                { key: 'http', label: t('testRequest.rawHttp') },
                { key: 'curl', label: 'curl' },
              ]"
              @choose="tab = $event"
            />

            <div
              v-if="tab === 'body'"
              key="body"
              class="flex min-h-0 min-w-0 flex-1 flex-col gap-2"
            >
              <div class="flex h-72 min-h-0 min-w-0 flex-col lg:h-auto lg:flex-1">
                <CodeView
                  v-model="body"
                  :language="language"
                  :label="t('testRequest.body')"
                  testid="test-request-body"
                />
              </div>
              <div class="flex flex-wrap items-center gap-2">
                <span
                  class="text-xs tabular-nums"
                  :class="tooLarge ? 'font-semibold' : 'text-secondary'"
                  data-testid="test-request-bytes"
                >
                  {{
                    t('testRequest.bytes', {
                      count: bytes,
                      maximum: example.data.value.maximumRequestBytes,
                    })
                  }}
                  <span v-if="tooLarge" key="over" class="badge badge-warning badge-sm">
                    {{ t('testRequest.tooLarge') }}
                  </span>
                </span>
                <button
                  type="button"
                  class="btn ms-auto btn-sm"
                  :disabled="formatted === body"
                  data-testid="test-request-format"
                  @click="body = formatted"
                >
                  {{ t('testRequest.pretty') }}
                </button>
                <button
                  type="button"
                  class="btn btn-sm"
                  :disabled="example.isFetching.value"
                  data-testid="test-request-regenerate"
                  @click="regenerate"
                >
                  <RefreshCw aria-hidden="true" class="size-3.5" />
                  {{ t('testRequest.regenerate') }}
                </button>
              </div>
              <p
                v-if="(example.data.value.couldNotPlace?.length ?? 0) > 0"
                key="couldNotPlace"
                class="alert alert-info alert-soft py-2 text-sm"
                data-testid="test-request-could-not-place"
              >
                {{
                  t('testRequest.couldNotPlace', {
                    names: example.data.value.couldNotPlace?.join(', ') ?? '',
                  })
                }}
              </p>
            </div>

            <div
              v-else-if="tab === 'headers'"
              key="headers"
              class="flex min-h-0 min-w-0 flex-1 flex-col gap-3 overflow-y-auto"
            >
              <div class="max-w-full overflow-x-auto">
                <table
                  class="table table-sm table-zebra jube-table"
                  data-testid="test-request-headers"
                >
                  <thead>
                    <tr>
                      <th scope="col">{{ t('testRequest.header') }}</th>
                      <th scope="col">{{ t('testRequest.value') }}</th>
                    </tr>
                  </thead>
                  <tbody>
                    <tr v-for="[name, value] in fixedHeaders" :key="name">
                      <th scope="row" class="align-top font-mono font-semibold">{{ name }}</th>
                      <td>
                        <span class="block font-mono break-all">{{ value }}</span>
                        <span class="block text-xs text-secondary">
                          {{
                            name === 'Content-Type'
                              ? t('testRequest.setByModel')
                              : t('testRequest.setByAuthorization')
                          }}
                        </span>
                      </td>
                    </tr>
                    <tr
                      v-if="keyAdded"
                      key="idempotency"
                      data-testid="test-request-idempotency-row"
                    >
                      <th scope="row" class="font-mono font-semibold">{{ idempotencyHeader }}</th>
                      <td>
                        <div class="flex min-w-0 items-center gap-2">
                          <input
                            v-model="idempotencyKey"
                            type="text"
                            maxlength="255"
                            class="input input-sm w-full max-w-md min-w-0 font-mono"
                            :placeholder="t('testRequest.idempotencyNotSent')"
                            :aria-label="idempotencyHeader"
                            data-testid="test-request-idempotency"
                            @input="keyTyped = true"
                          />
                          <button
                            type="button"
                            class="btn btn-square btn-ghost btn-sm"
                            :aria-label="t('testRequest.removeIdempotencyKey')"
                            :title="t('testRequest.removeIdempotencyKey')"
                            data-testid="test-request-remove-idempotency"
                            @click="removeIdempotencyKey"
                          >
                            <X aria-hidden="true" class="size-4" />
                          </button>
                        </div>
                      </td>
                    </tr>
                  </tbody>
                </table>
              </div>
              <div class="flex flex-col items-start gap-1">
                <button
                  v-if="!keyAdded"
                  key="add"
                  type="button"
                  class="btn btn-sm"
                  data-testid="test-request-add-idempotency"
                  @click="addIdempotencyKey"
                >
                  <Plus aria-hidden="true" class="size-4" />
                  {{ t('testRequest.addIdempotencyKey') }}
                </button>
                <p class="text-xs text-secondary">{{ t('testRequest.idempotencyHint') }}</p>
              </div>
              <p class="text-xs text-secondary">{{ t('testRequest.browserHeaders') }}</p>
            </div>

            <div v-else key="wire" class="flex h-72 min-h-0 min-w-0 flex-col lg:h-auto lg:flex-1">
              <CopyableBlock
                :text="requestText"
                :language="tab === 'curl' ? 'shell' : 'http'"
                :label="t('testRequest.request')"
                :testid="`request-${number}`"
              >
                <span
                  v-if="exchanges.length > 1"
                  class="text-xs text-secondary"
                  data-testid="test-request-shown"
                >
                  {{ number === 2 ? t('testRequest.shownCallback') : t('testRequest.shownPost') }}
                </span>
              </CopyableBlock>
            </div>
          </div>
        </PanelCard>

        <div ref="responsePane" class="flex min-h-0 min-w-0 scroll-mt-4 flex-col">
          <PanelCard :title="t('testRequest.response')" compact fill class="min-w-0 flex-1">
            <template v-if="exchanges.length > 1" #actions>
              <div
                class="join ms-auto"
                role="radiogroup"
                :aria-label="t('testRequest.exchanges')"
                data-testid="test-request-exchanges"
              >
                <input
                  v-for="(item, index) in exchanges"
                  :key="index"
                  v-model="shown"
                  type="radio"
                  :value="index + 1"
                  :name="`${id}-exchange`"
                  class="join-item btn font-mono btn-xs"
                  :aria-label="exchangeLabel(index + 1, item)"
                  :data-testid="`test-request-exchange-${index + 1}`"
                />
              </div>
            </template>

            <ExchangeView v-if="exchange" :key="number" :exchange="exchange" :number="number" />
            <p
              v-else
              key="awaiting"
              class="grid min-h-40 flex-1 place-items-center rounded-field border border-dashed border-base-300 p-6 text-center text-sm text-secondary"
              role="status"
              data-testid="test-request-awaiting"
            >
              {{ sending ? t('testRequest.sending') : t('testRequest.awaiting') }}
            </p>

            <div
              v-if="entry && collectMissed"
              key="callback"
              class="flex flex-wrap items-center gap-2"
            >
              <button
                type="button"
                class="btn btn-sm"
                :disabled="sending || collecting"
                data-testid="test-request-callback"
                @click="collect(credentials)"
              >
                <span
                  v-if="collecting"
                  key="busy"
                  class="loading loading-spinner loading-xs"
                  aria-hidden="true"
                ></span>
                {{ t('testRequest.collect') }}
              </button>
              <FieldHelp :label="t('testRequest.collect')" :text="t('testRequest.callbackHint')" />
            </div>
          </PanelCard>
        </div>
      </div>
    </form>
  </div>
</template>
