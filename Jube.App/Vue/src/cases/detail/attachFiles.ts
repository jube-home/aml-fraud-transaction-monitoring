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

import { bodyReasons, validationReasons } from '../../api/problems'
import { ApiError } from '../../api/useApi'
import { operationsApi, type AttachRequest } from './operationsApi'

export interface FailedFile {
  file: File
  reason: string
}

function reasonFor(error: unknown, fallback: string): string {
  if (error instanceof ApiError && error.kind === 'validation') {
    return validationReasons(error, fallback)[0] ?? fallback
  }

  if (error instanceof ApiError && error.kind === 'conflict') {
    return bodyReasons(error.body, fallback)[0] ?? fallback
  }

  return fallback
}

export async function attachFiles(
  request: AttachRequest,
  files: File[],
  fallback: string,
): Promise<FailedFile[]> {
  const failed: FailedFile[] = []

  for (const file of files) {
    try {
      await operationsApi.attachFile(request, file)
    } catch (error) {
      failed.push({ file, reason: reasonFor(error, fallback) })
    }
  }

  return failed
}
