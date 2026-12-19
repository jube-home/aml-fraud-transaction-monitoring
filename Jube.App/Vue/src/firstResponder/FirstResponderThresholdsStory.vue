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
import { thresholdSourceLabelKey } from './firstResponderApi'
import FirstResponderThresholdRecord from './FirstResponderThresholdRecord.vue'
import FirstResponderThresholdsTable from './FirstResponderThresholdsTable.vue'
import {
  activeTone,
  decodeThresholdAddress,
  encodeThresholdAddress,
  firstResponderThresholdsApi,
  sourceTone,
  thresholdsKey,
  type FirstResponderThresholdAddress,
} from './firstResponderThresholdsApi'

const props = defineProps<{ path?: string }>()

const emit = defineEmits<{ path: [text: string] }>()

const { t } = useI18n()
const confirm = useConfirmStore()

const address = ref<FirstResponderThresholdAddress>({ kind: 'list' })
const dirty = ref(false)

useDirtyGuard(dirty, () => t('crud.leave'))

const loaded = useQuery({
  queryKey: thresholdsKey(),
  queryFn: () => firstResponderThresholdsApi.list(),
  retry: false,
})

onMounted(() => {
  address.value = decodeThresholdAddress(props.path)
})

const beats = computed<Beat[]>(() => {
  const list = loaded.data.value

  const result: Beat[] = [
    {
      id: 'thresholds',
      title: t('firstResponder.thresholds.title'),
      facts:
        list === undefined
          ? []
          : [
              { text: t('hierarchy.total', { count: list.thresholds.length }) },
              ...(list.overrideCount > 0
                ? [
                    {
                      text: t('firstResponder.thresholds.changed', { count: list.overrideCount }),
                      tone: 'info' as const,
                    },
                  ]
                : []),
              ...(list.mutedCount > 0
                ? [
                    {
                      text: t('firstResponder.thresholds.muted', { count: list.mutedCount }),
                      tone: 'warning' as const,
                    },
                  ]
                : []),
            ],
    },
  ]

  if (address.value.kind === 'threshold') {
    const key = address.value.key
    const found = list?.thresholds.find((candidate) => candidate.key === key)

    result.push({
      id: 'threshold',
      title: t('firstResponder.thresholds.one'),
      name: found?.title || key,
      facts: found
        ? [
            { text: t(thresholdSourceLabelKey(found.sourceId)), tone: sourceTone(found) },
            ...(found.active
              ? []
              : [{ text: t('firstResponder.thresholds.off'), tone: activeTone(false) }]),
          ]
        : [],
      unsaved: dirty.value,
    })
  }

  return result
})

function show(next: FirstResponderThresholdAddress): void {
  dirty.value = false
  address.value = next
  emit('path', encodeThresholdAddress(next))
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
  if (beats.value[index]?.id === 'thresholds') void leave()
}
</script>

<template>
  <StorySpine :beats="beats" @reopen="reopen">
    <template #default="{ beat }">
      <slot v-if="beat.id === 'thresholds'" name="tabs" />

      <FirstResponderThresholdsTable
        v-if="beat.id === 'thresholds'"
        key="thresholds"
        @open="(key) => show({ kind: 'threshold', key })"
      />

      <FirstResponderThresholdRecord
        v-else-if="address.kind === 'threshold'"
        :key="address.key"
        :threshold-key="address.key"
        @dirty="(value) => (dirty = value)"
        @done="show({ kind: 'list' })"
        @close="leave()"
      />
    </template>
  </StorySpine>
</template>
