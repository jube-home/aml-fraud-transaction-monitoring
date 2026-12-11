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

using Jube.Schema.Fold.Models;
using PgSqlParser;

namespace Jube.Schema.Fold.Handlers
{
    internal static class ExtensionAndSchemaHandler
    {
        public static FoldOutcome Create(FoldState state, CreateExtensionStmt extension)
        {
            if (state.HasExtension(extension.Extname))
            {
                state.Count("NoSchemaEffect:" + NoSchemaEffectReason.AlreadySatisfied);

                return FoldOutcome.NoSchemaEffect;
            }

            state.AddExtension(extension.Extname);

            return FoldOutcome.Applied;
        }

        public static FoldOutcome Create(FoldState state, FoldContext context, CreateSchemaStmt schema)
        {
            if (schema.SchemaElts.Count > 0)
            {
                return state.Unhandled(context, UnhandledKind.UnsupportedConstruct, "CREATE SCHEMA with elements");
            }

            if (state.HasSchema(schema.Schemaname))
            {
                if (!schema.IfNotExists)
                {
                    return state.Unhandled(context, UnhandledKind.ObjectAlreadyExists, "schema " + schema.Schemaname);
                }

                state.Count("NoSchemaEffect:" + NoSchemaEffectReason.AlreadySatisfied);

                return FoldOutcome.NoSchemaEffect;
            }

            state.AddSchema(schema.Schemaname);

            return FoldOutcome.Applied;
        }
    }
}
