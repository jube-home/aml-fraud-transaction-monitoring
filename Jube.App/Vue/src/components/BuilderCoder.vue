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
import { computed, onBeforeUnmount, onMounted, ref, shallowRef } from 'vue'
import { useI18n } from 'vue-i18n'
import { useCollapsedCards } from '../preferences/useCollapsedCards'
import { useQueryClient } from '@tanstack/vue-query'
import { Lock, RotateCcw, TriangleAlert, WandSparkles } from 'lucide-vue-next'
import { ApiError } from '../api/useApi'
import { useConfirmStore } from '../stores/confirm'
import { queryKeys } from '../api/queryKeys'
import { ruleBuilderApi } from '../ruleBuilder/api'
import { filtersFromCompletions, showsBuilder } from '../ruleBuilder/filters'
import { formatRuleText, normaliseRuleText } from '../ruleBuilder/format'
import { buildVocabulary, type Vocabulary } from '../ruleBuilder/intellisense/typeResolver'
import { compiledCleanly, spansOf } from '../ruleBuilder/intellisense/serverDiagnostics'
import { toProblems, type Problem } from '../ruleBuilder/problems'
import { dropUnknownFields, emptyRuleText, ruleText } from '../ruleBuilder/ruleText'
import type {
  BuilderCoderValue,
  BuilderFilter,
  BuilderGroup,
  BuilderOperator,
  Completion,
  CompileState,
  ErrorSpan,
  RuleContext,
  RuleType,
  RuleWord,
} from '../ruleBuilder/types'
import BuilderStatus from './BuilderStatus.vue'
import RuleBuilderIsland from './RuleBuilderIsland.vue'
import RuleCoder from './RuleCoder.vue'

const props = defineProps<{
  parseType: number
  entityAnalysisModelId: number
  initialValue?: BuilderCoderValue
  readonly?: boolean
  frozen?: boolean
}>()

const emit = defineEmits<{
  change: [value: BuilderCoderValue]
  settle: [value: BuilderCoderValue]
  loadFailed: []
}>()

const settleDelayMs = 1300
const rateLimitedRetryMs = 10000

const { t } = useI18n()
const queryClient = useQueryClient()
const cards = useCollapsedCards()

const builderShown = computed(
  () =>
    showsBuilder(props.parseType) && (!props.readonly || (props.initialValue?.ruleType ?? 1) === 1),
)
const loaded = ref(false)
const loadFailed = ref(false)
const completions = ref<Completion[]>([])
const vocabulary = shallowRef<Vocabulary>(buildVocabulary([]))
const operators = ref<BuilderOperator[]>([])
const filters = ref<BuilderFilter[]>([])
const context = ref<RuleContext>({ operators: [], fieldTypes: {} })
const initialRules = ref<BuilderGroup>()
const droppedFields = ref<string[]>([])
const restoreFailed = ref(false)
const locked = ref(false)
const builderText = ref('')
const builderValid = ref(true)
const builderMessages = ref<string[]>([])
const coderText = ref('')
const quietSync = ref(false)
const preserved = ref<{ ruleTextBuilder: string; ruleJsonBuilder: string } | null>(null)
const regenerationDiffers = ref(false)
const confirm = useConfirmStore()
const compileState = ref<CompileState>('returnFalse')
const compileErrors = ref<ErrorSpan[]>([])
const problems = ref<Problem[]>([])
const island = ref<{
  validate: () => boolean
  getRules: (lenient?: boolean) => BuilderGroup | null
  validationMessages: () => string[]
  focusFirstError: () => void
}>()
const coder = ref<{
  focusAt: (line: number, column: number | null, endColumn: number | null) => void
}>()

let changeTimer: ReturnType<typeof setTimeout> | undefined
let touched = false
let settledRules = ''
let compileTimer: ReturnType<typeof setTimeout> | undefined
let compileAbort: AbortController | undefined
let islandReady = false

const warning = computed(() => {
  if (droppedFields.value.length > 0) {
    return t('ruleBuilder.droppedFields', { fields: droppedFields.value.join(', ') })
  }

  if (restoreFailed.value) return t('ruleBuilder.restoreFailed')

  return regenerationDiffers.value ? t('ruleBuilder.regenerationDiffers') : ''
})

function builderInControl(): boolean {
  return builderShown.value && !locked.value
}

function diverges(): boolean {
  if (preserved.value) return true

  return builderShown.value && formatRuleText(builderText.value) !== formatRuleText(coderText.value)
}

function preserve(): void {
  const stored = props.initialValue

  preserved.value = {
    ruleTextBuilder: stored?.ruleTextBuilder ?? stored?.ruleTextCoder ?? '',
    ruleJsonBuilder:
      typeof stored?.ruleJsonBuilder === 'string'
        ? stored.ruleJsonBuilder
        : JSON.stringify(stored?.ruleJsonBuilder ?? { condition: 'AND', rules: [] }, null, 2),
  }
  builderText.value = preserved.value.ruleTextBuilder
  locked.value = true
}

function recomputeBuilderText(): string {
  if (!islandReady || !island.value) return builderText.value

  let text = ''

  try {
    builderValid.value = island.value.validate()
    builderMessages.value = builderValid.value ? [] : island.value.validationMessages()

    const rules = island.value.getRules(true)

    if (rules) text = ruleText(context.value, rules, true)
  } catch {
    text = ''
  }

  builderText.value = text

  return text
}

function currentValue(): BuilderCoderValue {
  if (!builderShown.value) return { ruleTextCoder: coderText.value.trim() }

  if (preserved.value) {
    return {
      ...preserved.value,
      ruleTextCoder: coderText.value.trim(),
      ruleType: 2,
    }
  }

  const text = locked.value ? builderText.value : recomputeBuilderText()
  const rules = islandReady ? island.value?.getRules() : null
  const ruleType: RuleType = locked.value ? 2 : 1

  const stale =
    !locked.value && islandReady && formatRuleText(coderText.value) !== formatRuleText(text)

  return {
    ruleTextBuilder: text === '' ? emptyRuleText : text,
    ruleJsonBuilder: JSON.stringify(
      rules ?? initialRules.value ?? { condition: 'AND', rules: [] },
      null,
      2,
    ),
    ruleTextCoder: stale ? formatRuleText(text).trim() : coderText.value.trim(),
    ruleType,
  }
}

function rulesKey(): string {
  return JSON.stringify(island.value?.getRules(true) ?? null)
}

function emitChange(): void {
  if (!loaded.value || props.readonly) return

  if (touched) emit('change', currentValue())
  else emit('settle', currentValue())
}

async function compile(): Promise<void> {
  compileAbort?.abort()

  const text = coderText.value
  const controlled = builderInControl()

  if (text.trim() === '') {
    compileErrors.value = []
    problems.value = []
    compileState.value = controlled ? 'incomplete' : 'returnFalse'

    return
  }

  const abort = new AbortController()

  compileAbort = abort
  compileState.value = 'checking'

  try {
    const result = await ruleBuilderApi.parse(
      props.parseType,
      text,
      props.entityAnalysisModelId,
      abort.signal,
    )

    if (abort.signal.aborted) return

    const spans = spansOf(result, t('ruleBuilder.notCompiled'))
    compileErrors.value = spans
    problems.value = toProblems(spans, controlled ? builderMessages.value : [])
    compileState.value =
      !compiledCleanly(result) || (controlled && !builderValid.value) ? 'errors' : 'compiled'
  } catch (error) {
    if (abort.signal.aborted) return

    if (error instanceof ApiError && error.status === 429) {
      clearTimeout(compileTimer)
      compileTimer = setTimeout(() => void compile(), rateLimitedRetryMs)

      return
    }

    compileErrors.value = []
    problems.value = []
    compileState.value = 'disconnected'
  }
}

function setCoderText(next: string, addToHistory = true): void {
  quietSync.value = !addToHistory
  coderText.value = next
  locked.value = diverges()

  clearTimeout(compileTimer)
  void compile()
  emitChange()
}

function onCoderInput(value: string): void {
  if (value === coderText.value) return

  touched = true
  coderText.value = value
  locked.value = diverges()

  clearTimeout(compileTimer)
  compileTimer = setTimeout(() => void compile(), settleDelayMs)
  emitChange()
}

function showProblem(problem: Problem): void {
  if (problem.source === 'builder') {
    island.value?.focusFirstError()

    return
  }

  if (problem.line !== null)
    coder.value?.focusAt(problem.line - 1, problem.column, problem.endColumn)
}

function onBuilderChanged(): void {
  clearTimeout(changeTimer)

  changeTimer = setTimeout(() => {
    if (locked.value || !islandReady) return

    if (!touched && rulesKey() === settledRules) return

    touched = true
    recomputeBuilderText()
    setCoderText(formatRuleText(builderText.value), false)
  }, settleDelayMs)
}

function onBuilderReady(): void {
  islandReady = true

  if (props.readonly) return

  settledRules = rulesKey()

  if (initialRules.value && initialRules.value.rules.length > 0 && !locked.value) {
    const stored = builderText.value

    recomputeBuilderText()

    if (stored !== '' && formatRuleText(stored) !== formatRuleText(builderText.value)) {
      regenerationDiffers.value = true
      coderText.value = formatRuleText(stored)
      preserve()
      emitChange()

      return
    }

    setCoderText(formatRuleText(builderText.value), false)
  }
}

async function reset(): Promise<void> {
  const confirmed = await confirm.ask({
    title: t('ruleBuilder.resetTitle'),
    body: t('ruleBuilder.resetBody'),
    confirmLabel: t('ruleBuilder.reset'),
    cancelLabel: t('ruleBuilder.resetCancel'),
  })

  if (!confirmed) return

  preserved.value = null
  droppedFields.value = []
  restoreFailed.value = false
  regenerationDiffers.value = false
  touched = true
  recomputeBuilderText()
  setCoderText(formatRuleText(builderText.value))
}

function beautify(): void {
  setCoderText(formatRuleText(coderText.value))
}

async function loadVocabulary(): Promise<RuleWord[]> {
  try {
    const words = await queryClient.fetchQuery({
      queryKey: queryKeys.ruleVocabulary(props.parseType),
      queryFn: () => ruleBuilderApi.vocabulary(props.parseType),
      staleTime: Infinity,
      retry: false,
    })

    return Array.isArray(words) ? words : []
  } catch {
    return []
  }
}

onMounted(async () => {
  try {
    const [loadedCompletions, loadedOperators] = await Promise.all([
      queryClient.fetchQuery({
        queryKey: queryKeys.ruleCompletions(props.entityAnalysisModelId, props.parseType),
        queryFn: () => ruleBuilderApi.completions(props.entityAnalysisModelId, props.parseType),
      }),
      builderShown.value
        ? queryClient.fetchQuery({
            queryKey: queryKeys.ruleOperators(),
            queryFn: () => ruleBuilderApi.operators(),
            staleTime: 5 * 60 * 1000,
          })
        : Promise.resolve([] as BuilderOperator[]),
    ])

    completions.value = loadedCompletions
    operators.value = loadedOperators

    const built = filtersFromCompletions(loadedCompletions, loadedOperators, {
      yes: t('filterBuilder.yes'),
      no: t('filterBuilder.no'),
    })

    filters.value = built.filters
    context.value = built.context

    const stored = props.initialValue?.ruleJsonBuilder

    if (builderShown.value && stored) {
      try {
        const parsed = (typeof stored === 'string' ? JSON.parse(stored) : stored) as BuilderGroup
        const known = new Set(built.filters.map((filter) => filter.id))
        const cleaned = dropUnknownFields(parsed, (id) => known.has(id))

        droppedFields.value = cleaned.dropped
        initialRules.value = cleaned.group
      } catch {
        restoreFailed.value = true
      }
    }

    if (builderShown.value && initialRules.value && initialRules.value.rules.length > 0) {
      builderText.value = props.initialValue?.ruleTextBuilder ?? ''
    }

    if (builderShown.value && (droppedFields.value.length > 0 || restoreFailed.value)) {
      coderText.value = normaliseRuleText(
        props.initialValue?.ruleType === 2
          ? (props.initialValue?.ruleTextCoder ?? '')
          : (props.initialValue?.ruleTextBuilder ?? props.initialValue?.ruleTextCoder ?? ''),
      )
      preserve()
    } else if (builderShown.value && (props.initialValue?.ruleType ?? 1) === 1) {
      coderText.value = formatRuleText(builderText.value)
    } else {
      coderText.value = normaliseRuleText(props.initialValue?.ruleTextCoder ?? '')
      locked.value = diverges()
    }

    loaded.value = true
    emitChange()

    if (props.readonly) return

    void loadVocabulary().then((words) => {
      vocabulary.value = buildVocabulary(words)
    })

    void compile()
  } catch {
    loadFailed.value = true
    emit('loadFailed')
  }
})

onBeforeUnmount(() => {
  clearTimeout(changeTimer)
  clearTimeout(compileTimer)
  compileAbort?.abort()
})

function getValue(): BuilderCoderValue {
  return currentValue()
}

defineExpose({ getValue })
</script>

<template>
  <section
    class="flex flex-1 flex-col gap-3"
    :class="readonly ? '' : builderShown ? 'min-h-[26rem]' : 'min-h-52'"
    data-testid="builder-coder"
  >
    <div
      v-if="loadFailed"
      role="alert"
      class="alert alert-error"
      data-testid="builder-coder-load-failed"
    >
      <TriangleAlert aria-hidden="true" class="size-4" />
      <span>{{ t('ruleBuilder.loadFailed') }}</span>
    </div>

    <p v-else-if="!loaded" class="flex items-center gap-2 text-sm" role="status">
      <span class="loading loading-spinner loading-sm" aria-hidden="true"></span>
      {{ t('ruleBuilder.loading') }}
    </p>

    <template v-else>
      <div class="flex min-h-0 flex-1 flex-col gap-3">
        <section
          v-if="builderShown"
          class="flex min-h-0 min-w-0 shrink-0 flex-col gap-2"
          :class="readonly ? '' : 'max-h-[55%]'"
          :inert="frozen || undefined"
          data-testid="builder-section"
        >
          <h3 class="text-sm heading-title">{{ t('ruleBuilder.builder') }}</h3>

          <div
            v-if="locked && !readonly"
            role="status"
            class="alert text-sm"
            data-testid="builder-locked"
          >
            <Lock aria-hidden="true" class="size-4" />
            <span>{{ preserved ? t('ruleBuilder.preserved') : t('ruleBuilder.diverged') }}</span>
            <button type="button" class="btn btn-sm" data-testid="builder-reset" @click="reset">
              <RotateCcw aria-hidden="true" class="size-4" />
              {{ t('ruleBuilder.reset') }}
            </button>
          </div>

          <div
            v-show="!locked"
            class="flex min-h-0 min-w-0 flex-col gap-2 overflow-auto"
            data-testid="builder-pane"
          >
            <RuleBuilderIsland
              ref="island"
              :filters="filters"
              :operators="operators"
              :context="context"
              :initial-rules="initialRules"
              :readonly="readonly"
              @ready="onBuilderReady"
              @change="onBuilderChanged"
              @restore-failed="restoreFailed = true"
              @load-failed="loadFailed = true"
            />
          </div>

          <p
            v-if="warning"
            role="status"
            class="alert alert-warning text-sm"
            data-testid="builder-warning"
          >
            <TriangleAlert aria-hidden="true" class="size-4" />
            <span>{{ warning }}</span>
          </p>
        </section>

        <details
          v-if="readonly && builderShown"
          class="collapse collapse-arrow border border-base-300"
          data-testid="generated-script"
          :open="cards.isOpen('ruleBuilder:generatedScript', true)"
          @toggle="cards.toggled('ruleBuilder:generatedScript', $event, false, true)"
        >
          <summary class="collapse-title text-sm heading-title">
            {{ t('ruleBuilder.generatedScript') }}
          </summary>
          <div class="collapse-content">
            <RuleCoder
              :model-value="coderText"
              :completions="completions"
              :vocabulary="vocabulary"
              :errors="[]"
              :parse-type="parseType"
              :label="t('ruleBuilder.coderLabel')"
              readonly
            />
          </div>
        </details>

        <section v-else class="flex min-h-0 min-w-0 flex-1 flex-col gap-2">
          <div class="flex items-center justify-between gap-2">
            <h3 class="text-sm heading-title">{{ t('ruleBuilder.coder') }}</h3>
            <button
              v-if="!readonly"
              type="button"
              class="btn btn-sm"
              :disabled="frozen"
              data-testid="coder-beautify"
              @click="beautify"
            >
              <WandSparkles aria-hidden="true" class="size-4" />
              {{ t('ruleBuilder.beautify') }}
            </button>
          </div>
          <RuleCoder
            ref="coder"
            :model-value="coderText"
            :quiet-sync="quietSync"
            :completions="completions"
            :vocabulary="vocabulary"
            :errors="compileErrors"
            :parse-type="parseType"
            :label="t('ruleBuilder.coderLabel')"
            :readonly="readonly || frozen"
            @update:model-value="onCoderInput"
          />
        </section>
      </div>
      <BuilderStatus
        v-if="!readonly"
        :state="compileState"
        :problems="problems"
        @select="showProblem"
      />
    </template>
  </section>
</template>
