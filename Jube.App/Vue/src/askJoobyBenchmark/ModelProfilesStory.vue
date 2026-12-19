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
import { useFormat } from '../composables/useFormat'
import type { Beat } from '../story/model'
import BenchmarkRunRecord from './BenchmarkRunRecord.vue'
import BenchmarkStartForm from './BenchmarkStartForm.vue'
import ModelProfileRecord from './ModelProfileRecord.vue'
import ModelProfilesTable from './ModelProfilesTable.vue'
import {
  decodeModelBenchmarkAddress,
  encodeModelBenchmarkAddress,
  kindLabelKey,
  modelBenchmarkApi,
  profileKey,
  runKey,
  statusLabelKey,
  statusTone,
  type ModelBenchmarkAddress,
} from './modelBenchmarkApi'

const props = defineProps<{ path?: string }>()

const emit = defineEmits<{ path: [text: string] }>()

const { t } = useI18n()
const format = useFormat()

const address = ref<ModelBenchmarkAddress>({ kind: 'list' })
const shown = ref<number | undefined>(undefined)

onMounted(() => {
  address.value = decodeModelBenchmarkAddress(props.path)
})

const profileGuid = computed(() =>
  address.value.kind === 'list' || address.value.kind === 'new' ? undefined : address.value.guid,
)
const runGuid = computed(() => (address.value.kind === 'run' ? address.value.run : undefined))

const profile = useQuery({
  queryKey: computed(() => profileKey(profileGuid.value ?? '')),
  queryFn: () => modelBenchmarkApi.profile(profileGuid.value ?? ''),
  enabled: computed(() => profileGuid.value !== undefined),
  retry: false,
})

const run = useQuery({
  queryKey: computed(() => runKey(runGuid.value ?? '')),
  queryFn: () => modelBenchmarkApi.run(runGuid.value ?? ''),
  enabled: computed(() => runGuid.value !== undefined),
  retry: false,
})

const beats = computed<Beat[]>(() => {
  const now = address.value

  const result: Beat[] = [
    {
      id: 'profiles',
      title: t('askJoobyBenchmark.title'),
      facts:
        shown.value === undefined ? [] : [{ text: t('hierarchy.shown', { count: shown.value }) }],
    },
  ]

  if (now.kind === 'new')
    result.push({ id: 'new', title: t('askJoobyBenchmark.profile.new'), facts: [], unsaved: true })
  if (now.kind === 'list' || now.kind === 'new') return result

  result.push({
    id: 'profile',
    title: t('askJoobyBenchmark.profile.one'),
    name: profile.data.value?.name ?? undefined,
    facts: [],
  })

  if (now.kind === 'start')
    result.push({
      id: 'start',
      title: t(kindLabelKey(now.runKind)),
      facts: [],
      unsaved: true,
    })

  if (now.kind === 'run')
    result.push({
      id: 'run',
      title: t('askJoobyBenchmark.run.one'),
      name: run.data.value ? format.dateTime(run.data.value.createdDate ?? '') : undefined,
      facts: run.data.value
        ? [
            {
              text: t(statusLabelKey(run.data.value.statusId)),
              tone: statusTone(run.data.value.statusId),
            },
          ]
        : [],
    })

  return result
})

function show(next: ModelBenchmarkAddress): void {
  address.value = next
  emit('path', encodeModelBenchmarkAddress(next))
}

function reopen(index: number): void {
  const beat = beats.value[index]

  if (beat?.id === 'profiles') show({ kind: 'list' })
  if (beat?.id === 'profile' && profileGuid.value !== undefined)
    show({ kind: 'profile', guid: profileGuid.value })
}
</script>

<template>
  <StorySpine :beats="beats" @reopen="reopen">
    <template #default="{ beat }">
      <slot v-if="beat.id === 'profiles'" name="tabs" />

      <ModelProfilesTable
        v-if="beat.id === 'profiles'"
        key="profiles"
        @open="(guid) => show({ kind: 'profile', guid })"
        @create="show({ kind: 'new' })"
        @shown="(count) => (shown = count)"
      />

      <ModelProfileRecord
        v-else-if="beat.id === 'new'"
        key="new"
        @saved="(guid) => show({ kind: 'profile', guid })"
        @cancel="show({ kind: 'list' })"
      />

      <ModelProfileRecord
        v-else-if="beat.id === 'profile' && profileGuid !== undefined"
        :key="`profile-${profileGuid}`"
        :guid="profileGuid"
        @saved="(guid) => show({ kind: 'profile', guid })"
        @deleted="show({ kind: 'list' })"
        @start="(runKind) => show({ kind: 'start', guid: profileGuid ?? '', runKind })"
        @open-run="(run) => show({ kind: 'run', guid: profileGuid ?? '', run })"
      />

      <BenchmarkStartForm
        v-else-if="beat.id === 'start' && address.kind === 'start'"
        :key="`start-${address.runKind}`"
        :profile-guid="address.guid"
        :run-kind="address.runKind"
        @started="(run) => show({ kind: 'run', guid: profileGuid ?? '', run })"
        @cancel="show({ kind: 'profile', guid: profileGuid ?? '' })"
      />

      <BenchmarkRunRecord
        v-else-if="beat.id === 'run' && runGuid !== undefined"
        :key="`run-${runGuid}`"
        :guid="runGuid"
        @deleted="show({ kind: 'profile', guid: profileGuid ?? '' })"
      />
    </template>
  </StorySpine>
</template>
