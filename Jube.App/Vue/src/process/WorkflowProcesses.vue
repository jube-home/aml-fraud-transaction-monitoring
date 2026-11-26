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
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery, useQueryClient } from '@tanstack/vue-query'
import { CirclePlay, ListOrdered, Zap } from 'lucide-vue-next'
import { useApi } from '../api/useApi'
import CrudPanel from '../components/CrudPanel.vue'
import PanelCard from '../components/PanelCard.vue'
import { definitionLabel } from './definitionName'
import { hookApi, modeCorrelate, type Hook } from './hookApi'
import { offerApi, offerWorkflowKind } from './offerApi'
import ProcessOfferPanel from './ProcessOfferPanel.vue'
import { queryKeys } from '../api/queryKeys'

interface Binding {
  id: number
  decisionKindId: number
  definitionKey: string
  definitionName?: string | null
  enabled: boolean
}

interface Decision {
  id: number
  name: string
}

type Section = 'hooks' | 'offers' | 'decides'

const props = defineProps<{ workflowId: number; guid: string }>()

const { t } = useI18n()
const client = useQueryClient()

const open = ref<Section | null>(null)
const editing = ref<number | null>(null)

const hooks = useQuery({
  queryKey: [...queryKeys.service('ProcessHook'), 'scope', props.workflowId],
  queryFn: () => useApi<Hook[]>(`/api/ProcessHook/ByScopeId/${props.workflowId}`),
  retry: false,
})

const events = useQuery({
  queryKey: [...queryKeys.service('ProcessHook'), 'events'],
  queryFn: () => hookApi.events(),
  staleTime: 60_000,
  retry: false,
})

const bindings = useQuery({
  queryKey: [...queryKeys.service('ProcessBinding'), 'guid', props.guid],
  queryFn: () => useApi<Binding[]>(`/api/ProcessBinding/ByEntityGuid/${props.guid}`),
  retry: false,
})

const decisions = useQuery({
  queryKey: [...queryKeys.service('ProcessBinding'), 'decisions', props.guid],
  queryFn: () => useApi<Decision[]>(`/api/ProcessBinding/DecisionsByEntityGuid/${props.guid}`),
  staleTime: 60_000,
  retry: false,
})

const offers = useQuery({
  queryKey: [...queryKeys.service('ProcessOffer'), offerWorkflowKind, props.guid],
  queryFn: () => offerApi.list(offerWorkflowKind, props.guid),
  retry: false,
})

const ownHooks = computed(() => (hooks.data.value ?? []).filter((hook) => !hook.managedByBinding))
const ownBindings = computed(() => bindings.data.value ?? [])
const offered = computed(() => offers.data.value ?? [])

function eventName(kind: number): string {
  return events.data.value?.find((event) => event.kind === kind)?.name ?? String(kind)
}

function decisionName(id: number): string {
  return (
    decisions.data.value?.find((decision) => decision.id === id)?.name ??
    t('processHub.startsWhenUsed')
  )
}

function hookSentence(hook: Hook): string {
  const process = definitionLabel(hook.definitionName ?? null, hook.definitionKey)

  return hook.mode === modeCorrelate
    ? t('processHub.hookWakes', {
        event: eventName(hook.eventKind),
        process,
        message: hook.messageName ?? '',
      })
    : t('processHub.hookStarts', { event: eventName(hook.eventKind), process })
}

function toggle(section: Section): void {
  open.value = open.value === section ? null : section
  editing.value = null
}

function done(): void {
  editing.value = null
  void client.invalidateQueries({ queryKey: queryKeys.service('ProcessHook') })
  void client.invalidateQueries({ queryKey: queryKeys.service('ProcessBinding') })
}

const rows = computed(() => [
  {
    id: 'hooks' as const,
    icon: Zap,
    title: t('processHub.hooksTitle'),
    hint: t('processHub.hooksHint'),
    count: ownHooks.value.length,
    pending: hooks.isPending.value,
  },
  {
    id: 'offers' as const,
    icon: ListOrdered,
    title: t('processHub.offersTitle'),
    hint: t('processHub.offersHint'),
    count: offered.value.length,
    pending: offers.isPending.value,
  },
  {
    id: 'decides' as const,
    icon: CirclePlay,
    title: t('processHub.decidesTitle'),
    hint: t('processHub.decidesHint'),
    count: ownBindings.value.length,
    pending: bindings.isPending.value,
  },
])
</script>

<template>
  <div class="flex min-w-0 flex-col gap-3" data-testid="workflow-processes">
    <ul class="flex flex-col gap-2">
      <li
        v-for="row in rows"
        :key="row.id"
        class="rounded-box border-base-300 bg-base-100 flex min-w-0 flex-wrap items-center gap-3 border px-3 py-2"
        :data-testid="`workflow-processes-${row.id}`"
      >
        <span
          class="bg-primary/10 text-primary grid size-8 shrink-0 place-items-center rounded-field"
          aria-hidden="true"
        >
          <component :is="row.icon" class="size-4" />
        </span>
        <div class="flex min-w-0 flex-1 flex-col">
          <span class="text-sm font-semibold">{{ row.title }}</span>
          <span class="text-base-content/70 text-xs">{{ row.hint }}</span>
        </div>
        <span
          class="badge badge-sm font-mono tabular-nums"
          :class="row.count > 0 ? 'badge-primary' : 'badge-ghost'"
        >
          {{ row.pending ? '…' : row.count }}
        </span>
        <button
          type="button"
          class="btn btn-sm"
          :aria-expanded="open === row.id"
          :data-testid="`workflow-processes-toggle-${row.id}`"
          @click="toggle(row.id)"
        >
          {{ open === row.id ? t('processHub.hide') : t('processHub.show') }}
        </button>
      </li>
    </ul>

    <PanelCard
      v-if="open === 'hooks'"
      :title="t('processHub.hooksTitle')"
      compact
      data-testid="workflow-processes-hooks-panel"
    >
      <template #icon>
        <Zap class="size-4" />
      </template>
      <template #actions>
        <button
          v-if="editing === null"
          type="button"
          class="btn btn-sm btn-primary ms-auto"
          data-testid="workflow-processes-hook-add"
          @click="editing = 0"
        >
          {{ t('processHub.add') }}
        </button>
      </template>
      <CrudPanel
        v-if="editing !== null"
        key="hook-form"
        area="ProcessHook"
        :parent-id="workflowId"
        :initial-id="editing === 0 ? undefined : editing"
        :start-new="editing === 0"
        form-only
        @saved="done"
        @deleted="done"
        @back="done"
        @closed="done"
      />
      <template v-else>
        <p v-if="ownHooks.length === 0" class="text-base-content/70 py-4 text-center text-sm">
          {{ t('processHub.none') }}
        </p>
        <ul v-else class="flex flex-col gap-2">
          <li
            v-for="hook in ownHooks"
            :key="hook.id"
            class="flex min-w-0 flex-wrap items-center gap-2 text-sm"
          >
            <span class="min-w-0 flex-1">{{ hookSentence(hook) }}</span>
            <span v-if="!hook.enabled" class="badge badge-ghost badge-sm">{{
              t('processHub.off')
            }}</span>
            <button
              type="button"
              class="btn btn-xs"
              :data-testid="`workflow-processes-hook-edit-${hook.id}`"
              @click="editing = hook.id"
            >
              {{ t('processHub.edit') }}
            </button>
          </li>
        </ul>
      </template>
    </PanelCard>

    <ProcessOfferPanel v-if="open === 'offers'" :kind="offerWorkflowKind" :guid="guid" />

    <PanelCard
      v-if="open === 'decides'"
      :title="t('processHub.decidesTitle')"
      compact
      data-testid="workflow-processes-decides-panel"
    >
      <template #icon>
        <CirclePlay class="size-4" />
      </template>
      <template #actions>
        <button
          v-if="editing === null"
          type="button"
          class="btn btn-sm btn-primary ms-auto"
          data-testid="workflow-processes-binding-add"
          @click="editing = 0"
        >
          {{ t('processHub.add') }}
        </button>
      </template>
      <CrudPanel
        v-if="editing !== null"
        key="binding-form"
        area="ProcessBinding"
        :parent-id="guid"
        :initial-id="editing === 0 ? undefined : editing"
        :start-new="editing === 0"
        form-only
        @saved="done"
        @deleted="done"
        @back="done"
        @closed="done"
      />
      <template v-else>
        <p v-if="ownBindings.length === 0" class="text-base-content/70 py-4 text-center text-sm">
          {{ t('processHub.none') }}
        </p>
        <ul v-else class="flex flex-col gap-2">
          <li
            v-for="binding in ownBindings"
            :key="binding.id"
            class="flex min-w-0 flex-wrap items-center gap-2 text-sm"
          >
            <span class="min-w-0 flex-1">
              {{
                t('processHub.decideSentence', {
                  decision: decisionName(binding.decisionKindId),
                  process: definitionLabel(binding.definitionName ?? null, binding.definitionKey),
                })
              }}
            </span>
            <span v-if="!binding.enabled" class="badge badge-ghost badge-sm">{{
              t('processHub.off')
            }}</span>
            <button
              type="button"
              class="btn btn-xs"
              :data-testid="`workflow-processes-binding-edit-${binding.id}`"
              @click="editing = binding.id"
            >
              {{ t('processHub.edit') }}
            </button>
          </li>
        </ul>
      </template>
    </PanelCard>
  </div>
</template>
