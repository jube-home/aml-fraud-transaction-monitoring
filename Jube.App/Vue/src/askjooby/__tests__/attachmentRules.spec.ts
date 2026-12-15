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

import { describe, expect, it } from 'vitest'
import { acceptedExtensions, kindOf, pastedFile, refusalOf } from '../attachmentRules'

const sized = (name: string, size: number): File => {
  const file = new File(['x'], name)

  Object.defineProperty(file, 'size', { value: size })

  return file
}

describe('attachmentRules', () => {
  it('knows the kind of every accepted extension', () => {
    expect(acceptedExtensions.map((extension) => kindOf({ name: `a${extension}` }))).toEqual([
      'Text',
      'Text',
      'Text',
      'Text',
      'Text',
      'Pdf',
      'Image',
      'Image',
      'Image',
      'Image',
      'Image',
    ])
    expect(kindOf({ name: 'A.PNG' })).toBe('Image')
  })

  it('refuses other types and double extensions', () => {
    for (const name of ['a.svg', 'a.html', 'a', 'a.pdf.exe', 'a.docx'])
      expect(refusalOf(sized(name, 1), 0)?.key).toBe('askJooby.errorFileType')
  })

  it('refuses an empty file, an oversize file and a sixth file', () => {
    const megabyte = 1024 * 1024

    expect(refusalOf(sized('a.txt', 0), 0)?.key).toBe('askJooby.errorFileEmpty')
    expect(refusalOf(sized('a.txt', 10 * megabyte + 1), 0)?.key).toBe('askJooby.errorFileTooLarge')
    expect(refusalOf(sized('a.pdf', 10 * megabyte + 1), 0)?.key).toBe('askJooby.errorFileTooLarge')
    expect(refusalOf(sized('a.png', 5 * megabyte + 1), 0)?.params.limit).toBe(5)
    expect(refusalOf(sized('a.png', 1), 5)?.key).toBe('askJooby.errorFileCount')
    expect(refusalOf(sized('a.png', 5 * megabyte), 4)).toBeUndefined()
  })

  it('names a pasted image by its type and keeps a pasted document name', () => {
    expect(pastedFile(new File(['x'], 'image.png', { type: 'image/jpeg' }), 3)?.name).toBe(
      'pasted-3.jpg',
    )
    expect(pastedFile(new File(['x'], 'r.pdf', { type: 'application/pdf' }), 1)?.name).toBe('r.pdf')
    expect(pastedFile(new File(['x'], 'a.svg', { type: 'image/svg+xml' }), 1)).toBeUndefined()
  })
})
