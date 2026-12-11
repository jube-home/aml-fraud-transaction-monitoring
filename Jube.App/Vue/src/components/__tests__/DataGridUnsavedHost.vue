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
import DataGrid from '../DataGrid.vue'
import DataGridUnsavedDraft from './DataGridUnsavedDraft.vue'

const columns = [{ field: 'name', title: 'Name' }]
const rows = [
  { id: 1, name: 'one' },
  { id: 2, name: 'two' },
]
const labels = { expand: 'Expand', collapse: 'Collapse', reset: 'Reset' }
const pager = {
  navigation: 'Pages',
  summary: () => '',
  page: () => '',
  pageSize: 'Size',
  first: 'First',
  previous: 'Previous',
  next: 'Next',
  last: 'Last',
}
</script>

<template>
  <DataGrid
    :columns="columns"
    :rows="rows"
    empty-text="none"
    label="grid"
    row-key="id"
    :page-size="1"
    :page-sizes="[1]"
    :pager-labels="pager"
    :expand-labels="labels"
  >
    <template #summary>
      <DataGridUnsavedDraft />
    </template>
  </DataGrid>
</template>
