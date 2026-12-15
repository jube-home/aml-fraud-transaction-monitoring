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
import { Tag } from 'lucide-vue-next'
import PanelCard from '../../components/PanelCard.vue'
import DecideDialog from '../detail/DecideDialog.vue'
import type { PresentTag } from './tags'

const props = defineProps<{
  open: boolean
  subtitle: string
  count: number
  present: PresentTag[]
  options: string[]
  optionsFailed: boolean
  busy: boolean
  problem: string
}>()

const emit = defineEmits<{
  close: []
  apply: [change: { add: string[]; remove: string[] }]
}>()

const { t } = useI18n()

const add = ref<string[]>([])
const remove = ref<string[]>([])

const ready = computed(() => add.value.length > 0 || remove.value.length > 0)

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
  const other = list === 'add' ? remove : add
  const own = list === 'add' ? add : remove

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
    :title="t('journal.tags.title', { n: count })"
    :subtitle="subtitle"
    :problem="problem"
    :dirty="ready"
    :icon="Tag"
    testid="journal-tag-dialog"
    @close="emit('close')"
  >
    <PanelCard compact class="min-w-0" :title="t('journal.tags.add')">
      <p v-if="optionsFailed" key="failed" class="text-sm" role="alert">
        {{ t('journal.tags.optionsFailed') }}
      </p>
      <p v-else-if="options.length === 0" key="none" class="text-sm">
        {{ t('journal.tags.noOptions') }}
      </p>
      <label v-for="name in options" :key="name" class="flex min-w-0 items-center gap-2 text-sm">
        <input
          type="checkbox"
          class="checkbox checkbox-sm"
          data-testid="journal-tag-add"
          :checked="add.includes(name)"
          @change="toggle('add', name, ($event.target as HTMLInputElement).checked)"
        />
        <bdi class="min-w-0 break-words">{{ name }}</bdi>
      </label>
    </PanelCard>

    <PanelCard compact class="min-w-0" :title="t('journal.tags.remove')">
      <p v-if="present.length === 0" key="nothing" class="text-sm">
        {{ t('journal.tags.noneToRemove') }}
      </p>
      <label
        v-for="item in present"
        :key="item.name"
        class="flex min-w-0 items-center gap-2 text-sm"
      >
        <input
          type="checkbox"
          class="checkbox checkbox-sm"
          data-testid="journal-tag-remove"
          :checked="remove.includes(item.name)"
          @change="toggle('remove', item.name, ($event.target as HTMLInputElement).checked)"
        />
        <bdi class="min-w-0 break-words">{{ item.name }}</bdi>
        <span class="text-base-content/70">
          {{ t('journal.tags.of', { n: item.rows, total: count }) }}
        </span>
      </label>
    </PanelCard>

    <template #footer="{ dismiss }">
      <button type="button" class="btn btn-sm" data-testid="journal-tag-cancel" @click="dismiss">
        {{ t('journal.tags.cancel') }}
      </button>
      <button
        type="button"
        class="btn btn-sm btn-primary"
        data-testid="journal-tag-apply"
        :disabled="!ready || busy"
        @click="apply"
      >
        <span v-if="busy" key="busy" class="loading loading-spinner loading-xs"></span>
        {{ t('journal.tags.apply') }}
      </button>
    </template>
  </DecideDialog>
</template>
