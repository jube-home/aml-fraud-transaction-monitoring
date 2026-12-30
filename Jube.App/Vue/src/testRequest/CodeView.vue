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
import { onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { Compartment, EditorState } from '@codemirror/state'
import { EditorView } from '@codemirror/view'
import { foldEffect, unfoldAll } from '@codemirror/language'
import { basicSetup } from 'codemirror'
import { editorSurface } from '../datasource/editorTheme'
import { replaceDocument } from '../datasource/editorSync'
import { useEditorLimit } from '../datasource/useEditorLimit'
import { longMembers, memberFolding, wireLanguage, type CodeLanguage } from './languages'

const props = defineProps<{
  modelValue: string
  language: CodeLanguage
  label: string
  testid: string
  readonly?: boolean
  fold?: { collapsed: boolean }
}>()

const emit = defineEmits<{ 'update:modelValue': [value: string] }>()

const host = ref<HTMLElement>()
const limit = useEditorLimit()
const syntax = new Compartment()

let view: EditorView | undefined

onMounted(() => {
  if (!host.value) return

  view = new EditorView({
    parent: host.value,
    state: EditorState.create({
      doc: props.modelValue,
      extensions: [
        basicSetup,
        EditorView.lineWrapping,
        props.readonly ? EditorState.readOnly.of(true) : limit,
        syntax.of(wireLanguage(props.language)),
        props.fold ? memberFolding : [],
        EditorView.contentAttributes.of({ 'aria-label': props.label }),
        editorSurface(),
        EditorView.theme({ '.cm-scroller': { lineHeight: '1.5' } }),
        EditorView.updateListener.of((update) => {
          if (update.docChanged) emit('update:modelValue', update.state.doc.toString())
        }),
      ],
    }),
  })
  applyFold()
})

function applyFold(): void {
  if (!view || !props.fold) return

  unfoldAll(view)

  if (props.fold.collapsed)
    view.dispatch({ effects: longMembers(view.state).map((range) => foldEffect.of(range)) })
}

onBeforeUnmount(() => {
  view?.destroy()
  view = undefined
})

watch(
  () => props.modelValue,
  (value) => {
    if (!view) return

    replaceDocument(view, value, !props.readonly)
    applyFold()
  },
)

watch(() => props.fold, applyFold)

watch(
  () => props.language,
  (value) => view?.dispatch({ effects: syntax.reconfigure(wireLanguage(value)) }),
)
</script>

<template>
  <div
    ref="host"
    dir="ltr"
    class="flex max-h-128 min-h-0 flex-1 flex-col overflow-hidden rounded-field border border-base-300 text-start text-sm lg:max-h-none"
    :data-testid="testid"
  ></div>
</template>
