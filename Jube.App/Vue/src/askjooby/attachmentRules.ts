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

export type AttachmentKind = 'Text' | 'Pdf' | 'Image'

export interface AttachmentRefusal {
  key:
    | 'askJooby.errorFileType'
    | 'askJooby.errorFileEmpty'
    | 'askJooby.errorFileTooLarge'
    | 'askJooby.errorFileCount'
  fallback: string
  params: Record<string, unknown>
}

const megabyte = 1024 * 1024

export const attachmentsPerMessage = 5

export const attachmentRules: Record<AttachmentKind, { extensions: string[]; bytes: number }> = {
  Text: { extensions: ['.txt', '.md', '.csv', '.json', '.log'], bytes: 10 * megabyte },
  Pdf: { extensions: ['.pdf'], bytes: 10 * megabyte },
  Image: { extensions: ['.png', '.jpg', '.jpeg', '.gif', '.webp'], bytes: 5 * megabyte },
}

export const acceptedExtensions = Object.values(attachmentRules).flatMap((rule) => rule.extensions)

const imageExtensions: Record<string, string> = {
  'image/png': '.png',
  'image/jpeg': '.jpg',
  'image/gif': '.gif',
  'image/webp': '.webp',
}

export function kindOf(file: { name: string }): AttachmentKind | undefined {
  const extension = /\.[^.]+$/.exec(file.name)?.[0].toLowerCase() ?? ''

  return (Object.keys(attachmentRules) as AttachmentKind[]).find((kind) =>
    attachmentRules[kind].extensions.includes(extension),
  )
}

export function pastedFile(file: File, number: number): File | undefined {
  const extension = imageExtensions[file.type]

  if (extension) return new File([file], `pasted-${number}${extension}`, { type: file.type })

  return kindOf(file) ? file : undefined
}

export function refusalOf(file: File, pendingCount: number): AttachmentRefusal | undefined {
  const kind = kindOf(file)
  const name = file.name

  if (!kind)
    return {
      key: 'askJooby.errorFileType',
      fallback: `"${name}" is not a file type that can be attached.`,
      params: { name },
    }

  if (pendingCount >= attachmentsPerMessage)
    return {
      key: 'askJooby.errorFileCount',
      fallback: `A message can carry at most ${attachmentsPerMessage} files.`,
      params: { limit: attachmentsPerMessage },
    }

  if (file.size === 0)
    return { key: 'askJooby.errorFileEmpty', fallback: `"${name}" is empty.`, params: { name } }

  const limit = attachmentRules[kind].bytes / megabyte

  if (file.size > attachmentRules[kind].bytes)
    return {
      key: 'askJooby.errorFileTooLarge',
      fallback: `"${name}" is larger than ${limit} MB.`,
      params: { name, limit },
    }

  return undefined
}
