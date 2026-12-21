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
import { Tags } from 'lucide-vue-next'
import PanelCard from '../../components/PanelCard.vue'
import { useFormat } from '../../composables/useFormat'
import DecideDialog from '../detail/DecideDialog.vue'
import type { TagJobPreview } from './types'

const props = defineProps<{
  open: boolean
  subtitle: string
  preview: TagJobPreview | null
  pending: boolean
  failed: boolean
  options: string[]
  busy: boolean
  filtered?: boolean
  problem: string
}>()

const emit = defineEmits<{
  close: []
  apply: [change: { add: string[]; remove: string[] }]
}>()

const { t } = useI18n()
const { number } = useFormat()

const add = ref<string[]>([])
const remove = ref<string[]>([])

const changed = computed(() => add.value.length > 0 || remove.value.length > 0)
const ready = computed(
  () =>
    changed.value && props.preview !== null && props.preview.matching > 0 && !props.preview.tooMany,
)

watch(
  () => props.open,
  (open) => {
    if (!open) return

    add.value = []
    remove.value = []
  },
  { immediate: true },
)

function toggle(list: 'add' | 'remove', name: string, on: boolean): void {
  const own = list === 'add' ? add : remove
  const other = list === 'add' ? remove : add

  own.value = on
    ? [...own.value.filter((item) => item !== name), name]
    : own.value.filter((item) => item !== name)

  if (on) other.value = other.value.filter((item) => item !== name)
}

function apply(): void {
  if (!ready.value || props.busy) return

  emit('apply', { add: [...add.value], remove: [...remove.value] })
}
</script>

<template>
  <DecideDialog
    :open="open"
    size="md"
    :title="t('journal.tags.allTitle')"
    :subtitle="subtitle"
    :problem="problem"
    :dirty="changed"
    :icon="Tags"
    testid="journal-tag-all-dialog"
    @close="emit('close')"
  >
    <PanelCard compact class="min-w-0" :title="t('journal.tags.all')">
      <p v-if="pending" key="counting" class="text-sm" role="status">
        {{ t('journal.tags.allCounting') }}
      </p>
      <p v-else-if="failed" key="failed" class="text-sm" role="alert">
        {{ t('journal.tags.allFailed') }}
      </p>
      <template v-else-if="preview">
        <p class="text-sm font-semibold" data-testid="journal-tag-all-count">
          {{
            preview.tooMany
              ? t('journal.tags.allTooMany', { n: number(preview.limit) })
              : preview.matching === 0
                ? t('journal.tags.allNone')
                : t('journal.tags.allMatching', { n: number(preview.matching) })
          }}
        </p>
        <p v-if="filtered" key="filtered" class="text-sm" data-testid="journal-tag-all-filtered">
          {{ t('journal.tags.allFiltered') }}
        </p>
      </template>
      <p class="text-xs text-base-content/70">{{ t('journal.tags.allNote') }}</p>
    </PanelCard>

    <PanelCard compact class="min-w-0" :title="t('journal.tags.add')">
      <p v-if="options.length === 0" key="none" class="text-sm">
        {{ t('journal.tags.noOptions') }}
      </p>
      <label
        v-for="name in options"
        :key="`a${name}`"
        class="flex min-w-0 items-center gap-2 text-sm"
      >
        <input
          type="checkbox"
          class="checkbox checkbox-sm"
          data-testid="journal-tag-all-add"
          :checked="add.includes(name)"
          @change="toggle('add', name, ($event.target as HTMLInputElement).checked)"
        />
        <bdi class="min-w-0 break-words">{{ name }}</bdi>
      </label>
    </PanelCard>

    <PanelCard compact class="min-w-0" :title="t('journal.tags.remove')">
      <label
        v-for="name in options"
        :key="`r${name}`"
        class="flex min-w-0 items-center gap-2 text-sm"
      >
        <input
          type="checkbox"
          class="checkbox checkbox-sm"
          data-testid="journal-tag-all-remove"
          :checked="remove.includes(name)"
          @change="toggle('remove', name, ($event.target as HTMLInputElement).checked)"
        />
        <bdi class="min-w-0 break-words">{{ name }}</bdi>
      </label>
    </PanelCard>

    <template #footer="{ dismiss }">
      <button
        type="button"
        class="btn btn-sm"
        data-testid="journal-tag-all-cancel"
        @click="dismiss"
      >
        {{ t('journal.tags.cancel') }}
      </button>
      <button
        type="button"
        class="btn btn-sm btn-primary"
        data-testid="journal-tag-all-apply"
        :disabled="!ready || busy"
        @click="apply"
      >
        {{ t('journal.tags.allApply', { n: number(preview?.matching ?? 0) }) }}
      </button>
    </template>
  </DecideDialog>
</template>
