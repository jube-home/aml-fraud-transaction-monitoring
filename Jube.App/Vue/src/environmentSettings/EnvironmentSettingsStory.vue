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
import StorySpine from '../components/StorySpine.vue'
import { useDirtyGuard } from '../composables/useDirtyGuard'
import { useConfirmStore } from '../stores/confirm'
import type { Beat } from '../story/model'
import EnvironmentSettingRecord from './EnvironmentSettingRecord.vue'
import {
  decodeEnvironmentSettingAddress,
  encodeEnvironmentSettingAddress,
  type EnvironmentSettingAddress,
} from './environmentSettingsApi'
import EnvironmentSettingsTable from './EnvironmentSettingsTable.vue'

const props = defineProps<{ path?: string }>()

const emit = defineEmits<{ path: [text: string] }>()

const { t } = useI18n()
const confirm = useConfirmStore()

const address = ref<EnvironmentSettingAddress>({ kind: 'list' })
const instance = ref('')
const shown = ref<number | undefined>(undefined)
const dirty = ref(false)

useDirtyGuard(dirty, () => t('crud.leave'))

onMounted(() => {
  address.value = decodeEnvironmentSettingAddress(props.path)

  if (address.value.kind === 'setting') instance.value = address.value.instance
})

const beats = computed<Beat[]>(() => {
  const result: Beat[] = [
    {
      id: 'settings',
      title: t('environmentSettings.title'),
      facts:
        shown.value === undefined ? [] : [{ text: t('hierarchy.total', { count: shown.value }) }],
    },
  ]

  if (address.value.kind === 'setting')
    result.push({
      id: 'setting',
      title: t('environmentSettings.columns.key'),
      name: address.value.key,
      facts: [{ text: address.value.instance }],
      unsaved: dirty.value,
    })

  return result
})

function show(next: EnvironmentSettingAddress): void {
  dirty.value = false
  address.value = next
  emit('path', encodeEnvironmentSettingAddress(next))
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
      <EnvironmentSettingsTable
        v-if="beat.id === 'settings'"
        key="settings"
        :chosen="instance"
        @choose="(name) => (instance = name)"
        @open="(setting) => show({ kind: 'setting', ...setting })"
        @shown="(count) => (shown = count)"
      />

      <EnvironmentSettingRecord
        v-else-if="address.kind === 'setting'"
        :key="`${address.instance}-${address.key}`"
        :instance="address.instance"
        :setting-key="address.key"
        @dirty="(value) => (dirty = value)"
        @done="show({ kind: 'list' })"
        @close="leave()"
      />
    </template>
  </StorySpine>
</template>
