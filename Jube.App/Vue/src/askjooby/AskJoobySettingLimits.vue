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
import {useI18n} from 'vue-i18n'
import {rangeText, type AskJoobySetting} from './askJoobySettingsApi'

defineProps<{ setting: AskJoobySetting }>()

const {t} = useI18n()
</script>

<template>
  <p
    class="label flex-wrap gap-x-3 gap-y-1 whitespace-normal"
    :data-testid="`settings-limits-${setting.key}`"
  >
    <span v-if="setting.default !== null">{{
        t('askJoobySettings.defaultIs', {value: setting.default})
      }}</span>
    <span v-if="rangeText(setting)">{{
        t('askJoobySettings.range', {range: rangeText(setting)})
      }}</span>
    <span v-if="setting.ceiling !== null" :data-testid="`settings-ceiling-${setting.key}`">{{
        t('askJoobySettings.ceiling', {value: setting.ceiling})
      }}</span>
  </p>
</template>
