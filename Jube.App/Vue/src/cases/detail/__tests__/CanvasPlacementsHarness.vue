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
import type { Component } from 'vue'
import type { CaseRow } from '../../types'
import CaseActionHost from '../CaseActionHost.vue'
import type { CasePermissions } from '../caseActionTypes'
import type { CaseDetail } from '../types'
import { useCaseActions } from '../useCaseActions'

const props = defineProps<{
  detail: CaseDetail
  row: CaseRow | null
  userName: string
  target: Component
  targetProps: Record<string, unknown>
  allow?: Partial<CasePermissions>
}>()

useCaseActions({
  detail: () => props.detail,
  row: () => props.row,
  userName: () => props.userName,
  permissions: () => ({
    canSuppress: false,
    canForce: false,
    canOverrideChecklist: false,
    ...props.allow,
  }),
})
</script>

<template>
  <component :is="target" v-bind="targetProps" />
  <CaseActionHost />
</template>
