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
import { useI18n } from 'vue-i18n'
import { Power } from 'lucide-vue-next'

const { t } = useI18n()
</script>

<template>
  <div role="note" class="alert alert-soft alert-info items-start" data-testid="process-engine-off">
    <Power class="size-5" aria-hidden="true" />
    <div class="min-w-0">
      <p class="font-semibold">{{ t('processEngineOff.title') }}</p>
      <p class="text-sm">{{ t('processEngineOff.body') }}</p>
    </div>
  </div>
</template>
