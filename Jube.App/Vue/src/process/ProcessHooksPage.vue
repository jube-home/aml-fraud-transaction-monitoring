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
import {computed, ref} from 'vue'
import {useI18n} from 'vue-i18n'
import {useMutation, useQuery, useQueryClient} from '@tanstack/vue-query'
import {Webhook} from 'lucide-vue-next'
import {hasPermission, meQueryOptions} from '../auth/me'
import FieldHelp from '../components/FieldHelp.vue'
import {useToasts} from '../stores/toasts'
import {definitionLabel} from './definitionName'
import ProcessPicker from './ProcessPicker.vue'
import {
  blankHook,
  eventsKey,
  hookApi,
  hookIssues,
  hookKey,
  hookListKey,
  hookPermission,
  modeCorrelate,
  modeStart,
  toMapping,
  toRows,
  type Hook,
  type MappingRow,
} from './hookApi'

const {t} = useI18n()
const toasts = useToasts()
const client = useQueryClient()
const me = useQuery(meQueryOptions)
const allowed = computed(() => hasPermission(me.data.value, hookPermission))

const hooks = useQuery({queryKey: hookListKey, queryFn: () => hookApi.list(), enabled: allowed, retry: false})
const events = useQuery({queryKey: eventsKey, queryFn: () => hookApi.events(), enabled: allowed, retry: false})

const editing = ref<Hook | null>(null)
const rows = ref<MappingRow[]>([])
const attempted = ref(false)

const exposed = computed(() => events.data.value?.find((e) => e.kind === editing.value?.eventKind)?.variables ?? [])
const issues = computed(() => (editing.value ? hookIssues(editing.value) : []))

function eventName(kind: number): string {
  return events.data.value?.find((e) => e.kind === kind)?.name ?? String(kind)
}

function start(hook: Hook | null): void {
  editing.value = hook ? {...hook, variableMapping: {...hook.variableMapping}} : blankHook()
  rows.value = toRows(editing.value.variableMapping)
  attempted.value = false
}

const save = useMutation({
  mutationFn: () => hookApi.save({...editing.value!, variableMapping: toMapping(rows.value)}),
  onSuccess: () => {
    toasts.success(t('processHooks.saved'))
    editing.value = null
    void client.invalidateQueries({queryKey: hookKey})
  },
  onError: (error) => toasts.apiError(error),
})

const remove = useMutation({
  mutationFn: (id: number) => hookApi.remove(id),
  onSuccess: () => {
    toasts.success(t('processHooks.deleted'))
    void client.invalidateQueries({queryKey: hookKey})
  },
  onError: (error) => toasts.apiError(error),
})

function submit(): void {
  attempted.value = true

  if (issues.value.length === 0) save.mutate()
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminProcessHooks-page">
    <h1 class="flex items-center gap-2 text-lg font-semibold">
      <Webhook class="size-4" aria-hidden="true"/>
      {{ t('processHooks.title') }}
      <FieldHelp :label="t('processHooks.title')" :text="t('processHooks.hint')"/>
    </h1>

    <p v-if="me.isSuccess.value && !allowed" role="alert" class="text-sm" data-testid="hooks-denied">
      {{ t('processHooks.denied') }}
    </p>

    <template v-else-if="allowed">
      <p v-if="hooks.isError.value" role="alert" class="text-sm" data-testid="hooks-failed">
        {{ t('processHooks.failed') }}
      </p>

      <p v-else-if="(hooks.data.value ?? []).length === 0 && !hooks.isPending.value"
         class="text-base-content/70 text-sm" data-testid="hooks-empty">
        {{ t('processHooks.none') }}
      </p>

      <div v-if="(hooks.data.value ?? []).length > 0" class="min-w-0 overflow-auto">
        <table class="table table-sm" data-testid="hooks-table">
          <thead class="text-base-content">
          <tr>
            <th>{{ t('processHooks.name') }}</th>
            <th>{{ t('processHooks.event') }}</th>
            <th>{{ t('processHooks.mode') }}</th>
            <th>{{ t('processHooks.process') }}</th>
            <th>{{ t('processHooks.enabled') }}</th>
            <th><span class="sr-only">{{ t('processHooks.actions') }}</span></th>
          </tr>
          </thead>
          <tbody>
          <tr v-for="row in hooks.data.value" :key="row.id">
            <td>
              {{ row.name }}
              <span v-if="row.managedByBinding" class="badge badge-sm ml-1" data-testid="hook-managed">
                {{ t('processHooks.managed') }}
              </span>
            </td>
            <td>{{ eventName(row.eventKind) }}<span v-if="row.scopeId !== null"> ({{ row.scopeId }})</span></td>
            <td>{{ t(`processHooks.modes.${row.mode}`) }}</td>
            <td :title="row.definitionKey">{{ definitionLabel(row.definitionName, row.definitionKey) }}</td>
            <td>{{ row.enabled ? t('processHooks.yes') : t('processHooks.no') }}</td>
            <td class="flex gap-1">
              <button v-if="!row.managedByBinding" type="button" class="btn btn-xs" :data-testid="`hook-edit-${row.id}`" @click="start(row)">
                {{ t('processHooks.edit') }}
              </button>
              <button v-if="!row.managedByBinding" type="button" class="btn btn-xs btn-error" :disabled="remove.isPending.value"
                      :data-testid="`hook-delete-${row.id}`" @click="remove.mutate(row.id)">
                {{ t('processHooks.delete') }}
              </button>
            </td>
          </tr>
          </tbody>
        </table>
      </div>

      <div>
        <button v-if="!editing" type="button" class="btn btn-sm btn-primary" data-testid="hook-new" @click="start(null)">
          {{ t('processHooks.new') }}
        </button>
      </div>

      <form v-if="editing" class="flex max-w-xl flex-col gap-3" data-testid="hook-form" @submit.prevent="submit">
        <input v-model="editing.name" type="text" class="input input-sm" maxlength="100"
               :placeholder="t('processHooks.name')" :aria-label="t('processHooks.name')"
               :aria-invalid="attempted && issues.includes('name')" data-testid="hook-name"/>

        <select v-model.number="editing.eventKind" class="select select-sm" :aria-label="t('processHooks.event')"
                data-testid="hook-event">
          <option v-for="kind in events.data.value ?? []" :key="kind.kind" :value="kind.kind">{{ kind.name }}</option>
        </select>

        <input v-model.number="editing.scopeId" type="number" min="1" class="input input-sm"
               :placeholder="t('processHooks.scope')" :aria-label="t('processHooks.scope')" data-testid="hook-scope"/>

        <select v-model.number="editing.mode" class="select select-sm" :aria-label="t('processHooks.mode')"
                data-testid="hook-mode">
          <option :value="1">{{ t('processHooks.modes.1') }}</option>
          <option :value="2">{{ t('processHooks.modes.2') }}</option>
        </select>

        <ProcessPicker v-model="editing.definitionKey" :label="t('processHooks.process')"
                       :aria-invalid="attempted && issues.includes('definitionKey')" data-testid="hook-definition"/>

        <input v-if="editing.mode === modeCorrelate" v-model="editing.messageName" type="text" class="input input-sm"
               maxlength="100" :placeholder="t('processHooks.message')" :aria-label="t('processHooks.message')"
               :aria-invalid="attempted && issues.includes('messageName')" data-testid="hook-message"/>

        <fieldset class="fieldset" data-testid="hook-mapping">
          <legend class="fieldset-legend">{{ t('processHooks.mapping') }}</legend>
          <p class="text-base-content/70 text-xs">{{ t('processHooks.mappingNote', {variables: exposed.join(', ')}) }}</p>
          <div v-for="(row, index) in rows" :key="index" class="flex gap-2">
            <input v-model="row.target" type="text" class="input input-sm" maxlength="64"
                   :placeholder="t('processHooks.target')" :aria-label="t('processHooks.target')"/>
            <select v-model="row.source" class="select select-sm" :aria-label="t('processHooks.source')">
              <option v-for="name in exposed" :key="name" :value="name">{{ name }}</option>
            </select>
            <button type="button" class="btn btn-xs" @click="rows.splice(index, 1)">{{ t('processHooks.remove') }}</button>
          </div>
          <button type="button" class="btn btn-xs" data-testid="hook-add-mapping"
                  @click="rows.push({target: '', source: exposed[0] ?? ''})">{{ t('processHooks.addMapping') }}
          </button>
        </fieldset>

        <label class="flex items-center gap-2 text-sm">
          <input v-model="editing.enabled" type="checkbox" class="checkbox checkbox-sm"/>{{ t('processHooks.enabled') }}
        </label>
        <label class="flex items-center gap-2 text-sm">
          <input v-model="editing.dedupePerBusinessKey" type="checkbox" class="checkbox checkbox-sm"/>
          {{ t('processHooks.dedupe') }}
        </label>
        <label class="flex items-center gap-2 text-sm">
          <input v-model="editing.reEntrant" type="checkbox" class="checkbox checkbox-sm" data-testid="hook-reentrant"/>
          {{ t('processHooks.reEntrant') }}
        </label>

        <label v-if="editing.mode === modeStart" class="flex flex-col gap-1 text-sm">
          {{ t('processBinding.policyLabel') }}
          <select v-model.number="editing.completionPolicy" class="select select-sm w-72" data-testid="hook-policy">
            <option :value="0">{{ t('processBinding.policy.0') }}</option>
            <option :value="1">{{ t('processBinding.policy.1') }}</option>
          </select>
        </label>

        <div class="flex flex-wrap gap-2">
          <input v-model.number="editing.maxStartsPerMinute" type="number" min="1" max="10000"
                 class="input input-sm w-40" :aria-label="t('processHooks.perMinute')"
                 :placeholder="t('processHooks.perMinute')" :aria-invalid="attempted && issues.includes('maxStartsPerMinute')"/>
          <input v-model.number="editing.maxConcurrentInstances" type="number" min="1" max="100000"
                 class="input input-sm w-40" :aria-label="t('processHooks.concurrent')"
                 :placeholder="t('processHooks.concurrent')" :aria-invalid="attempted && issues.includes('maxConcurrentInstances')"/>
        </div>

        <p v-if="attempted && issues.length > 0" role="alert" class="text-sm" data-testid="hook-issues">
          {{ t('processHooks.fix') }}
        </p>

        <div class="flex gap-2">
          <button type="submit" class="btn btn-sm btn-primary" :disabled="save.isPending.value" data-testid="hook-save">
            {{ t('processHooks.save') }}
          </button>
          <button type="button" class="btn btn-sm" @click="editing = null">{{ t('processHooks.cancel') }}</button>
        </div>
      </form>
    </template>
  </section>
</template>
