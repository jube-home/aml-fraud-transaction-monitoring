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

namespace Jube.Schema.Fold.Models
{
    public enum UnhandledKind
    {
        Unparseable = 1,
        UnknownRelation = 2,
        UnknownColumn = 3,
        UnknownIndex = 4,
        UnknownConstraint = 5,
        ObjectAlreadyExists = 6,
        UnsupportedStatement = 7,
        UnsupportedAlterCommand = 8,
        UnsupportedConstruct = 9,
        UnsupportedDrop = 10,
        UnsupportedRename = 11,
        UnsupportedComment = 12
    }
}
