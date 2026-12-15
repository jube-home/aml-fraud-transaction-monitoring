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
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import type { AreaRoot } from '../areaStory/types'
import AreaStory from '../components/AreaStory.vue'

const props = defineProps<{ path: string; startNew?: boolean }>()
const emit = defineEmits<{ exit: []; created: [guid: string | undefined] }>()

const { t } = useI18n()
const current = ref(props.path)

watch(
  () => props.path,
  (next) => {
    current.value = next
  },
)

const roots = computed<AreaRoot[]>(() => [
  {
    id: 'adminVisualisations',
    area: 'VisualisationRegistry',
    title: t('visualisation.edit.record.title'),
    singular: t('visualisation.edit.record.singular'),
    hint: t('visualisation.edit.record.hint'),
    hideChildren: ['VisualisationRegistryParameter', 'VisualisationRegistryDatasource'],
  },
])
</script>

<template>
  <AreaStory
    :path="current"
    :title="t('visualisation.edit.record.title')"
    :roots="roots"
    :views="{}"
    solo
    :start-new="props.startNew"
    direct
    @exit="emit('exit')"
    @created="emit('created', $event.guid)"
    data-testid="visualisation-record"
    @path="current = $event"
  />
</template>
