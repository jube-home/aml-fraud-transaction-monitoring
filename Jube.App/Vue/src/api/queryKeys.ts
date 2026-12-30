/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */
import { apiLanguage } from './language'

import type { MappingEntry } from '../datasource/types'
import type { OverrideScope } from '../overrides/types'
import type { SanctionParams } from '../sanction/types'

export const typeModelFamily = 'typeModel'

export const queryKeys = {
  defaultProvision: (areaId: number) => ['defaultProvision', areaId] as const,
  visualisationTile: (id: number) => ['visualisationTile', id] as const,
  datasourceChartKinds: () => ['datasource', 'chartKinds', apiLanguage.value] as const,
  datasourceIntrospect: (
    registryId: number,
    command: string,
    kindId: number,
    mapping: MappingEntry[],
    templateText: string,
  ) =>
    [
      'datasource',
      'introspect',
      registryId,
      command,
      kindId,
      mapping,
      templateText,
      apiLanguage.value,
    ] as const,
  datasourceCheckSql: (registryId: number, command: string) =>
    ['datasource', 'checkSql', registryId, command, apiLanguage.value] as const,
  datasourcePreview: (
    registryId: number,
    command: string,
    kindId: number,
    mapping: MappingEntry[],
    templateText: string,
    includeGrid: boolean,
    gridHidden: string[],
    parameters: unknown,
  ) =>
    [
      'datasource',
      'preview',
      registryId,
      command,
      kindId,
      mapping,
      templateText,
      includeGrid,
      gridHidden,
      parameters,
      apiLanguage.value,
    ] as const,
  datasourceRegistries: () => ['datasource', 'registries'] as const,
  datasourceList: (registryId: number) => ['datasource', 'list', registryId] as const,
  datasourceRecord: (id: number) => ['datasource', 'record', id] as const,
  visualisationDirectory: () => ['visualisation', 'directory'] as const,
  visualisationAll: () => ['visualisation', 'all'] as const,
  visualisationSummary: () => ['visualisation', 'summary'] as const,
  visualisationBundle: () => ['visualisation', 'bundle'] as const,
  visualisationRegistry: (guid: string) => ['visualisation', 'registry', guid] as const,
  visualisationParameters: (registryId: number) =>
    ['visualisation', 'parameters', registryId] as const,
  visualisationTiles: (registryId: number) => ['visualisation', 'tiles', registryId] as const,
  visualisationCard: (id: number, parameters: unknown, generation: number, contextId = 0) =>
    ['visualisation', 'card', id, parameters, generation, contextId, apiLanguage.value] as const,
  preservationSummary: () => ['preservation', 'summary'] as const,
  preservationSnapshots: () => ['preservation', 'snapshots'] as const,
  antiforgery: () => ['antiforgery'] as const,
  me: () => ['me'] as const,
  service: (area: string) => ['service', area] as const,
  tenants: () => ['tenants'] as const,
  caseFilterCompletions: (workflow: string) =>
    ['filterBuilder', 'caseCompletions', workflow] as const,
  caseFilterStatuses: (workflow: string) => ['filterBuilder', 'caseStatuses', workflow] as const,
  exhaustiveFilterCompletions: (source: string) =>
    ['filterBuilder', 'exhaustiveCompletions', source] as const,
  permissionRoles: () => ['permissions', 'roles'] as const,
  permissionSpecifications: () => ['permissions', 'specifications'] as const,
  permissionGrants: (roleRegistryId: number) => ['permissions', 'grants', roleRegistryId] as const,
  roleAllocation: (baseEndpoint: string, guid: string) =>
    ['roleAllocation', baseEndpoint, guid] as const,
  approvalAll: () => ['approval'] as const,
  approval: (endpoint: string, entityId: number) => ['approval', endpoint, entityId] as const,
  approvalStatus: (kind: number, entityId: number) =>
    ['approval', 'status', kind, entityId] as const,
  approvalChanges: (kind: number, entityId: number, version: number, against: number | null) =>
    ['approval', 'changes', kind, entityId, version, against] as const,
  valueGrid: (endpoint: string, parentId: number) => ['valueGrid', endpoint, parentId] as const,
  formModels: () => [typeModelFamily, 'form', apiLanguage.value] as const,
  gridModels: () => [typeModelFamily, 'grids', apiLanguage.value] as const,
  gridModel: (area: string) => [typeModelFamily, 'grid', area, apiLanguage.value] as const,
  gridRows: (area: string, params: Record<string, string | number>) =>
    ['gridData', area, params] as const,
  apiKeys: (userRegistryId: number) => ['service', 'UserRegistryApiKey', userRegistryId] as const,
  formRecords: (area: string, parentId: number | string | undefined) =>
    ['service', area, 'records', parentId ?? 0] as const,
  formRecord: (area: string, id: number) => ['service', area, 'record', id] as const,
  formLookup: (source: string) => ['lookup', source] as const,
  overrideKeyNames: () => ['override', 'keyNames'] as const,
  overrideKeys: () => ['override', 'keys'] as const,
  overrideValues: (overrideKey: string) => ['override', 'values', overrideKey] as const,
  overrideModels: (scope: OverrideScope) => ['override', 'models', scope] as const,
  overrideRules: (scope: OverrideScope, entityAnalysisModelGuid: string) =>
    ['override', 'rules', scope, entityAnalysisModelGuid] as const,
  exhaustive: (id: number, part: string, ...rest: (string | number)[]) =>
    ['exhaustive', id, part, ...rest] as const,
  analyticsInstances: () => ['analytics', 'instances'] as const,
  analyticsModelNames: () => ['analytics', 'modelNames'] as const,
  analyticsStatuses: (modelIds: number[]) => ['analytics', 'statuses', modelIds] as const,
  analyticsModels: (instanceId: number) => ['analytics', 'models', instanceId] as const,
  analyticsModel: (modelId: number) => ['analytics', 'model', modelId] as const,
  analyticsVersions: (modelId: number) => ['analytics', 'versions', modelId] as const,
  analyticsVersion: (versionId: number) => ['analytics', 'version', versionId] as const,
  analyticsPromotion: (versionId: number) => ['analytics', 'promotion', versionId] as const,
  analyticsNarrative: (versionId: number) => ['analytics', 'narrative', versionId] as const,
  analyticsCompare: (a: number, b: number) => ['analytics', 'compare', a, b] as const,
  datasets: () => ['datasets', 'list'] as const,
  datasetDetail: (kind: string, id: number) => ['datasets', 'detail', kind, id] as const,
  datasetUpload: (guid: string) => ['datasets', 'upload', guid] as const,
  sanctionSources: () => ['sanctions', 'sources'] as const,
  sanctionImports: (sourceId: number) => ['sanctions', 'imports', sourceId] as const,
  sanctionImport: (guid: string) => ['sanctions', 'import', guid] as const,
  sampleModels: () => ['sample', 'models'] as const,
  testRequest: (modelId: number) => ['testRequest', modelId] as const,
  integrityReport: (modelId: number) => ['integrity', 'report', modelId] as const,
  integrityEngine: (modelId: number) => ['integrity', 'engine', modelId] as const,
  integrityGraph: (modelId: number) => ['integrity', 'graph', modelId] as const,
  integrityPendingAll: () => ['integrity', 'pending'] as const,
  integrityPending: (modelId: number) => ['integrity', 'pending', modelId] as const,
  integritySchedule: (modelId?: number) => ['integrity', 'schedule', modelId ?? 'tenant'] as const,
  integritySyncNodes: () => ['integrity', 'syncNodes'] as const,
  backtestFields: (modelId: number) => ['ruleTools', 'fields', modelId] as const,
  backtestInstances: (modelId: number, ruleType: string, ruleId: number | null) =>
    ['ruleTools', 'instances', modelId, ruleType, ruleId] as const,
  backtestResult: (id: number) => ['ruleTools', 'result', id] as const,
  ruleDependencies: (modelId: number, ruleType: string, ruleId: number) =>
    ['ruleTools', 'dependencies', modelId, ruleType, ruleId] as const,
  ruleDependents: (modelId: number, ruleType: string, ruleId: number) =>
    ['ruleTools', 'dependents', modelId, ruleType, ruleId] as const,
  sanctionSearch: (params: SanctionParams | null) => ['sanction', 'search', params] as const,
  svirfdLookup: (ip: string | null) => ['svirfd', 'lookup', ip] as const,
  svirfdStatus: () => ['svirfd', 'status'] as const,
  ruleVocabulary: (ruleParseTypeId: number) =>
    ['ruleBuilder', 'vocabulary', ruleParseTypeId] as const,
  ruleOperators: () => ['ruleBuilder', 'operators'] as const,
  ruleCompletions: (entityAnalysisModelId: number, parseType: number) =>
    ['ruleBuilder', 'completions', entityAnalysisModelId, parseType] as const,
  graphDirectory: () => ['graph', 'directory'] as const,
  graphRegistries: () => ['graph', 'registries'] as const,
  graphRegistry: (guid: string) => ['graph', 'registry', guid] as const,
  graphEdges: (registryId: number) => ['graph', 'edges', registryId] as const,
  graphRender: (request: unknown, dark: boolean) =>
    ['graph', 'render', request, dark, apiLanguage.value] as const,
  graphTimeStrip: (request: unknown, bins: number, dark: boolean) =>
    ['graph', 'timeStrip', request, bins, dark] as const,
  graphNode: (nodeId: number) => ['graph', 'node', nodeId, apiLanguage.value] as const,
  graphExplode: (request: unknown) => ['graph', 'explode', request] as const,
  graphEdgeTransactions: (edgeId: number, from: string | undefined, to: string | undefined) =>
    ['graph', 'edgeTransactions', edgeId, from ?? '', to ?? ''] as const,
  graphExplorations: () => ['graph', 'explorations'] as const,
  graphPaths: (request: unknown) => ['graph', 'paths', request, apiLanguage.value] as const,
  graphFlow: (request: unknown) => ['graph', 'flow', request, apiLanguage.value] as const,
  graphPatterns: (request: unknown) => ['graph', 'patterns', request, apiLanguage.value] as const,
  graphPattern: (id: number) => ['graph', 'pattern', id, apiLanguage.value] as const,
  graphCommunities: (limit: number) => ['graph', 'communities', limit, apiLanguage.value] as const,
  graphCommunity: (id: number) => ['graph', 'community', id, apiLanguage.value] as const,
  graphHubs: () => ['graph', 'hubs'] as const,
  caseWorkflowSettings: (entityAnalysisModelId: number) =>
    ['service', 'CaseWorkflow', 'settings', entityAnalysisModelId] as const,
}
