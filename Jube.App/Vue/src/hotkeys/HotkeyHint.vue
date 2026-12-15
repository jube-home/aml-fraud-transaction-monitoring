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
import { display } from './keys'
import { findHotkey } from './registry'

const props = defineProps<{ id?: string; spec?: string }>()

const { t } = useI18n()
const chips = computed(() => {
  if (props.spec !== undefined) return display(props.spec)

  const hotkey = props.id === undefined ? undefined : findHotkey(props.id)

  return hotkey === undefined ? [] : display(hotkey.spec)
})
</script>

<template>
  <span v-if="chips.length > 0" class="inline-flex items-center gap-1" data-testid="hotkey-hint">
    <template v-for="(step, index) in chips" :key="index">
      <span v-if="index > 0" class="text-base-content/70 text-xs">{{ t('hotkeys.then') }}</span>
      <kbd v-for="token in step" :key="token" class="kbd kbd-sm text-base-content">{{ token }}</kbd>
    </template>
  </span>
</template>
