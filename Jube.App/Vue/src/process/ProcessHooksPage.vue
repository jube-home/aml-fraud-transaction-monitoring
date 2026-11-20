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
import {computed} from 'vue'
import {useI18n} from 'vue-i18n'
import {useQuery} from '@tanstack/vue-query'
import {Webhook} from 'lucide-vue-next'
import {hasPermission, meQueryOptions} from '../auth/me'
import CrudPanel from '../components/CrudPanel.vue'
import FieldHelp from '../components/FieldHelp.vue'
import HookDefinitionControl from './HookDefinitionControl.vue'
import HookMappingControl from './HookMappingControl.vue'
import {hookPermission} from './hookApi'

const controls = {definitionKey: HookDefinitionControl, variableMapping: HookMappingControl}

const {t} = useI18n()
const me = useQuery(meQueryOptions)
const allowed = computed(() => hasPermission(me.data.value, hookPermission))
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

    <CrudPanel v-else-if="allowed" area="ProcessHook" :field-controls="controls"/>
  </section>
</template>
