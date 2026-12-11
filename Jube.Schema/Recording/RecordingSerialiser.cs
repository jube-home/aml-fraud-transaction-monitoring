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

using System.Globalization;
using System.Text;
using Jube.Schema.Recording.Models;

namespace Jube.Schema.Recording
{
    public static class RecordingSerialiser
    {
        public static string Serialise(IReadOnlyList<RecordedMigration> migrations)
        {
            var text = new StringBuilder();

            foreach (var migration in migrations)
            {
                text.Append("-- migration ")
                    .Append(migration.Version.ToString(CultureInfo.InvariantCulture))
                    .Append(' ')
                    .Append(migration.Name)
                    .Append(' ')
                    .Append(migration.Status)
                    .Append('\n');

                foreach (var limitation in migration.Limitations)
                {
                    text.Append("-- limitation ").Append(limitation.Kind).Append(": ").Append(limitation.Detail)
                        .Append('\n');
                }

                foreach (var statement in migration.Statements)
                {
                    text.Append("-- statement ")
                        .Append(statement.Ordinal.ToString(CultureInfo.InvariantCulture))
                        .Append(' ')
                        .Append(statement.Origin)
                        .Append(' ')
                        .Append(statement.ExpressionType)
                        .Append('\n')
                        .Append(statement.StableText)
                        .Append('\n');
                }
            }

            return text.ToString();
        }
    }
}
