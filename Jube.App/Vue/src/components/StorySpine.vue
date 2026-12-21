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
import { computed, inject, nextTick, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { hubStoryKey } from '../composables/hubStoryKey'
import { provideBeatContexts } from '../story/beatContext'
import { whereOf, type Beat } from '../story/model'
import StoryBeat from './StoryBeat.vue'

const props = defineProps<{ beats: Beat[] }>()

const emit = defineEmits<{ reopen: [index: number] }>()

const hub = inject(hubStoryKey, undefined)
const lead = computed(() => hub?.lead() ?? [])
const all = computed(() => [...lead.value, ...props.beats])

function reopen(index: number): void {
  if (index < lead.value.length) hub?.reopen(index)
  else emit('reopen', index - lead.value.length)
}

defineSlots<{ default(props: { beat: Beat; index: number }): unknown }>()

const { t } = useI18n()
const announcement = ref('')
const contexts = provideBeatContexts()

const last = computed(() => all.value.length - 1)

watch(
  () => all.value.map((beat) => beat.id).join(','),
  async (now, before) => {
    contexts.keep(all.value.map((beat) => beat.id))
    if (before === undefined || now === before) return

    const current = all.value[last.value]

    announcement.value = current ? t('story.showing', { where: whereOf(current) }) : ''
    await nextTick()
    if (!current) return

    const heading = document.getElementById(`beat-title-${current.id}`)

    heading?.focus({ preventScroll: true })
    heading?.scrollIntoView?.({ block: 'start', behavior: 'smooth' })
  },
)
</script>

<template>
  <div class="flex flex-col gap-3" data-testid="story">
    <p class="sr-only" role="status" aria-live="polite" data-testid="story-announce">
      {{ announcement }}
    </p>

    <ol class="flex flex-col gap-3" :aria-label="t('story.list')">
      <template v-for="(beat, index) in all" :key="beat.id">
        <StoryBeat
          v-if="index === last"
          key="working"
          :id="beat.id"
          :title="beat.title"
          :name="beat.name"
          :facts="beat.facts"
          :changed="beat.changed"
          :unsaved="beat.unsaved"
          :working="true"
        >
          <slot :beat="beat" :index="index - lead.length" />
        </StoryBeat>
        <StoryBeat
          v-else
          key="receipt"
          :id="beat.id"
          :title="beat.title"
          :name="beat.name"
          :facts="beat.facts"
          :changed="beat.changed"
          :working="false"
          @reopen="reopen(index)"
        />
      </template>
    </ol>
  </div>
</template>
