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
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { ShieldAlert, Webhook } from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../auth/me'
import CrudPanel from '../components/CrudPanel.vue'
import FieldHelp from '../components/FieldHelp.vue'
import type { RecordValues } from '../formModel/types'
import { hookPermission } from './hookApi'
import ApiAlert from '../components/ApiAlert.vue'

const { t } = useI18n()
const me = useQuery(meQueryOptions)
const allowed = computed(() => hasPermission(me.data.value, hookPermission))

function unscoped(row: RecordValues): boolean {
  return row.scopeId === null || row.scopeId === undefined
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminProcessHooks-page">
    <h1 class="sr-only">{{ t('processHooks.title') }}</h1>
    <h2 class="flex items-center gap-2 text-lg font-semibold">
      <Webhook class="size-4" aria-hidden="true" />
      {{ t('processHooks.title') }}
      <FieldHelp :label="t('processHooks.title')" :text="t('processHooks.hint')" />
    </h2>

    <div
      v-if="me.isSuccess.value && !allowed"
      key="denied"
      role="alert"
      class="alert alert-error"
      data-testid="hooks-denied"
    >
      <ShieldAlert class="size-5" aria-hidden="true" />
      <span>{{ t('processHooks.denied') }}</span>
    </div>

    <template v-else-if="allowed">
      <ApiAlert kind="info" data-testid="hooks-unscoped-note">{{
        t('processHooks.unscoped')
      }}</ApiAlert>
      <CrudPanel area="ProcessHook" :row-filter="unscoped" />
    </template>
  </section>
</template>
