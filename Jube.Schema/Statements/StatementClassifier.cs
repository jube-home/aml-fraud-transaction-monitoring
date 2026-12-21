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

using Jube.Schema.Statements.Models;
using PgSqlParser;

namespace Jube.Schema.Statements
{
    public static class StatementClassifier
    {
        public static (StatementKind Kind, IReadOnlyList<AlterTableCommandKind> AlterTableCommands, string Detail)
            Classify(Node node)
        {
            return node.NodeCase switch
            {
                Node.NodeOneofCase.CreateStmt => (node.CreateStmt.Relation.Relpersistence == "t"
                    ? StatementKind.CreateTemporaryTable
                    : StatementKind.CreateTable, [], node.CreateStmt.Relation.Relname),
                Node.NodeOneofCase.AlterTableStmt => (StatementKind.AlterTable,
                    [.. node.AlterTableStmt.Cmds.Select(c => Command(c.AlterTableCmd.Subtype))],
                    node.AlterTableStmt.Relation.Relname),
                Node.NodeOneofCase.IndexStmt => (StatementKind.CreateIndex, [], node.IndexStmt.Idxname),
                Node.NodeOneofCase.DropStmt => DropKind(node.DropStmt.RemoveType),
                Node.NodeOneofCase.CommentStmt => CommentKind(node.CommentStmt.Objtype),
                Node.NodeOneofCase.RenameStmt => (StatementKind.Rename, [], node.RenameStmt.RenameType.ToString()),
                Node.NodeOneofCase.DoStmt => (StatementKind.DoBlock, [], string.Empty),
                Node.NodeOneofCase.CreateFunctionStmt => Function(node.CreateFunctionStmt),
                Node.NodeOneofCase.InsertStmt => (StatementKind.Insert, [], node.InsertStmt.Relation.Relname),
                Node.NodeOneofCase.UpdateStmt => (StatementKind.Update, [], node.UpdateStmt.Relation.Relname),
                Node.NodeOneofCase.DeleteStmt => (StatementKind.Delete, [], node.DeleteStmt.Relation.Relname),
                Node.NodeOneofCase.SelectStmt => (StatementKind.Select, [], string.Empty),
                _ => (StatementKind.Other, [], node.NodeCase.ToString())
            };
        }

        private static (StatementKind, IReadOnlyList<AlterTableCommandKind>, string) DropKind(ObjectType type)
        {
            return type switch
            {
                ObjectType.ObjectIndex => (StatementKind.DropIndex, [], string.Empty),
                ObjectType.ObjectTable => (StatementKind.DropTable, [], string.Empty),
                _ => (StatementKind.DropOther, [], type.ToString())
            };
        }

        private static (StatementKind, IReadOnlyList<AlterTableCommandKind>, string) CommentKind(ObjectType type)
        {
            return type switch
            {
                ObjectType.ObjectTable => (StatementKind.CommentOnTable, [], string.Empty),
                ObjectType.ObjectColumn => (StatementKind.CommentOnColumn, [], string.Empty),
                _ => (StatementKind.CommentOnOther, [], type.ToString())
            };
        }

        private static (StatementKind, IReadOnlyList<AlterTableCommandKind>, string) Function(
            CreateFunctionStmt function)
        {
            var qualified = function.Funcname.Select(n => n.String.Sval).ToList();

            var name = string.Join(".", qualified);

            return qualified.Count > 1 && qualified[0] == "pg_temp"
                ? (StatementKind.CreateTemporaryFunction, [], name)
                : (StatementKind.CreateFunction, [], name);
        }

        private static AlterTableCommandKind Command(AlterTableType type)
        {
            return type switch
            {
                AlterTableType.AtAddColumn => AlterTableCommandKind.AddColumn,
                AlterTableType.AtDropColumn => AlterTableCommandKind.DropColumn,
                AlterTableType.AtAlterColumnType or AlterTableType.AtColumnDefault
                    or AlterTableType.AtDropNotNull or AlterTableType.AtSetNotNull
                    or AlterTableType.AtSetStatistics or AlterTableType.AtSetStorage
                    or AlterTableType.AtSetCompression or AlterTableType.AtAddIdentity
                    or AlterTableType.AtDropIdentity or AlterTableType.AtSetIdentity
                    or AlterTableType.AtSetExpression or AlterTableType.AtDropExpression
                    or AlterTableType.AtSetOptions
                    or AlterTableType.AtResetOptions => AlterTableCommandKind.AlterColumn,
                AlterTableType.AtAddConstraint => AlterTableCommandKind.AddConstraint,
                AlterTableType.AtDropConstraint => AlterTableCommandKind.DropConstraint,
                _ => AlterTableCommandKind.Other
            };
        }
    }
}