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
import {RouterLink} from 'vue-router'
import {useQuery} from '@tanstack/vue-query'
import {GitBranch} from 'lucide-vue-next'
import {hasPermission, meQueryOptions} from '../auth/me'
import FieldHelp from '../components/FieldHelp.vue'
import {formatWhen, instanceApi, instanceListKey, startPermission, stateClass} from './instanceApi'

const {t, locale} = useI18n()
const me = useQuery(meQueryOptions)
const allowed = computed(() => hasPermission(me.data.value, startPermission))

const businessKey = ref('')
const definitionKey = ref('')
const applied = ref({businessKey: '', definitionKey: ''})

const instances = useQuery({
  queryKey: computed(() => instanceListKey(applied.value.businessKey, applied.value.definitionKey)),
  queryFn: () => instanceApi.list(applied.value.businessKey, applied.value.definitionKey),
  enabled: allowed,
  staleTime: 5_000,
  retry: false,
})

function search(): void {
  applied.value = {businessKey: businessKey.value, definitionKey: definitionKey.value}
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminProcessInstances-page">
    <h1 class="flex items-center gap-2 text-lg font-semibold">
      <GitBranch class="size-4" aria-hidden="true"/>
      {{ t('processInstances.title') }}
      <FieldHelp :label="t('processInstances.title')" :text="t('processInstances.hint')"/>
    </h1>

    <p v-if="me.isSuccess.value && !allowed" role="alert" class="text-sm" data-testid="instances-denied">
      {{ t('processInstances.denied') }}
    </p>

    <template v-else-if="allowed">
      <form class="flex flex-wrap items-end gap-2" data-testid="instances-filter" @submit.prevent="search">
        <input v-model="businessKey" type="text" class="input input-sm" maxlength="100"
               :placeholder="t('processInstances.businessKey')" :aria-label="t('processInstances.businessKey')"
               data-testid="instances-business-key"/>
        <input v-model="definitionKey" type="text" class="input input-sm" maxlength="64"
               :placeholder="t('processInstances.definition')" :aria-label="t('processInstances.definition')"
               data-testid="instances-definition"/>
        <button type="submit" class="btn btn-sm btn-primary" data-testid="instances-search">
          {{ t('processInstances.search') }}
        </button>
      </form>

      <p v-if="instances.isError.value" role="alert" class="text-sm" data-testid="instances-failed">
        {{ t('processInstances.failed') }}
      </p>

      <p v-else-if="(instances.data.value ?? []).length === 0 && !instances.isPending.value"
         class="text-base-content/70 text-sm" data-testid="instances-empty">
        {{ t('processInstances.none') }}
      </p>

      <div v-if="(instances.data.value ?? []).length > 0" class="min-w-0 overflow-auto">
        <table class="table table-sm" data-testid="instances-table">
          <thead class="text-base-content">
          <tr>
            <th>{{ t('processInstances.businessKey') }}</th>
            <th>{{ t('processInstances.definition') }}</th>
            <th>{{ t('processInstances.state') }}</th>
            <th>{{ t('processInstances.startedBy') }}</th>
            <th>{{ t('processInstances.started') }}</th>
            <th><span class="sr-only">{{ t('processInstances.open') }}</span></th>
          </tr>
          </thead>
          <tbody>
          <tr v-for="row in instances.data.value" :key="row.instanceId">
            <td>{{ row.businessKey }}</td>
            <td>{{ row.definitionKey }}</td>
            <td>
              <span class="badge badge-sm" :class="stateClass(row.state)">{{
                  t(`processInstances.states.${row.state}`)
                }}</span>
            </td>
            <td>
              {{ row.startedUser }}
              <span v-if="row.hookId !== null" class="text-base-content/60 text-xs">
                ({{ t('processInstances.viaHook', {id: row.hookId}) }})
              </span>
            </td>
            <td>{{ formatWhen(row.createdDate, locale) }}</td>
            <td>
              <RouterLink class="btn btn-xs" :to="{name: 'adminProcessInstance', params: {id: row.instanceId}}"
                          :data-testid="`instance-open-${row.instanceId}`">
                {{ t('processInstances.open') }}
              </RouterLink>
            </td>
          </tr>
          </tbody>
        </table>
      </div>
    </template>
  </section>
</template>
