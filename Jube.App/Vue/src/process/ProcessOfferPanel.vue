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
import { ArrowDown, ArrowUp, ListOrdered, Save, X } from 'lucide-vue-next'
import PanelCard from '../components/PanelCard.vue'
import { useDirtyGuard } from '../composables/useDirtyGuard'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { hasPermission, meQueryOptions } from '../auth/me'
import { useToasts } from '../stores/toasts'
import { bindingPermission, kindWorkflow } from './bindingApi'
import { definitionLabel } from './definitionName'
import { offerApi, offerKey, type Offer } from './offerApi'
import ProcessPicker from './ProcessPicker.vue'
import { processApi } from './processApi'
import { queryKeys } from '../api/queryKeys'

const props = defineProps<{ kind: number; guid: string }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()
const me = useQuery(meQueryOptions)
const allowed = computed(() => hasPermission(me.data.value, bindingPermission))
const present = computed(() => props.guid !== undefined && props.guid !== '')
const workflow = computed(() => props.kind === kindWorkflow)

const found = useQuery({
  queryKey: computed(() => [...offerKey, props.kind, props.guid] as const),
  queryFn: () => offerApi.list(props.kind, props.guid),
  enabled: computed(() => allowed.value && present.value),
  retry: false,
})

const definitions = useQuery({
  queryKey: [...queryKeys.service('ProcessDefinition'), 'startable'],
  queryFn: () => processApi.list(),
  staleTime: 60_000,
  retry: false,
})

function nameOf(key: string): string {
  const definition = (Array.isArray(definitions.data.value) ? definitions.data.value : []).find(
    (candidate) => candidate.definitionKey === key,
  )

  return definitionLabel(definition?.name, key)
}

interface Entry {
  key: string
  name: string
}

const entries = ref<Entry[]>([])
const adding = ref('')
const loaded = ref('[]')

function snapshot(keys: string[]): string {
  return JSON.stringify(keys)
}

useDirtyGuard(
  computed(() => snapshot(entries.value.map((entry) => entry.key)) !== loaded.value),
  () => t('crud.leave'),
)

function entryOf(offer: Offer): Entry {
  return {
    key: offer.definitionKey,
    name: definitionLabel(offer.definitionName, offer.definitionKey),
  }
}

watch(
  () => found.data.value,
  (offers) => {
    entries.value = (Array.isArray(offers) ? [...offers] : [])
      .sort((a, b) => a.sortOrder - b.sortOrder)
      .map(entryOf)
    loaded.value = snapshot(entries.value.map((entry) => entry.key))
  },
  { immediate: true },
)

watch(adding, (key) => {
  if (key === '') return

  if (!entries.value.some((entry) => entry.key === key))
    entries.value = [...entries.value, { key, name: nameOf(key) }]

  adding.value = ''
})

function remove(index: number): void {
  entries.value = entries.value.filter((_, position) => position !== index)
}

function move(index: number, by: number): void {
  const next = [...entries.value]
  const target = index + by
  const [moved] = next.splice(index, 1)

  next.splice(target, 0, moved as Entry)
  entries.value = next
}

const exclude = computed(() => entries.value.map((entry) => entry.key))

const save = useMutation({
  mutationFn: (keys: string[]) => offerApi.save(props.kind, props.guid, keys),
  onSuccess: (_offers, keys) => {
    loaded.value = snapshot(keys)
    toasts.success(t('processOffer.saved'))
    void client.invalidateQueries({ queryKey: offerKey })
  },
  onError: (error) => toasts.apiError(error),
})
</script>

<template>
  <PanelCard
    v-if="allowed && present"
    :title="t('processOffer.title')"
    compact
    data-testid="offer-panel"
  >
    <template #icon>
      <ListOrdered class="size-4" />
    </template>
    <template #actions>
      <span class="badge badge-primary badge-sm font-mono tabular-nums">{{ entries.length }}</span>
    </template>

    <p class="text-sm text-secondary">
      {{ workflow ? t('processOffer.workflowHint') : t('processOffer.hint') }}
    </p>

    <form class="flex max-w-xl flex-col gap-3" @submit.prevent="save.mutate(exclude)">
      <p v-if="entries.length === 0" class="text-sm text-secondary" data-testid="offer-empty">
        {{ t('processOffer.empty') }}
      </p>
      <ol
        v-else
        class="flex flex-col gap-1"
        :aria-label="t('processOffer.title')"
        data-testid="offer-list"
      >
        <li
          v-for="(entry, index) in entries"
          :key="entry.key"
          class="flex items-center gap-2"
          :data-testid="`offer-row-${entry.key}`"
        >
          <span class="min-w-0 flex-1 truncate text-sm" :title="entry.key">{{ entry.name }}</span>
          <button
            type="button"
            class="btn btn-ghost btn-xs btn-square"
            :disabled="index === 0"
            :aria-label="t('processOffer.moveUp', { name: entry.name })"
            :data-testid="`offer-up-${entry.key}`"
            @click="move(index, -1)"
          >
            <ArrowUp class="size-4" aria-hidden="true" />
          </button>
          <button
            type="button"
            class="btn btn-ghost btn-xs btn-square"
            :disabled="index === entries.length - 1"
            :aria-label="t('processOffer.moveDown', { name: entry.name })"
            :data-testid="`offer-down-${entry.key}`"
            @click="move(index, 1)"
          >
            <ArrowDown class="size-4" aria-hidden="true" />
          </button>
          <button
            type="button"
            class="btn btn-ghost btn-xs btn-square"
            :aria-label="t('processOffer.remove', { name: entry.name })"
            :data-testid="`offer-remove-${entry.key}`"
            @click="remove(index)"
          >
            <X class="size-4" aria-hidden="true" />
          </button>
        </li>
      </ol>

      <label class="flex flex-col gap-1">
        <span class="label text-xs">{{ t('processOffer.add') }}</span>
        <ProcessPicker
          v-model="adding"
          :label="t('processOffer.add')"
          :exclude="exclude"
          data-testid="offer-add"
        />
      </label>

      <div class="flex justify-end gap-2">
        <button
          type="submit"
          class="btn btn-sm btn-primary"
          :disabled="save.isPending.value"
          data-testid="offer-save"
        >
          <Save class="size-4" aria-hidden="true" />
          {{ t('processOffer.save') }}
        </button>
      </div>
    </form>
  </PanelCard>
</template>
