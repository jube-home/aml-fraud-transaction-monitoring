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
import { computed, nextTick, ref, useId, useTemplateRef, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { ChevronDown, Search } from 'lucide-vue-next'
import { isChosen, sourceGroups, type SourceField } from './extractionSourceApi'

const props = defineProps<{
  name: string
  fieldLabel: string
  fields: SourceField[]
  guid: string
  memberId: number
  failed?: boolean
  disabled?: boolean
}>()

const emit = defineEmits<{ choose: [field: SourceField] }>()

const { t } = useI18n()

const popId = `source-${useId()}`
const anchor = `anchor-name: --${popId}`
const position = `position-anchor: --${popId}`

const trigger = useTemplateRef<HTMLButtonElement>('trigger')
const panel = useTemplateRef<HTMLElement>('panel')
const box = useTemplateRef<HTMLInputElement>('box')
const list = useTemplateRef<HTMLElement>('list')

const search = ref('')
const group = ref('')

const chosen = computed(() =>
  props.fields.find((field) => isChosen(field, props.guid, props.memberId)),
)

const label = computed(() => {
  const field = chosen.value

  return field
    ? `${field.group} / ${field.entity} / ${field.memberName}`
    : t('extractionSource.choose')
})

const names = computed(() => [...new Set(props.fields.map((field) => field.group))].sort())

const matched = computed(() => sourceGroups(props.fields, search.value))

const tally = computed(
  () =>
    new Map(
      matched.value.map((item) => [
        item.name,
        item.entities.reduce((total, entity) => total + entity.fields.length, 0),
      ]),
    ),
)

const total = computed(() => [...tally.value.values()].reduce((sum, count) => sum + count, 0))

const groups = computed(() =>
  group.value ? matched.value.filter((item) => item.name === group.value) : matched.value,
)

watch([search, group], () => {
  if (list.value) list.value.scrollTop = 0
})

function dataType(id: number): string {
  return t(`extractionSource.dataTypes.${id}`)
}

function options(): HTMLButtonElement[] {
  return [...(list.value?.querySelectorAll<HTMLButtonElement>('button[data-source]') ?? [])]
}

function toggled(event: Event): void {
  if ((event as ToggleEvent).newState !== 'open') {
    search.value = ''
    group.value = ''

    return
  }

  void nextTick(() => {
    box.value?.focus()

    const current = list.value?.querySelector<HTMLElement>('[aria-pressed="true"]')

    if (current && list.value) {
      list.value.scrollTop = current.offsetTop - list.value.clientHeight / 2
    }
  })
}

function choose(field: SourceField): void {
  emit('choose', field)
  panel.value?.hidePopover?.()
  trigger.value?.focus()
}

function first(event: Event): void {
  const option = options()[0]

  if (!option) return

  event.preventDefault()

  if (event instanceof KeyboardEvent && event.key === 'Enter') option.click()
  else option.focus()
}

function step(event: KeyboardEvent, by: number): void {
  const all = options()
  const at = all.indexOf(document.activeElement as HTMLButtonElement)

  if (at < 0) return

  event.preventDefault()

  const next = all[at + by]

  if (next) next.focus()
  else if (by < 0) box.value?.focus()
}
</script>

<template>
  <div class="min-w-0">
    <button
      :id="name"
      ref="trigger"
      type="button"
      class="btn btn-sm border-base-300 bg-base-100 w-full justify-between font-normal"
      :popovertarget="popId"
      :style="anchor"
      :disabled="disabled"
      :aria-label="`${fieldLabel}: ${label}`"
      :data-testid="`field-${name}`"
    >
      <span class="truncate" dir="auto">{{ label }}</span>
      <ChevronDown aria-hidden="true" class="size-4 shrink-0 text-secondary" />
    </button>
    <div
      :id="popId"
      ref="panel"
      popover
      class="dropdown rounded-box border-base-300 bg-base-100 @container mt-1 w-[min(56rem,calc(100vw-2rem))] border p-3 shadow-md"
      :style="position"
      data-testid="extraction-source-panel"
      @toggle="toggled"
    >
      <div class="flex flex-col gap-2">
        <label class="input input-sm w-full">
          <Search aria-hidden="true" class="size-4 text-secondary" />
          <input
            ref="box"
            v-model="search"
            type="search"
            class="grow"
            :placeholder="t('extractionSource.search')"
            :aria-label="t('extractionSource.search')"
            data-testid="extraction-source-search"
            @keydown.down="first"
            @keydown.enter="first"
          />
          <span class="text-xs tabular-nums text-secondary" aria-live="polite">
            {{ t('extractionSource.of', { count: total, total: fields.length }) }}
          </span>
        </label>

        <div
          v-if="names.length > 1"
          class="flex flex-wrap gap-1"
          role="group"
          :aria-label="t('extractionSource.groups')"
        >
          <button
            type="button"
            class="btn btn-xs"
            :class="group === '' ? 'btn-active' : 'btn-ghost'"
            :aria-pressed="group === ''"
            @click="group = ''"
          >
            {{ t('extractionSource.allGroups') }}
            <span class="badge badge-ghost badge-xs tabular-nums">{{ total }}</span>
          </button>
          <button
            v-for="item in names"
            :key="item"
            type="button"
            class="btn btn-xs"
            :class="group === item ? 'btn-active' : 'btn-ghost'"
            :aria-pressed="group === item"
            :disabled="!tally.get(item)"
            :data-group="item"
            @click="group = group === item ? '' : item"
          >
            {{ item }}
            <span class="badge badge-ghost badge-xs tabular-nums">{{ tally.get(item) ?? 0 }}</span>
          </button>
        </div>

        <p v-if="failed" key="failed" class="text-sm text-error" role="alert">
          {{ t('extractionSource.failed') }}
        </p>
        <p v-else-if="groups.length === 0" key="none" class="p-2 text-sm text-secondary">
          {{ t('extractionSource.noMatches') }}
        </p>
        <div
          v-else
          key="groups"
          ref="list"
          class="relative flex max-h-80 flex-col gap-1 overflow-y-auto"
          @keydown.down="step($event, 1)"
          @keydown.up="step($event, -1)"
        >
          <section v-for="item in groups" :key="item.name" class="flex flex-col">
            <h4 class="bg-base-100 sticky top-0 z-1 px-2 py-1 text-xs font-semibold text-secondary">
              {{ item.name }}
            </h4>
            <div v-for="entity in item.entities" :key="entity.kindKey" class="flex flex-col">
              <span
                v-if="entity.fields.length > 1"
                class="px-3 pt-1 text-sm font-medium"
                dir="auto"
              >
                {{ entity.name }}
              </span>
              <button
                v-for="option in entity.fields"
                :key="`${option.guid}:${option.memberId}`"
                type="button"
                class="btn btn-sm h-auto min-h-8 w-full justify-start gap-2 py-1 font-normal"
                :class="[
                  isChosen(option, guid, memberId) ? 'btn-active' : 'btn-ghost',
                  entity.fields.length > 1 ? 'ps-6' : 'ps-3',
                ]"
                :aria-pressed="isChosen(option, guid, memberId)"
                :data-source="option.id"
                @click="choose(option)"
              >
                <span class="min-w-0 shrink-0 truncate text-start @2xl:w-72" dir="auto">
                  {{ entity.fields.length > 1 ? option.memberName : entity.name }}
                </span>
                <span
                  class="hidden min-w-0 flex-1 truncate text-start font-mono text-xs text-secondary @2xl:inline"
                  dir="ltr"
                >
                  {{ option.path }}
                </span>
                <span class="badge badge-ghost badge-xs ms-auto shrink-0">
                  {{ dataType(option.dataTypeId) }}
                </span>
                <span
                  v-if="option.archiveKey"
                  class="badge badge-primary badge-soft badge-xs shrink-0"
                >
                  {{ t('extractionSource.archiveKey') }}
                </span>
              </button>
            </div>
          </section>
        </div>
      </div>
    </div>
  </div>
</template>
