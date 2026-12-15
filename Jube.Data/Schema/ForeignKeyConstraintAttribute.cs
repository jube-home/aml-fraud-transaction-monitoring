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

using System;

namespace Jube.Data.Schema
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
    public sealed class ForeignKeyConstraintAttribute : Attribute
    {
        public ForeignKeyConstraintAttribute(string name, string[] columns, string referencedTable,
            string[] referencedColumns)
        {
            Name = name;
            Columns = columns;
            ReferencedTable = referencedTable;
            ReferencedColumns = referencedColumns;
        }

        public string Name { get; }

        public string[] Columns { get; }

        public string ReferencedTable { get; }

        public string[] ReferencedColumns { get; }

        public string ReferencedSchema { get; init; } = "public";

        public ReferentialAction OnDelete { get; init; } = ReferentialAction.NoAction;

        public ReferentialAction OnUpdate { get; init; } = ReferentialAction.NoAction;

        public bool MatchFull { get; init; }

        public bool Deferrable { get; init; }

        public bool InitiallyDeferred { get; init; }

        public bool NotValid { get; init; }
    }
}