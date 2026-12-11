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
import DatasourceTemplateEditor from '../datasource/DatasourceTemplateEditor.vue'
import PanelCard from './PanelCard.vue'
import TemplatePreview from './TemplatePreview.vue'

defineProps<{ modelValue: string; locked?: boolean; placeholder?: string }>()

const emit = defineEmits<{ 'update:modelValue': [value: string] }>()

const { t } = useI18n()
</script>

<template>
  <div class="flex min-w-0 flex-col gap-3" data-testid="case-template-editor">
    <PanelCard :title="t('caseTemplate.label')" compact>
      <DatasourceTemplateEditor
        :model-value="modelValue"
        :label="t('caseTemplate.label')"
        :placeholder="placeholder ?? t('caseTemplate.placeholder')"
        :readonly="locked"
        @update:model-value="emit('update:modelValue', $event)"
      />
    </PanelCard>
    <PanelCard :title="t('caseTemplate.preview')" compact>
      <p class="text-xs text-base-content/70">{{ t('caseTemplate.previewHint') }}</p>
      <TemplatePreview :html="modelValue" :label="t('caseTemplate.preview')" />
    </PanelCard>
  </div>
</template>
