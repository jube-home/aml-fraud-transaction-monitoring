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
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using LinqToDB;
using LinqToDB.Data;

namespace Jube.Test.Schema.PocoSchema.Probe
{
    public static class ProbeOperations
    {
        public static readonly Guid FixedGuid = Guid.Parse("11111111-2222-3333-4444-555555555555");

        private static readonly Regex literal = new(
            @"'\d{4}-\d\d-\d\d[ T]\d\d:\d\d:\d\d(\.\d+)?'|'[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}'",
            RegexOptions.Compiled, TimeSpan.FromSeconds(1));

        public static T Entity<T>() where T : class, new()
        {
            var entity = new T();

            Set(entity, "Name", "name");
            Set(entity, "Note", "note");
            Set(entity, "Amount", 1.5d);
            Set(entity, "CreatedDate", new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Unspecified));
            Set(entity, "RowGuid", FixedGuid);
            Set(entity, "Flag", (short)1);
            Set(entity, "Payload", "{\"a\":1}");

            return entity;
        }

        public static Dictionary<string, string> Run<T>() where T : class, new()
        {
            var results = new Dictionary<string, string>(StringComparer.Ordinal);

            using var database = new ProbeDatabase();

            Step("Insert", c => c.Insert(Entity<T>()));
            Step("InsertWithInt32Identity", c => c.InsertWithInt32Identity(Entity<T>()));
            Step("Update", c => c.Update(Entity<T>()));
            Step("SelectAll", c => _ = c.GetTable<T>().ToList());
            Step("SelectById", c =>
            {
                // ReSharper disable once ConvertToConstant.Local
                var id = 1;
                _ = c.GetTable<T>().Where(x => Sql.Property<int>(x, "Id") == id).ToList();
            });
            Step("SelectByName", c =>
            {
                // ReSharper disable once ConvertToConstant.Local
                var name = "n";
                _ = c.GetTable<T>().Where(x => Sql.Property<string>(x, "Name") == name).ToList();
            });
            Step("SelectByNoteNull", c =>
            {
                string? note = null;
                _ = c.GetTable<T>().Where(x => Sql.Property<string>(x, "Note") == note).ToList();
            });
            Step("SelectByFlag", c =>
            {
                // ReSharper disable once ConvertToConstant.Local
                short flag = 1;
                _ = c.GetTable<T>().Where(x => Sql.Property<short>(x, "Flag") == flag).ToList();
            });
            Step("BulkCopy", c => c.BulkCopy([Entity<T>()]));
            Step("BulkCopyMultipleRows",
                c => c.BulkCopy(new BulkCopyOptions { BulkCopyType = BulkCopyType.MultipleRows }, [Entity<T>()]));
            Step("CreateTable", c =>
            {
                c.CreateTable<T>("ProbeCreated");
                c.DropTable<T>("ProbeCreated");
            });

            return results;

            void Step(string name, Action<DataConnection> action)
            {
                var log = new List<string>();

                using var connection = ProbeDatabase.Open(log);

                try
                {
                    action(connection);
                }
                catch (Exception exception) when (exception is not OutOfMemoryException)
                {
                    log.Add("EXCEPTION " + exception.GetType().Name + ": " + exception.Message.Split('\n')[0]);
                }

                results[name] = literal.Replace(string.Join("\n", log), "'L'");
            }
        }

        private static void Set(object entity, string property, object value)
        {
            var info = entity.GetType().GetProperty(property);

            if (info == null)
            {
                return;
            }

            var type = Nullable.GetUnderlyingType(info.PropertyType) ?? info.PropertyType;

            info.SetValue(entity, Convert.ChangeType(value, type, System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}