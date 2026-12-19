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
import AskJoobySettingRecord from './AskJoobySettingRecord.vue'
import AskJoobySettingsTable from './AskJoobySettingsTable.vue'
import {
  askJoobySettingsApi,
  decodeSettingAddress,
  encodeSettingAddress,
  isOverridden,
  settingsKey,
  sourceTone,
  type AskJoobySettingAddress,
} from './askJoobySettingsApi'

const props = defineProps<{ path?: string }>()

const emit = defineEmits<{ path: [text: string] }>()

const { t } = useI18n()
const confirm = useConfirmStore()

const address = ref<AskJoobySettingAddress>({ kind: 'list' })
const dirty = ref(false)

useDirtyGuard(dirty, () => t('crud.leave'))

const loaded = useQuery({
  queryKey: settingsKey(),
  queryFn: () => askJoobySettingsApi.list(),
  retry: false,
})

onMounted(() => {
  address.value = decodeSettingAddress(props.path)
})

const beats = computed<Beat[]>(() => {
  const settings = loaded.data.value?.settings
  const changed = (settings ?? []).filter(isOverridden).length

  const result: Beat[] = [
    {
      id: 'settings',
      title: t('askJoobySettings.title'),
      facts:
        settings === undefined
          ? []
          : [
              { text: t('hierarchy.total', { count: settings.length }) },
              ...(changed > 0
                ? [
                    {
                      text: t('askJoobySettings.changed', { count: changed }),
                      tone: 'info' as const,
                    },
                  ]
                : []),
            ],
    },
  ]

  if (address.value.kind === 'setting') {
    const key = address.value.key
    const found = settings?.find((candidate) => candidate.key === key)

    result.push({
      id: 'setting',
      title: t('environmentSettings.columns.key'),
      name: found?.label ?? key,
      facts: found
        ? [
            {
              text: t(`askJoobySettings.sources.${found.source}`),
              tone: sourceTone(found.source),
            },
          ]
        : [],
      unsaved: dirty.value,
    })
  }

  return result
})

function show(next: AskJoobySettingAddress): void {
  dirty.value = false
  address.value = next
  emit('path', encodeSettingAddress(next))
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
  if (beats.value[index]?.id === 'settings') void leave()
}
</script>

<template>
  <StorySpine :beats="beats" @reopen="reopen">
    <template #default="{ beat }">
      <slot v-if="beat.id === 'settings'" name="tabs" />

      <AskJoobySettingsTable
        v-if="beat.id === 'settings'"
        key="settings"
        @open="(key) => show({ kind: 'setting', key })"
      />

      <AskJoobySettingRecord
        v-else-if="address.kind === 'setting'"
        :key="address.key"
        :setting-key="address.key"
        @dirty="(value) => (dirty = value)"
        @done="show({ kind: 'list' })"
        @close="leave()"
      />
    </template>
  </StorySpine>
</template>
