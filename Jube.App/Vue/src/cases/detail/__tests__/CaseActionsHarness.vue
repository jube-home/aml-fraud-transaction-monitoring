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
import type { CaseRow } from '../../types'
import CaseActionHost from '../CaseActionHost.vue'
import CaseActionLauncher from '../CaseActionLauncher.vue'
import type { CaseActionArgs, CaseActionId } from '../caseActionTypes'
import CaseDecide from '../CaseDecide.vue'
import type { CaseDetail } from '../types'
import { useCaseActions } from '../useCaseActions'

const props = withDefaults(
  defineProps<{
    detail: CaseDetail
    row: CaseRow | null
    userName: string
    canSuppress?: boolean
    canForce?: boolean
    canOverrideChecklist?: boolean
    showDecide?: boolean
    launcher?: CaseActionId
    launcherArgs?: CaseActionArgs
    density?: 'tile' | 'button'
  }>(),
  {
    canSuppress: false,
    canForce: false,
    canOverrideChecklist: false,
    showDecide: true,
    launcher: undefined,
    launcherArgs: undefined,
    density: 'button',
  },
)

useCaseActions({
  detail: () => props.detail,
  row: () => props.row,
  userName: () => props.userName,
  permissions: () => ({
    canSuppress: props.canSuppress,
    canForce: props.canForce,
    canOverrideChecklist: props.canOverrideChecklist,
  }),
})
</script>

<template>
  <CaseDecide v-if="showDecide" key="decide" />
  <CaseActionLauncher
    v-if="launcher"
    key="launcher"
    :action="launcher"
    :args="launcherArgs"
    :density="density"
    place="test"
  />
  <CaseActionHost />
</template>
