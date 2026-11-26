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
import type { Beat, FactTone } from '../story/model'
import { runKey, runMonitorApi, runStateNames } from './askJoobyRunMonitorApi'
import RunDetailPage from './RunDetailPage.vue'
import { decodeRunAddress, encodeRunAddress } from './runStoryPath'
import type { RunsView } from './runGrid'
import RunsTable from './RunsTable.vue'

const props = defineProps<{ path?: string }>()

const emit = defineEmits<{ path: [text: string] }>()

const view = defineModel<RunsView>('view', { required: true })

const { t } = useI18n()

const rootRunId = ref<number | undefined>(undefined)
const shown = ref<number | undefined>(undefined)

onMounted(() => {
  rootRunId.value = decodeRunAddress(props.path)
})

const run = useQuery({
  queryKey: computed(() => runKey(rootRunId.value ?? 0)),
  queryFn: () => runMonitorApi.get(rootRunId.value ?? 0),
  enabled: false,
  retry: false,
})

const stateTones: Record<number, FactTone> = {
  1: 'info',
  2: 'success',
  3: 'warning',
  4: 'neutral',
  5: 'error',
  6: 'neutral',
}

const beats = computed<Beat[]>(() => {
  const result: Beat[] = [
    {
      id: 'runs',
      title: t('askJoobyRuns.title'),
      facts:
        shown.value === undefined ? [] : [{ text: t('hierarchy.total', { count: shown.value }) }],
    },
  ]

  if (rootRunId.value === undefined) return result

  const stateId = run.data.value?.summary.stateId

  result.push({
    id: 'run',
    title: t('askJoobyRuns.detail.tree'),
    name: String(rootRunId.value),
    facts: stateId
      ? [{ text: t(`askJoobyRuns.states.${runStateNames[stateId]}`), tone: stateTones[stateId] }]
      : [],
  })

  return result
})

function show(id: number | undefined): void {
  rootRunId.value = id
  emit('path', encodeRunAddress(id))
}

function reopen(index: number): void {
  if (beats.value[index]?.id === 'runs') show(undefined)
}
</script>

<template>
  <StorySpine :beats="beats" @reopen="reopen">
    <template #default="{ beat }">
      <RunsTable
        v-if="beat.id === 'runs'"
        key="runs"
        v-model:view="view"
        @open="(id) => show(id)"
        @shown="(count) => (shown = count)"
      />

      <RunDetailPage
        v-else-if="beat.id === 'run' && rootRunId !== undefined"
        :key="`run-${rootRunId}`"
        :root-run-id="rootRunId"
        hosted
        @back="show(undefined)"
      />
    </template>
  </StorySpine>
</template>
