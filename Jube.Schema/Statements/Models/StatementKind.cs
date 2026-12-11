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

namespace Jube.Schema.Statements.Models
{
    public enum StatementKind
    {
        CreateTable = 1,
        CreateTemporaryTable = 2,
        AlterTable = 3,
        CreateIndex = 4,
        DropIndex = 5,
        DropTable = 6,
        DropOther = 7,
        CommentOnTable = 8,
        CommentOnColumn = 9,
        CommentOnOther = 10,
        Rename = 11,
        DoBlock = 12,
        CreateTemporaryFunction = 13,
        CreateFunction = 14,
        Insert = 15,
        Update = 16,
        Delete = 17,
        Select = 18,
        Other = 19
    }
}
