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

import { sanctionDefaults, type SanctionParams } from './types'

export interface SanctionInput {
  multiPartString?: string
  distance?: number
  maxDistanceRatio?: number
  maxCoverageRatio?: number
  matchAlgorithmId?: number
  minimumSimilarity?: number
  transliterate?: boolean
}

export function paramsOf(input: SanctionInput): SanctionParams {
  return {
    multiPartString: input.multiPartString ?? '',
    distance: input.distance ?? sanctionDefaults.distance,
    maxDistanceRatio: input.maxDistanceRatio ?? sanctionDefaults.maxDistanceRatio,
    maxCoverageRatio: input.maxCoverageRatio ?? sanctionDefaults.maxCoverageRatio,
    matchAlgorithmId: input.matchAlgorithmId ?? sanctionDefaults.matchAlgorithmId,
    minimumSimilarity: input.minimumSimilarity ?? sanctionDefaults.minimumSimilarity,
    transliterate: input.transliterate ?? sanctionDefaults.transliterate,
  }
}

export function canSearch(params: SanctionParams): boolean {
  return params.multiPartString.trim().length > 0
}

export function sanctionQuery(params: SanctionParams): Record<string, string | number> {
  const query: Record<string, string | number> = {
    multiPartString: params.multiPartString.trim(),
    distance: params.distance,
    maxDistanceRatio: params.maxDistanceRatio,
    maxCoverageRatio: params.maxCoverageRatio,
  }

  if (params.matchAlgorithmId !== sanctionDefaults.matchAlgorithmId) {
    query.matchAlgorithmId = params.matchAlgorithmId
  }

  if (params.minimumSimilarity !== sanctionDefaults.minimumSimilarity) {
    query.minimumSimilarity = params.minimumSimilarity
  }

  if (params.transliterate) query.transliterate = 'true'

  return query
}
