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
import { EditorState, Prec, Transaction } from '@codemirror/state'
import { EditorView, keymap } from '@codemirror/view'
import { indentWithTab } from '@codemirror/commands'
import { indentService, indentUnit as editorIndentUnit } from '@codemirror/language'
import { autocompletion } from '@codemirror/autocomplete'
import { forEachDiagnostic, setDiagnostics, type Diagnostic } from '@codemirror/lint'
import { basicSetup } from 'codemirror'
import {
  fieldSource,
  keywordSource,
  memberSource,
  ruleIntellisense,
} from '../ruleBuilder/intellisense/extension'
import { blockCloser, leadingSpace } from '../ruleBuilder/intellisense/blocks'
import {
  colourRules,
  localProblems,
  loopAdvice,
  type LocalProblem,
  type LoopAdvice,
} from '../ruleBuilder/intellisense/diagnostics'
import { scanGutter } from '../ruleBuilder/intellisense/scanGutter'
import { serverRanges } from '../ruleBuilder/intellisense/serverDiagnostics'
import { dedentOnInput, indentLevelFor, indentUnit, normaliseRuleText } from '../ruleBuilder/format'
import type { Vocabulary } from '../ruleBuilder/intellisense/typeResolver'
import { useEditorLimit } from '../datasource/useEditorLimit'
import { ruleLanguage } from '../ruleBuilder/language/ruleLanguage'
import type { Completion, ErrorSpan } from '../ruleBuilder/types'
import { editorSurface } from '../datasource/editorTheme'
import { readOnlyGate, replaceDocument } from '../datasource/editorSync'

const props = defineProps<{
  modelValue: string
  quietSync?: boolean
  completions: Completion[]
  vocabulary: Vocabulary
  errors: ErrorSpan[]
  label: string
  parseType?: number
  readonly?: boolean
}>()

const emit = defineEmits<{ 'update:modelValue': [value: string] }>()

const { t } = useI18n()
const host = ref<HTMLElement>()

let view: EditorView | undefined

const limit = useEditorLimit()

const intellisense = {
  getFields: () => props.completions,
  getVocabulary: () => props.vocabulary,
  getParseType: () => props.parseType ?? 0,
  labels: {
    fields: t('ruleBuilder.intellisense.fields'),
    methods: t('ruleBuilder.intellisense.methods'),
    keywords: t('ruleBuilder.intellisense.keywords'),
    snippets: t('ruleBuilder.intellisense.snippets'),
    field: t('ruleBuilder.intellisense.field'),
    members: t('ruleBuilder.intellisense.members'),
    patterns: t('ruleBuilder.intellisense.patterns'),
    pattern: {
      nth: t('ruleBuilder.intellisense.pattern.nth'),
      firstMatching: t('ruleBuilder.intellisense.pattern.firstMatching'),
      runningTotal: t('ruleBuilder.intellisense.pattern.runningTotal'),
      skipCurrent: t('ruleBuilder.intellisense.pattern.skipCurrent'),
      ownResult: t('ruleBuilder.intellisense.pattern.ownResult'),
    },
    variables: t('ruleBuilder.intellisense.variables'),
    variable: {
      record: t('ruleBuilder.intellisense.variable.record'),
      scan: t('ruleBuilder.intellisense.variable.scan'),
    },
  },
}

const resultDiscarded = 'ResultDiscarded'

const coloursFor = computed(() => colourRules(props.vocabulary))

const loopMessages: Record<LoopAdvice, string> = {
  loop: 'ruleBuilder.diagnostics.loop',
  loopInScan: 'ruleBuilder.diagnostics.loopInScan',
  scanOnly: 'ruleBuilder.diagnostics.scanOnly',
}

function localMessage(problem: LocalProblem): string {
  const advice = loopAdvice(problem, props.vocabulary)

  if (advice) return t(loopMessages[advice], { word: problem.name })

  if (problem.kind === 'commentNotSupported')
    return t('ruleBuilder.diagnostics.commentNotSupported')

  if (problem.kind === 'dateLiteralNotSupported') {
    return t('ruleBuilder.diagnostics.dateLiteralNotSupported', { word: problem.name })
  }

  if (problem.kind === 'exponentNotSupported') {
    return t('ruleBuilder.diagnostics.exponentNotSupported', { word: problem.name })
  }

  if (problem.kind === 'notAllowed') {
    return t('ruleBuilder.diagnostics.notAllowed', { word: problem.name })
  }

  if (problem.kind === 'noMember') {
    return t('ruleBuilder.diagnostics.noMember', { owner: problem.owner, name: problem.name })
  }

  const unknown = t('ruleBuilder.diagnostics.unknownField', { name: problem.name })

  return problem.suggestion
    ? `${unknown} ${t('ruleBuilder.diagnostics.didYouMean', { suggestion: problem.suggestion })}`
    : unknown
}

function localDiagnostics(state: EditorState, taken: Diagnostic[]): Diagnostic[] {
  return localProblems(state.doc.toString(), props.completions, props.vocabulary)
    .map((problem): Diagnostic => {
      const line = state.doc.line(problem.line + 1)
      const suggestion = problem.suggestion

      return {
        from: line.from + problem.column,
        to: line.from + problem.endColumn,
        severity: 'warning',
        message: localMessage(problem),
        actions: suggestion
          ? [
              {
                name: t('ruleBuilder.diagnostics.useSuggestion', { suggestion }),
                apply: (target, from, to) => {
                  if (!target.state.readOnly) {
                    target.dispatch({ changes: { from, to, insert: suggestion } })
                  }
                },
              },
            ]
          : undefined,
      }
    })
    .filter((local) => !taken.some((server) => server.from < local.to && local.from < server.to))
}

function toDiagnostics(state: EditorState, errors: ErrorSpan[]): Diagnostic[] {
  return serverRanges(state.doc, errors).map(({ from, to, message, code }) => ({
    from,
    to,
    severity: 'error',
    message,
    actions:
      code === resultDiscarded
        ? [
            {
              name: t('ruleBuilder.diagnostics.assignToMatched'),
              apply: (target, start) => {
                if (!target.state.readOnly) {
                  target.dispatch({ changes: { from: start, insert: 'Matched = ' } })
                }
              },
            },
          ]
        : undefined,
  }))
}

function diagnosticKey(diagnostic: Diagnostic, from: number, to: number): string {
  return JSON.stringify([
    from,
    to,
    diagnostic.severity,
    diagnostic.message,
    (diagnostic.actions ?? []).map((action) => action.name),
  ])
}

function alreadyShown(state: EditorState, wanted: Diagnostic[]): boolean {
  const shown: string[] = []

  forEachDiagnostic(state, (diagnostic, from, to) => {
    shown.push(diagnosticKey(diagnostic, from, to))
  })

  const keys = wanted.map((diagnostic) => diagnosticKey(diagnostic, diagnostic.from, diagnostic.to))

  return shown.length === keys.length && shown.sort().join('\n') === keys.sort().join('\n')
}

function show(server: Diagnostic[]): void {
  if (!view) return

  const wanted = [...server, ...localDiagnostics(view.state, server)]

  if (alreadyShown(view.state, wanted)) return

  view.dispatch(setDiagnostics(view.state, wanted))
}

function showErrors(): void {
  if (view) show(toDiagnostics(view.state, props.errors))
}

function refreshLocal(): void {
  if (!view) return

  const server: Diagnostic[] = []

  forEachDiagnostic(view.state, (diagnostic, from, to) => {
    if (diagnostic.severity === 'error') server.push({ ...diagnostic, from, to })
  })

  show(server)
}

function closeBlock(target: EditorView): boolean {
  const selection = target.state.selection.main

  if (target.state.readOnly) return false
  if (!selection.empty || target.state.selection.ranges.length > 1) return false

  const line = target.state.doc.lineAt(selection.head)

  if (line.text.slice(selection.head - line.from).trim() !== '') return false

  const closer = blockCloser(target.state.doc.toString().split('\n'), line.number - 1)

  if (!closer) return false

  const indent = leadingSpace(line.text)
  const body = `\n${indent}${indentUnit}`

  target.dispatch({
    changes: { from: selection.head, insert: `${body}\n${indent}${closer}` },
    selection: { anchor: selection.head + body.length },
    scrollIntoView: true,
    userEvent: 'input',
  })

  return true
}

const gate = readOnlyGate(props.readonly ?? false, () => [
  Prec.high(keymap.of([{ key: 'Enter', run: closeBlock }])),
  keymap.of([indentWithTab]),
  autocompletion({
    selectOnOpen: false,
    override: [fieldSource(intellisense), memberSource(intellisense), keywordSource(intellisense)],
  }),
  ...ruleIntellisense(intellisense),
])

onMounted(() => {
  if (!host.value) return

  view = new EditorView({
    parent: host.value,
    state: EditorState.create({
      doc: props.modelValue,
      extensions: [
        ...scanGutter({
          stop: t('ruleBuilder.gutter.stop'),
          skip: t('ruleBuilder.gutter.skip'),
          answer: t('ruleBuilder.gutter.answer'),
        }),
        basicSetup,
        limit,
        editorIndentUnit.of(indentUnit),
        EditorState.transactionFilter.of((transaction) => {
          if (!transaction.isUserEvent('input') && !transaction.isUserEvent('paste'))
            return transaction

          const changes: { from: number; to: number; insert: string }[] = []
          let altered = false

          transaction.changes.iterChanges((from, to, _fromB, _toB, inserted) => {
            const text = inserted.toString()
            const clean = normaliseRuleText(text)

            if (clean !== text) altered = true
            changes.push({ from, to, insert: clean })
          })

          return altered
            ? { changes, userEvent: transaction.annotation(Transaction.userEvent) }
            : transaction
        }),
        EditorView.lineWrapping,
        ...ruleLanguage(dedentOnInput, () => coloursFor.value),
        Prec.high(
          indentService.of((context, pos) => {
            const line = context.state.doc.lineAt(pos)
            const before = context.state.sliceDoc(0, line.from)

            return indentLevelFor(before, line.text) * indentUnit.length
          }),
        ),
        gate.extension,
        EditorView.contentAttributes.of({ 'aria-label': props.label }),
        editorSurface(),
        EditorView.theme({
          '.cm-scroller': { lineHeight: '1.5' },
          '.cm-diagnostic, .cm-completionSection': { unicodeBidi: 'plaintext' },
        }),
        EditorView.updateListener.of((update) => {
          if (!update.docChanged) return

          emit('update:modelValue', update.state.doc.toString())
          queueMicrotask(refreshLocal)
        }),
      ],
    }),
  })

  if (!props.readonly) showErrors()
})

onBeforeUnmount(() => {
  view?.destroy()
  view = undefined
})

watch(
  () => props.modelValue,
  (value) => {
    if (view) replaceDocument(view, value, !props.quietSync)
  },
)

watch(
  () => props.readonly,
  (value) => {
    if (!view) return

    gate.set(view, value ?? false)

    if (!value) showErrors()
  },
)

watch(() => props.errors, showErrors)
watch(() => [props.completions, props.vocabulary], refreshLocal)

function focusAt(line: number, column: number | null, endColumn: number | null): void {
  if (!view) return

  const target = view.state.doc.line(Math.min(Math.max(line + 1, 1), view.state.doc.lines))
  const from = target.from + Math.min(column ?? 0, target.length)
  const to = endColumn === null ? target.to : target.from + Math.min(endColumn, target.length)

  view.dispatch({ selection: { anchor: from, head: Math.max(to, from) }, scrollIntoView: true })
  view.focus()
}

defineExpose({ focusAt })
</script>

<template>
  <div
    ref="host"
    dir="ltr"
    class="flex flex-1 flex-col overflow-hidden rounded-field border border-base-300"
    :class="readonly ? 'min-h-0' : 'min-h-40'"
    data-testid="rule-coder"
  ></div>
</template>
