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
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import StorySpine from '../components/StorySpine.vue'
import { useDirtyGuard } from '../composables/useDirtyGuard'
import { useConfirmStore } from '../stores/confirm'
import type { Beat } from '../story/model'
import PromptAdditionRecord from './PromptAdditionRecord.vue'
import PromptAdditionsTable from './PromptAdditionsTable.vue'
import {
  decodePromptAdditionAddress,
  encodePromptAdditionAddress,
  promptAdditionsApi,
  promptAdditionsKey,
  type PromptAdditionAddress,
} from './promptAdditionsApi'

const props = defineProps<{ path?: string }>()

const emit = defineEmits<{ path: [text: string] }>()

const { t } = useI18n()
const confirm = useConfirmStore()

const address = ref<PromptAdditionAddress>({ kind: 'list' })
const dirty = ref(false)

useDirtyGuard(dirty, () => t('crud.leave'))

const loaded = useQuery({
  queryKey: promptAdditionsKey(),
  queryFn: () => promptAdditionsApi.list(),
  retry: false,
})

onMounted(() => {
  address.value = decodePromptAdditionAddress(props.path)
})

const beats = computed<Beat[]>(() => {
  const data = loaded.data.value

  const result: Beat[] = [
    {
      id: 'additions',
      title: t('promptAdditions.title'),
      facts:
        data === undefined
          ? []
          : [
              { text: t('hierarchy.total', { count: data.additions.length }) },
              ...(data.hash ? [{ text: `${t('promptAdditions.hash')} ${data.hash}` }] : []),
            ],
    },
  ]

  if (address.value.kind !== 'list')
    result.push({
      id: 'addition',
      title: address.value.kind === 'new' ? t('promptAdditions.add') : t('promptAdditions.edit'),
      facts: [],
      unsaved: dirty.value,
    })

  return result
})

function show(next: PromptAdditionAddress): void {
  dirty.value = false
  address.value = next
  emit('path', encodePromptAdditionAddress(next))
}

async function leave(): Promise<void> {
  if (
    dirty.value &&
    !(await confirm.ask({
      title: t('story.discard.title'),
      body: t('crud.leave'),
      confirmLabel: t('story.discard.confirm'),
      cancelLabel: t('story.discard.cancel'),
    }))
  )
    return

  show({ kind: 'list' })
}

function reopen(index: number): void {
  if (beats.value[index]?.id === 'additions') void leave()
}
</script>

<template>
  <StorySpine :beats="beats" @reopen="reopen">
    <template #default="{ beat }">
      <slot v-if="beat.id === 'additions'" name="tabs" />

      <PromptAdditionsTable
        v-if="beat.id === 'additions'"
        key="additions"
        @create="show({ kind: 'new' })"
        @open="(guid) => show({ kind: 'addition', guid })"
      />

      <PromptAdditionRecord
        v-else-if="address.kind !== 'list'"
        :key="address.kind === 'new' ? 'new' : address.guid"
        :guid="address.kind === 'new' ? undefined : address.guid"
        @dirty="(value) => (dirty = value)"
        @done="show({ kind: 'list' })"
        @close="leave()"
      />
    </template>
  </StorySpine>
</template>
